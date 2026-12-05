using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Settings;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public static class AutoAssign
{
    private static readonly Random Rng = new();

    // Above this learning rate, an additional focus point brings little benefit. Such skills are deprioritized (weight divided by the rate) and the template priority is ignored.
    private const double MaxUsefulLearningRate = 9.0;
    private const double MinimumLearningRate = 0.01;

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
        foreach (var skill in CharacterUtils.GetSkillsWithWarSails())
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
        SkillObject skill, int initialLvl)
    {
        var unlockedPerks = CharacterUtils
            .GetPerksForSkillInRange(skill, initialLvl, target.Hero.GetSkillValue(skill));
        if (unlockedPerks.Count == 0)
        {
            return;
        }
        var unlockedPerksOrdered = unlockedPerks.OrderBy(p => p.RequiredSkillValue);
        
        var templatePerkIds = template.PerkList
            .FindAll(perk => perk.Enable)
            .Select(perk => perk.StringId)
            .ToHashSet();
        var settings = HeroPathSettings.Instance;
        bool randomEnabled = settings == null || settings.UnSelectedPerkRandomAssignment;

        var handled = new HashSet<PerkObject>();

        bool IsTaken(PerkObject? p) => p != null && (handled.Contains(p) || target.GetPerkValue(p));
        bool InTemplate(PerkObject? p) => p != null && templatePerkIds.Contains(p.StringId);

        foreach (var perk in unlockedPerksOrdered)
        {
            var alt = perk.AlternativePerk;
            if (IsTaken(perk) || IsTaken(alt)) continue;

            PerkObject wanted;
            if (InTemplate(perk)) wanted = perk;
            else if (InTemplate(alt)) wanted = alt!;
            else if (!randomEnabled) continue;
            else wanted = alt == null || Rng.Next(2) == 0 ? perk : alt;

            var chosen = PerkCapRules.ChoosePerkRespectingCaps(target, wanted);
            target.AddPerk(chosen);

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

            var pick = CharacterUtils.PickSkillByWeight(weightBySkill);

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

            var pick = CharacterUtils.PickAttributeByWeight(weightBySkill, attributesWithoutRoom);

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
        double learningRate = CharacterUtils.GetLearningRate(target, skill);
        return 1.0 / Math.Max(learningRate, MinimumLearningRate);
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
        double learningRateAfterFocus = CharacterUtils.GetLearningRate(target, skill, 1);

        return learningRateAfterFocus > MaxUsefulLearningRate
            ? inverseLearningRate / learningRateAfterFocus
            : inverseLearningRate * (1.0 + templateSkill.SkillPriority);
    }

    private static double CalculateAttributeWeight(IAutoAssignTarget target,
        TemplateManagerCharacterSkill templateSkill)
    {
        // A skill that cannot receive more focus gets no weight, so attributes that only benefit capped skills are not favored.
        return target.CanAddFocusToSkill(templateSkill.Skill)
            ? CalculateInverseLearningRate(target, templateSkill.Skill) * (1.0 + templateSkill.SkillPriority)
            : 0;
    }
}