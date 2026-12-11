using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace HeroPathAutoBuildAssignment.Settings;

internal sealed class HeroPathSettings : AttributeGlobalSettings<HeroPathSettings>
{
    private const string GeneralGroupName = "{=general_settings_title}General";

    internal const string AutoTemplateAssignGroupName =
        "{=auto_template_assignment_title}Automatic template assignment";

    private const string NewBirthSubGroupName = "{=new_birth_assignment_title}New births";

    private const string HeroJoinsClanSubGroupName = "{=hero_joins_clan_assignment_title}Heroes joining the clan";

    private const string AutoTemplateAssignNewBirthGroupName = AutoTemplateAssignGroupName + "/" + NewBirthSubGroupName;

    private const string AutoTemplateAssignHeroJoinsClanGroupName =
        AutoTemplateAssignGroupName + "/" + HeroJoinsClanSubGroupName;

    private const string ClanNeedsDistributionName =
        "{=clan_needs_distribution_title}Distribute according to clan needs";

    private const string RandomDistributionName = "{=random_distribution_title}Random distribution";

    private const string RandomDistributionHint =
        "{=random_distribution_hint}Templates are drawn at random. The clan needs weights are ignored and left unchanged.";

    private static readonly Lazy<HeroPathSettings> DefaultSettings = new(() => new HeroPathSettings());

    private bool _assignTemplateToChildBasedOnClanNeeds = true;
    private bool _randomChildTemplateAssignment;

    private bool _assignTemplateToHeroJoinsClanBasedOnSkillLevel = true;
    private bool _assignTemplateToHeroJoinsClanBasedOnClanNeeds;
    private bool _randomHeroJoinsTemplateAssignment;

    public override string Id => "HeroPathSettings";
    public override string DisplayName => "Hero's Path - Auto Build Assignment";
    public override string FolderName => "Hero's Path";
    public override string FormatType => "json";

    // MCM returns no instance when it is not active: the declared default values then apply.
    public static HeroPathSettings InstanceOrDefault => Instance ?? DefaultSettings.Value;

    [SettingPropertyBool("{=attribut_automatic_assignment_option_title}Attributes automatic assignment",
        Order = 0,
        RequireRestart = false,
        HintText =
            "{=attribut_automatic_assignment_option_hint}Should Hero's Path automatically assign the Attributes point for the heroes you assigned a template?")]
    [SettingPropertyGroup(GeneralGroupName, GroupOrder = 0)]
    public bool AttributAutomaticAssignment { get; set; } = true;

    [SettingPropertyBool("{=focus_automatic_assignment_option_title}Focus automatic assignment",
        Order = 1,
        RequireRestart = false,
        HintText =
            "{=focus_automatic_assignment_option_hint}Should Hero's Path automatically assign the Focus point for the heroes you assigned a template?")]
    [SettingPropertyGroup(GeneralGroupName, GroupOrder = 0)]
    public bool FocusAutomaticAssignment { get; set; } = true;

    [SettingPropertyBool("{=unselected_perk_random_assignment_option_title}Unselected Perk random assignment",
        Order = 2,
        RequireRestart = false,
        HintText =
            "{=unselected_perk_random_assignment_option_hint}Should Hero's Path choose a random assignment for the unselected perk in the template?")]
    [SettingPropertyGroup(GeneralGroupName, GroupOrder = 0)]
    public bool UnSelectedPerkRandomAssignment { get; set; } = true;

    [SettingPropertyBool("{=reset_all_perks_on_force_apply_template_title}Reset all perks using Apply Template",
        Order = 3,
        RequireRestart = false,
        HintText =
            "{=reset_all_perks_on_force_apply_template_hint}When enabled, clicking the Apply Template button in the Character Developer screen will reset all currently selected perks before applying the assigned template. This allows the template to replace perks that were already selected.")]
    [SettingPropertyGroup(GeneralGroupName, GroupOrder = 0)]
    public bool ResetAllPerksOnForceApplyTemplate { get; set; } = false;

    // Automatic Template assignment settings group

    [SettingPropertyBool(AutoTemplateAssignGroupName,
        Order = 1,
        RequireRestart = false,
        IsToggle = true,
        HintText =
            "{=auto_template_assignment_hint}Automatically assigns templates to newborns and heroes joining your clan. When disabled, no template is assigned automatically.")]
    [SettingPropertyGroup(AutoTemplateAssignGroupName, GroupOrder = 1)]
    public bool AutoTemplateAssign { get; set; } = false;

    // New birth Template assignment subGroup

    [SettingPropertyBool(NewBirthSubGroupName,
        Order = 0,
        RequireRestart = false,
        IsToggle = true,
        HintText = "{=new_birth_assignment_hint}Automatically assigns a template to children born in your clan.")]
    [SettingPropertyGroup(AutoTemplateAssignNewBirthGroupName, GroupOrder = 1)]
    public bool AssignTemplateToChild { get; set; } = false;

