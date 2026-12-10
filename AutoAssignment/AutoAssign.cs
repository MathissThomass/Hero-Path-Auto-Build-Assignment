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

    // Lower bound of the learning rate, keeps its inverse finite.
    private const double MinimumLearningRate = 0.05;

    // Weight floor for a priority of -1: such a skill keeps a small weight instead of being excluded.
    private const double MinimumNegativePriorityFactor = 0.05;

    // A positive priority multiplies the weight by this base raised to the priority, so a skill with a lower base weight can still compete with a more blocked skill.
    private const double PriorityBoostBase = 4.0;

    // Near-identical values are treated as equal to avoid decisions caused by floating-point noise.
    private const double WeightTieTolerance = 1e-6;
    private const double LearningRateTieTolerance = 1e-4;

    // Exponent applied to the inverse learning rate: below 1, the preference for slow-learning skills is flattened.
    private const double LearningRateInfluence = 0.4;

    public static void AssignAttributeAndFocusPoints(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        var settings = HeroPathSettings.InstanceOrDefault;

        // One point at a time, alternating, so each choice sees the points already assigned to the other type.
        var assignedPoint = true;
        while (assignedPoint)
        {
            assignedPoint = false;

            if (settings.AttributAutomaticAssignment && target.UnspentAttributePoints > 0)
            {
                assignedPoint |= AutoAssignAttributePoint(target, template);
            }

            if (settings.FocusAutomaticAssignment && target.UnspentFocusPoints > 0)
            {
                assignedPoint |= AutoAssignFocusPoint(target, template);
            }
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
        var randomEnabled = HeroPathSettings.InstanceOrDefault.UnSelectedPerkRandomAssignment;

        var handled = new HashSet<PerkObject>();

        bool IsTaken(PerkObject? candidate) =>
            candidate != null && (handled.Contains(candidate) || target.IsPerkSelected(candidate));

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

    private static bool AutoAssignFocusPoint(IAutoAssignTarget target, TemplateManagerCharacter template)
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
            return false;
        }

        target.AddFocusPoint(pick);

        if (target.UnspentFocusPoints >= unspentFocusPointsBeforeAssignment)
        {
            TM_Log.Error($"Focus point not applied for {target.Hero.Name} ({pick.StringId}), stopping assignment.");
            return false;
        }

        return true;
    }

    private static bool AutoAssignAttributePoint(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        var weightBySkill = new Dictionary<SkillObject, double>();

        var unspentAttributePointsBeforeAssignment = target.UnspentAttributePoints;

        foreach (var templateSkill in template.SkillList)
        {
            weightBySkill[templateSkill.Skill] = CalculateAttributeWeight(target, templateSkill);
        }

        var pick = PickAttributeByWeight(target, template, weightBySkill);

        if (pick == null)
        {
            return false;
        }

        target.AddAttributePoint(pick);

        if (target.UnspentAttributePoints >= unspentAttributePointsBeforeAssignment)
        {
            TM_Log.Error(
                $"Attribute point not applied for {target.Hero.Name} ({pick.StringId}), stopping assignment.");
            return false;
        }

        return true;
    }

    private static double CalculateLearningRateWeight(IAutoAssignTarget target, SkillObject skill)
    {
        var learningRate = Math.Max(GetLearningRate(target, skill), MinimumLearningRate);
        return Math.Pow(1.0 / learningRate, LearningRateInfluence);
    }

    internal static double CalculatePriorityFactor(float skillPriority)
    {
        return skillPriority >= 0f
            ? Math.Pow(PriorityBoostBase, skillPriority)
            : MinimumNegativePriorityFactor +
              (1.0 - MinimumNegativePriorityFactor) * Math.Pow(1.0 + skillPriority, 2.0);
    }

    private static double CalculateFocusWeight(IAutoAssignTarget target,
        TemplateManagerCharacter template, TemplateManagerCharacterSkill templateSkill)
    {
        SkillObject skill = templateSkill.Skill;
        if (!target.CanAddFocusToSkill(skill) || !PerkCapRules.HasRoomForFocusPoint(target, template, skill))
        {
            return 0;
        }

        double learningRateWeight = CalculateLearningRateWeight(target, skill);
        double learningRateAfterFocus = GetLearningRate(target, skill, 1);
        double priorityWeight = learningRateWeight * CalculatePriorityFactor(templateSkill.SkillPriority);

        return learningRateAfterFocus > MaxUsefulLearningRate
            ? priorityWeight * MaxUsefulLearningRate / learningRateAfterFocus
            : priorityWeight;
    }

    private static double CalculateAttributeWeight(IAutoAssignTarget target,
        TemplateManagerCharacterSkill templateSkill)
    {
        return CalculateLearningRateWeight(target, templateSkill.Skill) *
               CalculatePriorityFactor(templateSkill.SkillPriority);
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

    private static float GetLearningRateAfterAttribute(IAutoAssignTarget target, SkillObject skill,
        CharacterAttribute attribute)
    {
        var adjustedAttributes = new AttributeAdjustedPropertyOwner(target.GetCharacterAttributes(), attribute);

        return Campaign.Current.Models.CharacterDevelopmentModel
            .CalculateLearningRate(adjustedAttributes, target.GetFocus(skill), target.Hero.GetSkillValue(skill), skill)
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

    // Equal weights: template priority wins first, then the larger learning-rate gain, then the higher skill level.
    private static bool WinsSkillTieBreak(IAutoAssignTarget target, TemplateManagerCharacterSkill candidate,
        TemplateManagerCharacterSkill current)
    {
        if (candidate.SkillPriority != current.SkillPriority)
        {
            return candidate.SkillPriority > current.SkillPriority;
        }

        var candidateLearningRateGain = GetLearningRate(target, candidate.Skill, 1) -
                                        GetLearningRate(target, candidate.Skill);
        var currentLearningRateGain = GetLearningRate(target, current.Skill, 1) -
                                      GetLearningRate(target, current.Skill);

        if (Math.Abs(candidateLearningRateGain - currentLearningRateGain) > LearningRateTieTolerance)
        {
            return candidateLearningRateGain > currentLearningRateGain;
        }

        return target.Hero.GetSkillValue(candidate.Skill) > target.Hero.GetSkillValue(current.Skill);
    }

    private static CharacterAttribute? PickAttributeByWeight(IAutoAssignTarget target,
        TemplateManagerCharacter template, Dictionary<SkillObject, double> weightBySkill)
    {
        var attributeData = BuildAttributeSelectionData(target, template, weightBySkill);

        CharacterAttribute? bestAttribute = null;
        AttributeSelectionData? bestData = null;

        foreach (var candidate in attributeData)
        {
            if (bestData == null ||
                IsBetterAttribute(target, candidate.Key, candidate.Value, bestAttribute!, bestData))
            {
                bestAttribute = candidate.Key;
                bestData = candidate.Value;
            }
        }

        return bestAttribute;
    }

    private static Dictionary<CharacterAttribute, AttributeSelectionData> BuildAttributeSelectionData(
        IAutoAssignTarget target, TemplateManagerCharacter template, Dictionary<SkillObject, double> weightBySkill)
    {
        var attributeData = new Dictionary<CharacterAttribute, AttributeSelectionData>();

        foreach (var templateSkill in template.SkillList)
        {
            var attributes = GetAttributesFromSkill(templateSkill.Skill).ToList();

            if (attributes.Count == 0)
            {
                continue;
            }

            var currentLearningRate = GetLearningRate(target, templateSkill.Skill);

            foreach (var attribute in attributes)
            {
                if (!PerkCapRules.HasRoomForAttributePoint(target, template, attribute))
                {
                    continue;
                }

                if (!attributeData.TryGetValue(attribute, out var data))
                {
                    data = new AttributeSelectionData();
                    attributeData.Add(attribute, data);
                }

                var learningRateAfterAttribute = GetLearningRateAfterAttribute(target, templateSkill.Skill, attribute);
                var weight = weightBySkill[templateSkill.Skill];

                if (learningRateAfterAttribute > MaxUsefulLearningRate)
                {
                    weight *= MaxUsefulLearningRate / learningRateAfterAttribute;
                }

                data.Weight += weight;
                data.SkillCount++;
                data.LearningRateGain += learningRateAfterAttribute - currentLearningRate;
                data.Priority += templateSkill.SkillPriority;
            }
        }

        // Average, not sum: an attribute must not win just because it has more skills than another.
        foreach (var data in attributeData.Values)
        {
            data.Weight /= data.SkillCount;
            data.Priority /= data.SkillCount;
        }

        return attributeData;
    }

    private static bool IsBetterAttribute(IAutoAssignTarget target,
        CharacterAttribute candidateAttribute, AttributeSelectionData candidateData,
        CharacterAttribute currentAttribute, AttributeSelectionData currentData)
    {
        if (candidateData.Weight > currentData.Weight + WeightTieTolerance)
        {
            return true;
        }

        if (candidateData.Priority < currentData.Priority)
        {
            return false;
        }

        if (Math.Abs(candidateData.Weight - currentData.Weight) > WeightTieTolerance)
        {
            return false;
        }

        // Equal weights: the lowest attribute value wins so points spread out, then the larger learning-rate gain.
        var candidateAttributeValue = target.GetAttributeValue(candidateAttribute);
        var currentAttributeValue = target.GetAttributeValue(currentAttribute);

        if (candidateAttributeValue != currentAttributeValue)
        {
            return candidateAttributeValue < currentAttributeValue;
        }

        return candidateData.LearningRateGain >
               currentData.LearningRateGain + LearningRateTieTolerance;
    }

    internal static IEnumerable<CharacterAttribute> GetAttributesFromSkill(SkillObject skill)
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