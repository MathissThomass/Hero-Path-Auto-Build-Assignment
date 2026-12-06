using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using HarmonyLib;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;

namespace HeroPathAutoBuildAssignment.HarmonyPatches;
/// <summary>
/// Keeps <see cref="PerkSnapshot"/> in sync with the vanilla Character Developer buttons:
/// Reset and Cancel give back the perks cleared by Apply Template, Done keeps the new perks.
/// Also allows the selector refresh to be suppressed while a template is applied.
/// </summary>
[HarmonyPatch(typeof(CharacterDeveloperVM))]
[SuppressMessage("Usage", "BHA0001:Member does not exist in Type")]
internal static class CharacterDeveloperPatches
{
    private static readonly MethodInfo? RefreshCharacterSelectorMethod =
        AccessTools.Method(typeof(CharacterDeveloperVM), "RefreshCharacterSelector");

    // Vanilla refreshes the hero selector after every perk selection, which is very slow for some heroes.
    internal static bool IsCharacterSelectorRefreshSuppressed { get; set; }

    internal static void RefreshCharacterSelector(CharacterDeveloperVM characterDeveloperVm)
    {
        if (RefreshCharacterSelectorMethod == null)
        {
            TM_Log.Error("CharacterDeveloperVM.RefreshCharacterSelector not found, selector refresh skipped.", true);
            return;
        }

        RefreshCharacterSelectorMethod.Invoke(characterDeveloperVm, null);
    }

    [HarmonyPrefix]
    [HarmonyPatch("RefreshCharacterSelector")]
    private static bool BeforeRefreshCharacterSelector() => !IsCharacterSelectorRefreshSuppressed;
    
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