    [SettingPropertyBool(ClanNeedsDistributionName,
        Order = 0,
        RequireRestart = false,
        HintText =
            "{=new_birth_clan_needs_distribution_hint}Assigns a template to each newborn of your clan according to the weights set on the page Hero's Path - Template clan needs weights.")]
    [SettingPropertyGroup(AutoTemplateAssignNewBirthGroupName, GroupOrder = 1)]
    public bool AssignTemplateToChildBasedOnClanNeeds
    {
        get => _assignTemplateToChildBasedOnClanNeeds;
        set => SetNewBirthDistributionMode(ref _assignTemplateToChildBasedOnClanNeeds, value);
    }

    [SettingPropertyBool(RandomDistributionName,
        Order = 1,
        RequireRestart = false,
        HintText = RandomDistributionHint)]
    [SettingPropertyGroup(AutoTemplateAssignNewBirthGroupName, GroupOrder = 1)]
    public bool RandomChildTemplateAssignment
    {
        get => _randomChildTemplateAssignment;
        set => SetNewBirthDistributionMode(ref _randomChildTemplateAssignment, value);
    }

    // Hero Joins clan assignment subGroup

    [SettingPropertyBool(HeroJoinsClanSubGroupName,
        Order = 1,
        RequireRestart = false,
        IsToggle = true,
        HintText = "{=hero_joins_clan_assignment_hint}Automatically assigns a template to heroes joining your clan.")]
    [SettingPropertyGroup(AutoTemplateAssignHeroJoinsClanGroupName, GroupOrder = 2)]
    public bool AssignTemplateToHeroJoinsClan { get; set; } = false;

    [SettingPropertyBool("{=skill_level_distribution_title}Distribute according to best skill match",
        Order = 0,
        RequireRestart = false,
        HintText =
            "{=skill_level_distribution_hint}Assigns each hero joining your clan the template whose skill priorities best match their skill levels.")]
    [SettingPropertyGroup(AutoTemplateAssignHeroJoinsClanGroupName, GroupOrder = 2)]
    public bool AssignTemplateToHeroJoinsClanBasedOnSkillLevel
    {
        get => _assignTemplateToHeroJoinsClanBasedOnSkillLevel;
        set => SetHeroJoinsClanDistributionMode(ref _assignTemplateToHeroJoinsClanBasedOnSkillLevel, value);
    }

    [SettingPropertyBool(ClanNeedsDistributionName,
        Order = 1,
        RequireRestart = false,
        HintText =
            "{=hero_joins_clan_needs_distribution_hint}Assigns a template to each hero joining your clan according to the weights set on the page Hero's Path - Template clan needs weights.")]
    [SettingPropertyGroup(AutoTemplateAssignHeroJoinsClanGroupName, GroupOrder = 2)]
    public bool AssignTemplateToHeroJoinsClanBasedOnClanNeeds
    {
        get => _assignTemplateToHeroJoinsClanBasedOnClanNeeds;
        set => SetHeroJoinsClanDistributionMode(ref _assignTemplateToHeroJoinsClanBasedOnClanNeeds, value);
    }

    [SettingPropertyBool(RandomDistributionName,
        Order = 2,
        RequireRestart = false,
        HintText = RandomDistributionHint)]
    [SettingPropertyGroup(AutoTemplateAssignHeroJoinsClanGroupName, GroupOrder = 2)]
    public bool RandomHeroJoinsTemplateAssignment
    {
        get => _randomHeroJoinsTemplateAssignment;
        set => SetHeroJoinsClanDistributionMode(ref _randomHeroJoinsTemplateAssignment, value);
    }

    // MCM writes the value straight into the property, so the exclusivity must live in the setters.
    private void SetNewBirthDistributionMode(ref bool selectedMode, bool isEnabled)
    {
        if (selectedMode == isEnabled)
        {
            return;
        }

        if (isEnabled)
        {
            _assignTemplateToChildBasedOnClanNeeds = false;
            _randomChildTemplateAssignment = false;
        }

        selectedMode = isEnabled;

        // A mode must always be active: unchecking one falls back to the default mode.
        if (!isEnabled)
        {
            _assignTemplateToChildBasedOnClanNeeds = true;
        }

        // null refreshes the whole page, so the other checkboxes update in the UI too.
        OnPropertyChanged(null);
    }

    private void SetHeroJoinsClanDistributionMode(ref bool selectedMode, bool isEnabled)
    {
        if (selectedMode == isEnabled)
        {
            return;
        }

        if (isEnabled)
        {
            _assignTemplateToHeroJoinsClanBasedOnSkillLevel = false;
            _assignTemplateToHeroJoinsClanBasedOnClanNeeds = false;
            _randomHeroJoinsTemplateAssignment = false;
        }

        selectedMode = isEnabled;

        if (!isEnabled)
        {
            _assignTemplateToHeroJoinsClanBasedOnSkillLevel = true;
        }

        OnPropertyChanged(null);
    }
}