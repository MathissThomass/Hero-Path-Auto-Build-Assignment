using System.Linq;
using System.Reflection;
using HarmonyLib;
using HeroPathAutoBuildAssignment.Views;
using TaleWorlds.MountAndBlade.GauntletUI.Widgets.CharacterDeveloper;
using TaleWorlds.ScreenSystem;

namespace HeroPathAutoBuildAssignment.HarmonyPatches;

/// <summary>
/// Compatibility with the ShowSkillLimit mod: its postfix on <see cref="PerkSelectionBarWidget"/> is removed while the
/// Template Manager screen is on top, and restored afterward.
/// </summary>
[HarmonyPatch]
internal static class ShowSkillLimitCompatibilityPatch
{
    private const string ShowSkillLimitOwner = "ShowSkillLimit";

    private static readonly MethodInfo PerkBarOnLateUpdate =
        AccessTools.Method(typeof(PerkSelectionBarWidget), "OnLateUpdate");

    // Not null while the ShowSkillLimit patch is removed.
    private static MethodInfo? _removedShowSkillLimitPostfix;
    private static bool _isShowSkillLimitMissing;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PerkSelectionBarWidget), "OnLateUpdate")]
    // ReSharper disable once UnusedMember.Local
    private static void AfterPerkBarLateUpdate()
    {
        if (ScreenManager.TopScreen is TemplateManagerScreen)
        {
            RemoveShowSkillLimitPatch();
        }
        else
        {
            RestoreShowSkillLimitPatch();
        }
    }

    internal static void OnTemplateManagerOpened()
    {
        RemoveShowSkillLimitPatch();
    }

    internal static void OnTemplateManagerClosed()
    {
        RestoreShowSkillLimitPatch();
    }

    private static void RemoveShowSkillLimitPatch()
    {
        if (_removedShowSkillLimitPostfix != null || _isShowSkillLimitMissing)
        {
            return;
        }

        var showSkillLimitPatch = Harmony.GetPatchInfo(PerkBarOnLateUpdate)?.Postfixes
            .FirstOrDefault(patch => patch.owner == ShowSkillLimitOwner);
        if (showSkillLimitPatch == null)
        {
            // The mod is not installed: do not search for it again on every frame.
            _isShowSkillLimitMissing = true;
            return;
        }

        _removedShowSkillLimitPostfix = showSkillLimitPatch.PatchMethod;
        new Harmony(ShowSkillLimitOwner).Unpatch(PerkBarOnLateUpdate, _removedShowSkillLimitPostfix);
    }

    private static void RestoreShowSkillLimitPatch()
    {
        if (_removedShowSkillLimitPostfix == null)
        {
            return;
        }

        new Harmony(ShowSkillLimitOwner).Patch(PerkBarOnLateUpdate,
            postfix: new HarmonyMethod(_removedShowSkillLimitPostfix));
        _removedShowSkillLimitPostfix = null;
    }
}