using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace HeroPathAutoBuildAssignment.Settings;

internal sealed class HeroPathSettings : AttributeGlobalSettings<HeroPathSettings>
{
    public override string Id => "HeroPathSettings";
    public override string DisplayName => "Hero's Path - Auto Build Assignment";
    public override string FolderName => "Hero's Path";
    public override string FormatType => "json";

    private static readonly Lazy<HeroPathSettings> DefaultSettings = new(() => new HeroPathSettings());

    // MCM returns no instance when it is not active: the declared default values then apply.
    public static HeroPathSettings InstanceOrDefault => Instance ?? DefaultSettings.Value;

    private const string GeneralGroupName = "General";

    [SettingPropertyBool("{=attribut_automatic_assignment_option_title}Attributes automatic assignment",
        Order = 0,
        RequireRestart = false,
        HintText =
            "{=attribut_automatic_assignment_option_hint}Should Hero's Path automatically assign the Attributes point for the heroes you assigned a template?")]
    [SettingPropertyGroup(GeneralGroupName)]
    public bool AttributAutomaticAssignment { get; set; } = true;

    [SettingPropertyBool("{=focus_automatic_assignment_option_title}Focus automatic assignment",
        Order = 1,
        RequireRestart = false,
        HintText =
            "{=focus_automatic_assignment_option_hint}Should Hero's Path automatically assign the Focus point for the heroes you assigned a template?")]
    [SettingPropertyGroup(GeneralGroupName)]
    public bool FocusAutomaticAssignment { get; set; } = true;

    [SettingPropertyBool("{=unselected_perk_random_assignment_option_title}Unselected Perk random assignment",
        Order = 2,
        RequireRestart = false,
        HintText =
            "{=unselected_perk_random_assignment_option_hint}Should Hero's Path choose a random assignment for the unselected perk in the template?")]
    [SettingPropertyGroup(GeneralGroupName)]
    public bool UnSelectedPerkRandomAssignment { get; set; } = true;

    [SettingPropertyBool("{=reset_all_perks_on_force_apply_template_title}Reset all perks using Apply Template",
        Order = 3,
        RequireRestart = false,
        HintText =
            "{=reset_all_perks_on_force_apply_template_hint}When enabled, clicking the Apply Template button in the Character Developer screen will reset all currently selected perks before applying the assigned template. This allows the template to replace perks that were already selected.")]
    [SettingPropertyGroup(GeneralGroupName)]
    public bool ResetAllPerksOnForceApplyTemplate { get; set; } = false;
}