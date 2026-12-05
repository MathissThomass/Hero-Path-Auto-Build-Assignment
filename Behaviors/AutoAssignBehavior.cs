using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Settings;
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
        CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this, OnHeroDied);
    }

    public override void SyncData(IDataStore dataStore)
    {
    }

    private static void OnHeroGainedSkill(Hero hero, SkillObject skill, int change = 1, bool shouldNotify = true)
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

    private static void OnHeroLevelledUp(Hero hero, bool shouldNotify = true)
    {
        if (hero.Clan == Clan.PlayerClan)
        {
            var templateList = TemplateStore.Instance.TemplateList;
            var heroTemplate = CharacterUtils.FindHeroAssignedTemplate(hero, templateList);
            var settings = HeroPathSettings.Instance;
            var target = new HeroAutoAssignTarget(hero);

            if (heroTemplate == null || settings == null)
            {
                return;
            }

            if (settings.AttributAutomaticAssignment && hero.HeroDeveloper.UnspentAttributePoints > 0)
            {
                AutoAssign.AutoAssignAttributePoint(target, heroTemplate);
            }

            if (settings.FocusAutomaticAssignment && hero.HeroDeveloper.UnspentFocusPoints > 0)
            {
                AutoAssign.AutoAssignFocusPoint(target, heroTemplate);
            }
        }
    }

    private static void OnGameLoadFinished()
    {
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
    
    private static TemplateManagerCharacter? FindPlayerClanHeroTemplate(Hero hero)
    {
        // The clan is checked first because these events are raised for any hero of the game.
        return hero.Clan == Clan.PlayerClan
            ? CharacterUtils.FindHeroAssignedTemplate(hero, TemplateStore.Instance.TemplateList)
            : null;
    }
}