using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Settings;
using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Behaviors;

public class AutoTemplateAssignBehavior : CampaignBehaviorBase
{
    public override void RegisterEvents()
    {
        CampaignEvents.OnHeroChangedClanEvent.AddNonSerializedListener(this, OnHeroChangedClan);
        CampaignEvents.HeroCreated.AddNonSerializedListener(this, OnHeroCreated);
        CampaignEvents.NewCompanionAdded.AddNonSerializedListener(this, OnNewCompanionAdded);
    }

    public override void SyncData(IDataStore dataStore)
    {
    }

    // when child is born it call OnHeroChangedClanEvent, HeroCreated, OnGivenBirthEvent in this order
    private static void OnHeroChangedClan(Hero hero, Clan oldClan)
    {
        if (hero.Clan != Clan.PlayerClan) return;

        // newborn child don't have clan
        if (oldClan == null)
        {
            return;
        }

        AssignTemplateToJoiningHero(hero);
    }

    private static void OnHeroCreated(Hero hero, bool isBornNaturally)
    {
        if (hero.Clan != Clan.PlayerClan) return;

        if (!isBornNaturally)
        {
            AssignTemplateToJoiningHero(hero);
        }

        AssignTemplateToChild(hero);
    }

    private static void OnNewCompanionAdded(Hero hero)
    {
        if (hero.Clan != Clan.PlayerClan) return;
        AssignTemplateToJoiningHero(hero);
    }

    private static void AssignTemplateToJoiningHero(Hero hero)
    {
        var settings = HeroPathSettings.InstanceOrDefault;

        if (!settings.AssignTemplateToHeroJoinsClan || !settings.AssignTemplateToHeroJoinsClan) return;

        if (settings.AssignTemplateToHeroJoinsClanBasedOnClanNeeds)
        {
            AutoTemplateAssign.AssignTemplateBasedOnClanNeeds(hero);
        }

        if (settings.AssignTemplateToHeroJoinsClanBasedOnSkillLevel)
        {
            AutoTemplateAssign.AssignTemplateBasedOnSkills(hero);
        }

        if (settings.RandomHeroJoinsTemplateAssignment)
        {
            AutoTemplateAssign.AssignRandomTemplate(hero);
        }
    }

    private static void AssignTemplateToChild(Hero child)
    {
        var settings = HeroPathSettings.InstanceOrDefault;
        if (!settings.AssignTemplateToChild || !settings.AssignTemplateToChild)
        {
            return;
        }

        // Check each child Clan in case a mod allow to adopt the child of a mother not in player clan
        if (settings.AssignTemplateToChildBasedOnClanNeeds && child.Clan == Clan.PlayerClan)
        {
            AutoTemplateAssign.AssignTemplateBasedOnClanNeeds(child);
        }

        if (settings.RandomChildTemplateAssignment && child.Clan == Clan.PlayerClan)
        {
            AutoTemplateAssign.AssignRandomTemplate(child);
        }
    }
}