using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Services;
using HeroPathAutoBuildAssignment.Settings;
using HeroPathAutoBuildAssignment.Utils;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Behaviors;

public static class AutoAssign
{
    private static readonly Random _rng = new Random();
    private const double LearningRateCapMultiplier = 9.0;
    private const double MinimumLearningRate = 0.01;

    
    public static void AutoAssignFocusPoint(IAutoAssignTarget target, TemplateManagerCharacter template)
    {

        while (target.UnspentFocusPoints > 0)
        {
            var weightBySkill = new Dictionary<SkillObject, double>();

            var unspentPointsBefore = target.UnspentFocusPoints;
            
            foreach (var templateSkill in template.SkillList)
            {
                weightBySkill[templateSkill.Skill] = CalculateFocusWeight(target, template, templateSkill);
            }
            
            var pick = CharacterUtils.PickSkillByWeight(weightBySkill);

            if (pick == null)
            {
                break;
            }
            
            target.AddFocus(pick, 1);
            
            if (target.UnspentFocusPoints >= unspentPointsBefore)
            {
                TM_Log.Error($"Focus not applied for {target.Hero.Name} ({pick.StringId}), stop assignation.");
                break;
            }
        }
    }
    
    public static void AutoAssignAttributPoint(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        var attributesWithoutRoom = new HashSet<CharacterAttribute>();

        while(target.UnspentAttributePoints > 0)
        {
            var weightBySkill = new Dictionary<SkillObject, double>();

            var unspentPointsBefore = target.UnspentAttributePoints;

            foreach (var templateSkill in template.SkillList)
            {
                weightBySkill[templateSkill.Skill] = CalculateAttributeWeight(target, templateSkill);
            }
            
            var pick = CharacterUtils.PickAttributByWeight(weightBySkill, attributesWithoutRoom);

            if (pick == null)
            {
                break;
            }

            if (!PerkCapRules.HasRoomForAttributePoint(target, template, pick))
            {
                attributesWithoutRoom.Add(pick);
                continue;
            }
            
            target.AddAttribute(pick, 1);
            
            if (target.UnspentAttributePoints >= unspentPointsBefore)
            {
                TM_Log.Error($"Attribut not applied for {target.Hero.Name} ({pick.StringId}), stop assignation.");
                break;
            }
        }
    }

    public static void CatchUpAssignedHero(IAutoAssignTarget target, TemplateManagerCharacter template)
    {
        var settings = GlobalSettings<HeroPathSettings>.Instance;
        
        if (target == null || template == null || settings == null)
        {
            return;
        }

        foreach (var skill in CharacterUtils.GetSkillsWithWarSails())
        {
            if (skill == null)
            {
                continue;
            }

            AutoAssignPerkPoint(target, template, skill, 0);
        }

        if (settings.AttributAutomaticAssignment && target.UnspentAttributePoints > 0)
        {
            AutoAssignAttributPoint(target, template);
        }

        if (settings.FocusAutomaticAssignment && target.UnspentFocusPoints > 0)
        {
            AutoAssignFocusPoint(target, template);
        }
    }

    public static void AutoAssignPerkPoint(IAutoAssignTarget target, TemplateManagerCharacter template, SkillObject skill,
        int initialLvl)
    {
        var unlockedPerks = CharacterUtils
            .GetPerksForSkillInRange(skill, initialLvl, target.Hero.GetSkillValue(skill))
            .OrderBy(p => p.RequiredSkillValue)
            .ToList();
        var templatePerkIds = template.PerkList
            .FindAll(perk => perk.Enable)
            .Select(perk => perk.StringId)
            .ToHashSet();
        var unlockedPerkIdInTemplate = unlockedPerks
            .Select(perkObject => perkObject.StringId)
            .Intersect(templatePerkIds);
        var perkInTemplateToAdd = PerkObject.All
            .Where(perkObject => unlockedPerkIdInTemplate.Contains(perkObject.StringId))
            .ToList();
        var settings = GlobalSettings<HeroPathSettings>.Instance;
        bool randomEnabled = settings == null || settings.UnSelectedPerkRandomAssignment;

        var handled = new HashSet<PerkObject>();

        bool IsTaken(PerkObject? p) => p != null && (handled.Contains(p) || target.GetPerkValue(p));
        bool InTemplate(PerkObject? p) => p != null && templatePerkIds.Contains(p.StringId);

        foreach (var perk in unlockedPerks)
        {
            var alt = perk.AlternativePerk;
            if (IsTaken(perk) || IsTaken(alt)) continue;

            PerkObject wanted;
            if (InTemplate(perk)) wanted = perk;
            else if (InTemplate(alt)) wanted = alt!;
            else if (!randomEnabled) continue;
            else wanted = alt == null || _rng.Next(2) == 0 ? perk : alt;

            var chosen = PerkCapRules.ChoosePerkRespectingCaps(target, wanted);
            target.AddPerk(chosen);

            handled.Add(chosen);
            handled.Add(wanted);
            if (wanted.AlternativePerk != null) handled.Add(wanted.AlternativePerk);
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

        return learningRateAfterFocus > LearningRateCapMultiplier
            ? inverseLearningRate / learningRateAfterFocus
            : inverseLearningRate * (1.0 + templateSkill.SkillPriority);
    }

    private static double CalculateAttributeWeight(IAutoAssignTarget target, TemplateManagerCharacterSkill templateSkill)
    {
        return target.CanAddFocusToSkill(templateSkill.Skill)
            ? CalculateInverseLearningRate(target, templateSkill.Skill) * (1.0 + templateSkill.SkillPriority)
            : 0;
    }

}