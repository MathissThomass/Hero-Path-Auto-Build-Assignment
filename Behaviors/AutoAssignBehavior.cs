using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Behaviors;

public class AutoAssignBehavior : CampaignBehaviorBase
{
    public override void RegisterEvents()
    {
        CampaignEvents.HeroGainedSkill.AddNonSerializedListener(this, OnHeroGainedSkill);
        CampaignEvents.HeroLevelledUp.AddNonSerializedListener(this, OnHeroLevelledUp);
        CampaignEvents.OnGameLoadFinishedEvent.AddNonSerializedListener(this, OnGameLoadFinished);
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this, OnHeroDied);
    }

    // Nothing is saved with the campaign: templates and hero assignments are stored in files (see TemplateSaveManager).
    public override void SyncData(IDataStore dataStore)
    {
    }

    private static void OnHeroGainedSkill(Hero hero, SkillObject skill, int change, bool shouldNotify)
    {
        var heroTemplate = FindPlayerClanHeroTemplate(hero);
        if (heroTemplate == null)
        {
            return;
        }

        var skillLevelAfterGain = hero.GetSkillValue(skill);
        var skillLevelBeforeGain = skillLevelAfterGain - change;
        AutoAssign.AutoAssignPerkPoint(new HeroAutoAssignTarget(hero), heroTemplate, skill, skillLevelBeforeGain);
    }

    private static void OnHeroLevelledUp(Hero hero, bool shouldNotify)
    {
        var heroTemplate = FindPlayerClanHeroTemplate(hero);
        if (heroTemplate == null)
        {
            return;
        }

        AutoAssign.AssignAttributeAndFocusPoints(new HeroAutoAssignTarget(hero), heroTemplate);
    }
    
    private static void OnSessionLaunched(CampaignGameStarter campaignGameStarter)
    {
        TemplateStore.Instance.LoadFromDisk();
    }

    private static void OnGameLoadFinished()
    {
        // Back up before the migration, which may rewrite the template files.
        TemplateBackupManager.CreateBackup();
        LegacyTemplateMigration.ConvertSkillPriorities();
        TemplateStore.Instance.LoadFromDisk();
    }

    private static void OnHeroDied(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail deathDetail,
        bool showNotification)
    {
        if (victim.Clan != Clan.PlayerClan)
        {
            return;
        }

        TemplateStore.Instance.UnassignHero(victim);
    }

    internal static TemplateManagerCharacter? FindPlayerClanHeroTemplate(Hero hero)
    {
        // The clan is checked first because these events are raised for any hero of the game.
        return hero.Clan == Clan.PlayerClan
            ? TemplateHeroUtils.FindHeroAssignedTemplate(hero, TemplateStore.Instance.TemplateList)
            : null;
    }
}