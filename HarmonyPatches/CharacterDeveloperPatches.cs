using HarmonyLib;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;

namespace HeroPathAutoBuildAssignment.HarmonyPatches;

[HarmonyPatch(typeof(CharacterDeveloperVM))]
internal static class CharacterDeveloperPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(CharacterDeveloperVM.ExecuteReset))]
    private static void AfterReset(CharacterDeveloperVM __instance)
    {
        PerkSnapshot.Restore();
        __instance.RefreshValues();
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(CharacterDeveloperVM.ExecuteCancel))]
    private static void AfterCancel() => PerkSnapshot.Restore();

    [HarmonyPostfix]
    [HarmonyPatch(nameof(CharacterDeveloperVM.ExecuteDone))]
    private static void AfterDone() => PerkSnapshot.Discard();
}