using HarmonyLib;
using HeroPathAutoBuildAssignment.AutoAssignment;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;

namespace HeroPathAutoBuildAssignment.HarmonyPatches;

/// <summary>
/// Education offers no campaign event to cancel or replace a stage: the notification is created only by
/// <see cref="EducationCampaignBehavior.ShowEducationNotification"/>, so it is intercepted there.
/// </summary>
[HarmonyPatch(typeof(EducationCampaignBehavior))]
internal static class EducationCampaignBehaviorPatches
{
    [HarmonyPrefix]
    [HarmonyPatch("ShowEducationNotification")]
    private static bool BeforeShowEducationNotification(Hero child)
    {
        return !EducationAutoResolver.TryResolveInsteadOfNotification(child);
    }
}