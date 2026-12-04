using HarmonyLib;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;

// ReSharper disable UnusedMember.Local

namespace HeroPathAutoBuildAssignment.HarmonyPatches;

#pragma warning disable BHA0001
[HarmonyPatch(typeof(CharacterDeveloperVM))]
#pragma warning restore BHA0001
internal static class CharacterDeveloperPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(CharacterDeveloperVM.ExecuteReset))]
    // ReSharper disable once InconsistentNaming
    private static void AfterReset(CharacterDeveloperVM __instance)
    {
        if (PerkSnapshot.Restore())
        {
            __instance.RefreshValues();
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(CharacterDeveloperVM.ExecuteCancel))]
    private static void AfterCancel() => PerkSnapshot.Restore();

    [HarmonyPostfix]
    [HarmonyPatch(nameof(CharacterDeveloperVM.ExecuteDone))]
    private static void AfterDone() => PerkSnapshot.Discard();
}