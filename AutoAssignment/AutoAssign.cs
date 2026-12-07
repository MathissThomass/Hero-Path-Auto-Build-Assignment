using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Settings;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public static class AutoAssign
{
    private static readonly Random Rng = new();

    // Above this learning rate, an additional focus point brings little benefit: the weight shrinks in proportion to the rate, starting from no reduction at the threshold.
    private const double MaxUsefulLearningRate = 9.0;

    private const double MinimumLearningRate = 0.01;
    // A positive priority multiplies the weight by this base raised to the priority, so a skill with a lower base weight can still compete with a more blocked skill.
    private const double PriorityBoostBase = 4.0;

    // Weights closer than this are equal: the learning rate is a float, so near-identical weights must not be decided by rounding noise.
    private const double WeightTieTolerance = 1e-6;

    public static void AssignAttributeAndFocusPoints(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        var settings = HeroPathSettings.Instance;

        if (settings == null)
        {
            return;
        }

        if (settings.AttributAutomaticAssignment && target.UnspentAttributePoints > 0)
        {
            AutoAssignAttributePoint(target, template);
        }

        if (settings.FocusAutomaticAssignment && target.UnspentFocusPoints > 0)
        {
            AutoAssignFocusPoint(target, template);
        }
    }

    /// <summary>
    /// Assigns pending perks, attribute points and focus points to the hero according to the template.
    /// already selected perks are skipped.
    /// </summary>
    public static void CatchUpAssignedHero(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        foreach (var skill in CharacterUtils.GetSkillsInGridOrder())
        {
            if (skill == null)
            {
                continue;
            }

            AutoAssignPerkPoint(target, template, skill, 0);
        }

        AssignAttributeAndFocusPoints(target, template);
    }

    public static void AutoAssignPerkPoint(IAutoAssignTarget target, TemplateManagerCharacter template,
        SkillObject skill, int initialLevel)
    {
        var unlockedPerks = GetPerksForSkillInRange(skill, initialLevel, target.Hero.GetSkillValue(skill));
        if (unlockedPerks.Count == 0)
        {
            return;
        }

        var templatePerkIds = template.PerkList
            .FindAll(perk => perk.Enable)
            .Select(perk => perk.StringId)
            .ToHashSet();
        var settings = HeroPathSettings.Instance;
        bool randomEnabled = settings == null || settings.UnSelectedPerkRandomAssignment;

        var handled = new HashSet<PerkObject>();

        bool IsTaken(PerkObject? candidate) =>
            candidate != null && (handled.Contains(candidate) || target.GetPerkValue(candidate));

        bool InTemplate(PerkObject? candidate) => candidate != null && templatePerkIds.Contains(candidate.StringId);

        foreach (var perk in unlockedPerks)
        {
            var alternativePerk = perk.AlternativePerk;
            if (IsTaken(perk) || IsTaken(alternativePerk)) continue;

            PerkObject wanted;
            if (InTemplate(perk)) wanted = perk;
            else if (InTemplate(alternativePerk)) wanted = alternativePerk!;
            else if (!randomEnabled) continue;
            else wanted = alternativePerk == null || Rng.Next(2) == 0 ? perk : alternativePerk;

            var chosen = PerkCapRules.ChoosePerkRespectingCaps(target, wanted);
            target.AddPerk(chosen);

            // The whole alternative pair is marked handled, including the perk swapped in by the cap rules.
            handled.Add(chosen);
            handled.Add(wanted);
            if (wanted.AlternativePerk != null) handled.Add(wanted.AlternativePerk);
        }
    }

    private static void AutoAssignFocusPoint(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        while (target.UnspentFocusPoints > 0)
        {
            var weightBySkill = new Dictionary<SkillObject, double>();

            var unspentFocusPointsBeforeAssignment = target.UnspentFocusPoints;

            foreach (var templateSkill in template.SkillList)
            {
                weightBySkill[templateSkill.Skill] = CalculateFocusWeight(target, template, templateSkill);
            }

            var pick = PickSkillByWeight(target, template, weightBySkill);
            if (pick == null)
            {
                break;
            }

            target.AddFocusPoint(pick);

            if (target.UnspentFocusPoints >= unspentFocusPointsBeforeAssignment)
            {
                TM_Log.Error($"Focus point not applied for {target.Hero.Name} ({pick.StringId}), stopping assignment.");
                break;
            }
        }
    }

    private static void AutoAssignAttributePoint(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        var attributesWithoutRoom = new HashSet<CharacterAttribute>();

        while (target.UnspentAttributePoints > 0)
        {
            var weightBySkill = new Dictionary<SkillObject, double>();

            var unspentAttributePointsBeforeAssignment = target.UnspentAttributePoints;

            foreach (var templateSkill in template.SkillList)
            {
                weightBySkill[templateSkill.Skill] = CalculateAttributeWeight(target, templateSkill);
            }

            var pick = PickAttributeByWeight(target, weightBySkill, attributesWithoutRoom);

            if (pick == null)
            {
                break;
            }

            if (!PerkCapRules.HasRoomForAttributePoint(target, template, pick))
            {
                attributesWithoutRoom.Add(pick);
                continue;
            }

            target.AddAttributePoint(pick);

            if (target.UnspentAttributePoints >= unspentAttributePointsBeforeAssignment)
            {
                TM_Log.Error(
                    $"Attribute point not applied for {target.Hero.Name} ({pick.StringId}), stopping assignment.");
                break;
            }
        }
    }

    private static double CalculateInverseLearningRate(IAutoAssignTarget target, SkillObject skill)
    {
        double learningRate = GetLearningRate(target, skill);
        return 1.0 / Math.Max(learningRate, MinimumLearningRate);
    }

    private static double CalculatePriorityFactor(float skillPriority)
    {
        return skillPriority >= 0f
            ? Math.Pow(PriorityBoostBase, skillPriority)
            : 1.0 + skillPriority;
    }

    private static double CalculateFocusWeight(IAutoAssignTarget target,
        TemplateManagerCharacter template, TemplateManagerCharacterSkill templateSkill)
    {
        SkillObject skill = templateSkill.Skill;
        if (!target.CanAddFocusToSkill(skill) || !PerkCapRules.HasRoomForFocusPoint(target, template, skill))
        {
            return 0;
        }

        double inverseLearningRate = CalculateInverseLearningRate(target, skill);
        double learningRateAfterFocus = GetLearningRate(target, skill, 1);
        double priorityWeight = inverseLearningRate * CalculatePriorityFactor(templateSkill.SkillPriority);

        return learningRateAfterFocus > MaxUsefulLearningRate
            ? priorityWeight * MaxUsefulLearningRate / learningRateAfterFocus
            : priorityWeight;
    }

    private static double CalculateAttributeWeight(IAutoAssignTarget target,
        TemplateManagerCharacterSkill templateSkill)
    {
        // A skill that cannot receive more focus gets no weight, so attributes that only benefit capped skills are not favored.
        return target.CanAddFocusToSkill(templateSkill.Skill)
            ? CalculateInverseLearningRate(target, templateSkill.Skill) *
              CalculatePriorityFactor(templateSkill.SkillPriority)
            : 0;
    }

    private static List<PerkObject> GetPerksForSkillInRange(SkillObject skill, int minLevel, int maxLevel)
    {
        return PerkObject.All
            .Where(perk => perk.Skill == skill && perk.RequiredSkillValue >= minLevel &&
                           perk.RequiredSkillValue <= maxLevel)
            .OrderBy(perk => perk.RequiredSkillValue)
            .ToList();
    }

    private static float GetLearningRate(IAutoAssignTarget target, SkillObject skill, int additionalFocus = 0)
    {
        var currentFocusLevel = target.GetFocus(skill);
        var characterAttributes = target.GetCharacterAttributes();
        var skillLevel = target.Hero.GetSkillValue(skill);

        return Campaign.Current.Models.CharacterDevelopmentModel
            .CalculateLearningRate(characterAttributes, currentFocusLevel + additionalFocus, skillLevel, skill)
            .ResultNumber;
    }

    private static SkillObject? PickSkillByWeight(IAutoAssignTarget target, TemplateManagerCharacter template,
        Dictionary<SkillObject, double> weightBySkill)
    {
        TemplateManagerCharacterSkill? bestTemplateSkill = null;
        var bestWeight = double.NegativeInfinity;

        // Iterating the template list, not the dictionary, so the order used as last tie-break is guaranteed.
        foreach (var templateSkill in template.SkillList)
        {
            var weight = weightBySkill[templateSkill.Skill];
            var isTie = bestTemplateSkill != null && Math.Abs(weight - bestWeight) <= WeightTieTolerance;

            if (bestTemplateSkill == null || weight > bestWeight + WeightTieTolerance ||
                (isTie && WinsSkillTieBreak(target, templateSkill, bestTemplateSkill)))
            {
                bestTemplateSkill = templateSkill;
                bestWeight = weight;
            }
        }

        return bestWeight <= 0 ? null : bestTemplateSkill?.Skill;
    }

    // Equal weights: the higher template priority wins, then the skill the hero has trained the most. Template order decides when both are equal.
    private static bool WinsSkillTieBreak(IAutoAssignTarget target, TemplateManagerCharacterSkill candidate,
        TemplateManagerCharacterSkill current)
    {
        if (candidate.SkillPriority != current.SkillPriority)
        {
            return candidate.SkillPriority > current.SkillPriority;
        }

        return target.Hero.GetSkillValue(candidate.Skill) > target.Hero.GetSkillValue(current.Skill);
    }

    private static CharacterAttribute? PickAttributeByWeight(IAutoAssignTarget target,
        Dictionary<SkillObject, double> weightBySkill, HashSet<CharacterAttribute>? excludedAttributes = null)
    {
        var weightByAttribute = new Dictionary<CharacterAttribute, double>();

        foreach (var skillWeight in weightBySkill)
        {
            var attributes = GetAttributesFromSkill(skillWeight.Key).ToList();
            if (attributes.Count == 0)
                continue;

            var distributedWeight = skillWeight.Value / attributes.Count;

            foreach (var attribute in attributes)
            {
                if (excludedAttributes != null && excludedAttributes.Contains(attribute))
                    continue;

                if (weightByAttribute.ContainsKey(attribute))
                    weightByAttribute[attribute] += distributedWeight;
                else
                    weightByAttribute[attribute] = distributedWeight;
            }
        }

        if (weightByAttribute.Count == 0)
            return null;

        CharacterAttribute? bestAttribute = null;
        var bestWeight = double.NegativeInfinity;

        foreach (var attributeWeight in weightByAttribute)
        {
            var isTie = bestAttribute != null && Math.Abs(attributeWeight.Value - bestWeight) <= WeightTieTolerance;

            // Equal weights: the lowest attribute value wins so points spread out; otherwise the first one enumerated is kept.
            if (bestAttribute == null || attributeWeight.Value > bestWeight + WeightTieTolerance ||
                (isTie && target.GetAttributeValue(attributeWeight.Key) < target.GetAttributeValue(bestAttribute)))
            {
                bestAttribute = attributeWeight.Key;
                bestWeight = attributeWeight.Value;
            }
        }

        return bestAttribute;
    }

    private static IEnumerable<CharacterAttribute> GetAttributesFromSkill(SkillObject skill)
    {
        switch (skill.StringId)
        {
            case "Mariner":
                yield return DefaultCharacterAttributes.Endurance;
                yield return DefaultCharacterAttributes.Cunning;
                yield break;

            case "Boatswain":
                yield return DefaultCharacterAttributes.Social;
                yield return DefaultCharacterAttributes.Control;
                yield break;

            case "Shipmaster":
                yield return DefaultCharacterAttributes.Vigor;
                yield return DefaultCharacterAttributes.Intelligence;
                yield break;
        }

        var attribute = CharacterUtils.GetAttributeFromSkill(skill);
        if (attribute != null)
            yield return attribute;
    }
}