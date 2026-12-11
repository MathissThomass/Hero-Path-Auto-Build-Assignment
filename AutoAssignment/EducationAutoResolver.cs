using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public static class EducationAutoResolver
{
    private static readonly FieldInfo? MapNoticesField =
        AccessTools.Field(typeof(CampaignInformationManager), "_mapNotices");

    internal static void ResolvePlayerClanNotifications()
    {
        if (!TryGetMapNotices(out var mapNotices))
        {
            return;
        }

        var pendingNotifications = mapNotices
            .OfType<EducationMapNotification>()
            .ToList();

        foreach (var notification in pendingNotifications)
        {
            ResolvePendingNotification(notification);
        }
    }

    // Also called by the assignment flow: a notice already pending for this child must not wait for the next daily tick.
    internal static void ResolvePendingNotification(EducationMapNotification notification)
    {
        var hero = notification.Child;

        var template = TemplateStore.Instance.FindPlayerClanHeroTemplate(hero);
        if (template == null || hero.Age >= Campaign.Current.Models.AgeModel.HeroComesOfAge)
        {
            return;
        }

        if (ResolveCurrentStage(hero, template))
        {
            MBInformationManager.MapNoticeRemoved(notification);
        }
    }

    internal static void ResolvePendingNotification(Hero hero)
    {
        if (!TryGetPendingNotification(hero, out var notification))
        {
            return;
        }

        ResolvePendingNotification(notification!);
    }

    // Returns false when the stage could not be resolved, so the vanilla notification is still shown as a fallback.
    internal static bool TryResolveInsteadOfNotification(Hero child)
    {
        var template = TemplateStore.Instance.FindPlayerClanHeroTemplate(child);
        return template != null && ResolveCurrentStage(child, template);
    }

    private static bool ResolveCurrentStage(Hero child, TemplateManagerCharacter template)
    {
        var educationLogic = Campaign.Current.GetCampaignBehavior<IEducationLogic>();
        if (educationLogic == null)
        {
            TM_Log.Error($"Education logic not found, education not resolved for {child.Name}.");
            return false;
        }

        educationLogic.GetStageProperties(child, out var pageCount);
        if (pageCount <= 0)
        {
            return false;
        }

        var chosenOptions = new List<string>();
        var chosenTitles = new List<string>();

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            educationLogic.GetPageProperties(child, chosenOptions, out _, out _, out _, out _,
                out var availableOptions);

            var chosenOption = ChooseBestOption(educationLogic, child, chosenOptions, availableOptions, template);
            if (chosenOption == null)
            {
                TM_Log.Error($"No education option for {child.Name} on page {pageIndex}, education not resolved.");
                return false;
            }

            educationLogic.GetOptionProperties(child, chosenOption, chosenOptions, out var optionTitle,
                out _, out _, out _, out _, out _, out _);

            chosenTitles.Add(optionTitle.ToString());
            chosenOptions.Add(chosenOption);
        }

        educationLogic.Finalize(child, chosenOptions);

        var logText = new TextObject("{=education_advice_log}Education advice for {CHILD_NAME}: {TITLES}.");
        logText.SetTextVariable("CHILD_NAME", child.Name);
        logText.SetTextVariable("TITLES", string.Join(", ", chosenTitles));

        TM_Log.Info(logText.ToString());

        return true;
    }

    private static string? ChooseBestOption(IEducationLogic educationLogic, Hero child, List<string> previousChoices,
        string[] availableOptions, TemplateManagerCharacter template)
    {
        string? bestOption = null;
        var bestScore = double.NegativeInfinity;

        foreach (var optionKey in availableOptions)
        {
            educationLogic.GetOptionProperties(child, optionKey, previousChoices, out _, out _, out _,
                out var attributes, out var skills, out _, out _);

            var score = ScoreOption(template, attributes, skills);
            if (score > bestScore)
            {
                bestScore = score;
                bestOption = optionKey;
            }
        }

        return bestOption;
    }

    private static double ScoreOption(TemplateManagerCharacter template, (CharacterAttribute, int)[]? attributes,
        (SkillObject, int)[]? skills)
    {
        var score = 0.0;

        if (skills != null)
        {
            foreach (var (skill, _) in skills)
            {
                score += AutoAssign.CalculatePriorityFactor(template.GetSkillPriority(skill));
            }
        }

        if (attributes != null)
        {
            foreach (var (attribute, _) in attributes)
            {
                score += GetAttributePriorityFactor(template, attribute);
            }
        }

        return score;
    }

    // Same rule as attribute assignment: the attribute takes the average of its skills, so it does not win just because it has more skills.
    private static double GetAttributePriorityFactor(TemplateManagerCharacter template, CharacterAttribute attribute)
    {
        var factorSum = 0.0;
        var skillCount = 0;

        foreach (var templateSkill in template.SkillList)
        {
            if (!AutoAssign.GetAttributesFromSkill(templateSkill.Skill).Contains(attribute))
            {
                continue;
            }

            factorSum += AutoAssign.CalculatePriorityFactor(templateSkill.SkillPriority);
            skillCount++;
        }

        return skillCount == 0 ? 0.0 : factorSum / skillCount;
    }

    private static bool TryGetPendingNotification(Hero hero, out EducationMapNotification? notification)
    {
        notification = null;

        if (!TryGetMapNotices(out var mapNotices))
        {
            return false;
        }

        notification = mapNotices.OfType<EducationMapNotification>()
            .FirstOrDefault(mapNotice => mapNotice.Child == hero);
        return notification != null;
    }

    private static bool TryGetMapNotices(out IEnumerable<InformationData> mapNotices)
    {
        mapNotices = Enumerable.Empty<InformationData>();

        if (MapNoticesField == null)
        {
            TM_Log.Error(
                "CampaignInformationManager._mapNotices not found, pending education notices cannot be resolved.");
            return false;
        }

        if (MapNoticesField.GetValue(Campaign.Current.CampaignInformationManager) is not IEnumerable<InformationData>
            notices)
        {
            TM_Log.Error(
                $"CampaignInformationManager._mapNotices is not an information data collection: {MapNoticesField.FieldType}.");
            return false;
        }

        mapNotices = notices;
        return true;
    }
}