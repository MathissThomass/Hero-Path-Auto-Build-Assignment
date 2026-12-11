using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Data;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Behaviors;

public class HeroEducationAutoResolveBehavior : CampaignBehaviorBase
{
    public override void RegisterEvents()
    {
        MBInformationManager.OnAddMapNotice -= OnMapNoticeAdded;
        MBInformationManager.OnAddMapNotice += OnMapNoticeAdded;
        CampaignEvents.OnGameLoadFinishedEvent.AddNonSerializedListener(this, OnGameLoadFinished);
        CampaignEvents.HeroComesOfAgeEvent.AddNonSerializedListener(this, OnHeroComesOfAge);
    }

    public override void SyncData(IDataStore dataStore)
    {
    }

    private static void OnMapNoticeAdded(InformationData informationData)
    {
        if (informationData is EducationMapNotification notification)
        {
            EducationAutoResolver.ResolvePendingNotification(notification);
        }
    }

    private static void OnGameLoadFinished()
    {
        EducationAutoResolver.ResolvePlayerClanNotifications();
    }

    private static void OnHeroComesOfAge(Hero hero)
    {
        var template = TemplateStore.Instance.FindPlayerClanHeroTemplate(hero);
        if (template == null) return;

        var target = new HeroAutoAssignTarget(hero);
        AutoAssign.CatchUpAssignedHero(target, template);
    }
}