using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;

// ReSharper disable UnusedMember.Local

namespace HeroPathAutoBuildAssignment.HarmonyPatches;
/// <summary>
/// Keeps <see cref="PerkSnapshot"/> in sync with the vanilla Character Developer buttons:
/// Reset and Cancel give back the perks cleared by Apply Template, Done keeps the new perks.
/// </summary>
[HarmonyPatch(typeof(CharacterDeveloperVM))]
[SuppressMessage("Usage", "BHA0001:Member does not exist in Type")]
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