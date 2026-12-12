using System.Collections.Generic;
using System.Linq;
using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.HarmonyPatches;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Settings;
using HeroPathAutoBuildAssignment.State;
using HeroPathAutoBuildAssignment.Utils;
using HeroPathAutoBuildAssignment.ViewModels.Inquiries;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Core.ViewModelCollection.Selector;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

/// <summary>
/// Adds the template controls (Templates button, Apply Template button, template dropdown) to the vanilla Character Developer screen.
/// </summary>
[ViewModelMixin("RefreshValues")]
internal class CharacterDeveloperVmMixin : BaseViewModelMixin<CharacterDeveloperVM>
{
    private readonly CharacterDeveloperVM _vm;
    private bool _canApplyTemplate;
    private SelectorVM<SelectorItemVM> _templateSelector;
    private readonly List<TemplateManagerCharacter?> _selectorTemplates;
    private bool _canSelectTemplate;
    private Hero? CurrentHero => _vm.CurrentCharacter?.Hero;

    public CharacterDeveloperVmMixin(CharacterDeveloperVM vm) : base(vm)
    {
        _vm = vm;
        _selectorTemplates = new();
    }

    public override void OnRefresh()
    {
        base.OnRefresh();
        UpdateCanApplyTemplate();
        UpdateTemplateSelector();
    }

    protected override void OnViewModelPropertyChanged(string propertyName)
    {
        base.OnViewModelPropertyChanged(propertyName);

        if (propertyName == nameof(CharacterDeveloperVM.CurrentCharacter))
        {
            UpdateCanApplyTemplate();
            UpdateTemplateSelector();
        }
    }

    private void UpdateCanApplyTemplate()
    {
        CanApplyTemplate = FindCurrentHeroTemplate() != null;
    }

    private void UpdateTemplateSelector()
    {
        var templateList = TemplateStore.Instance.TemplateList;
        var currentHero = CurrentHero;

        CanSelectTemplate = templateList.Count > 0;

        if (!CanSelectTemplate || currentHero == null)
            return;

        _selectorTemplates.Clear();
        // Index 0 is the None entry: this list stays aligned with the selector items.
        _selectorTemplates.Add(null);

        var items = new List<TextObject> { new("{=koX9okuG}None") };

        foreach (var template in templateList.AsEnumerable().Reverse())
        {
            _selectorTemplates.Add(template);
            // Template names are user input: passed as a variable so braces are not parsed as TextObject markup.
            items.Add(new TextObject("{TEMPLATE_NAME}").SetTextVariable("TEMPLATE_NAME", template.Name));
        }

        TemplateSelector =
            new SelectorVM<SelectorItemVM>(items, GetAssignedTemplateIndex(), OnTemplateSelectionChanged);
    }

    private void OnTemplateSelectionChanged(SelectorVM<SelectorItemVM> selector)
    {
        var currentHero = CurrentHero;
        if (currentHero == null)
            return;

        int selectedIndex = selector.SelectedIndex;

        if (selectedIndex < 0 || selectedIndex >= _selectorTemplates.Count)
            return;

        var selectedTemplate = _selectorTemplates[selectedIndex];

        if (!TemplateStore.Instance.TryAssignHeroToTemplate(currentHero, selectedTemplate, out var unsavedTemplateName))
        {
            if (unsavedTemplateName != null)
            {
                TemplateFileErrorInquiry.Show([unsavedTemplateName]);
            }

            // The assignment did not change: the dropdown goes back to the template the hero still has.
            selector.SelectedIndex = GetAssignedTemplateIndex();
        }

        UpdateCanApplyTemplate();
    }

    private int GetAssignedTemplateIndex()
    {
        var assignedTemplate = FindCurrentHeroTemplate();
        return assignedTemplate == null ? 0 : _selectorTemplates.IndexOf(assignedTemplate);
    }

    private TemplateManagerCharacter? FindCurrentHeroTemplate()
    {
        var currentHero = CurrentHero;
        return currentHero == null
            ? null
            : TemplateHeroUtils.FindHeroAssignedTemplate(currentHero, TemplateStore.Instance.TemplateList);
    }

    [DataSourceMethod]
    public void ExecuteOpenTemplateManager()
    {
        // Pending Character Developer changes are discarded before leaving the screen.
        _vm.ExecuteReset();
        var templateManagerState = GameStateManager.Current.CreateState<TemplateManagerState>();
        templateManagerState.SelectedHero = CurrentHero;
        GameStateManager.Current.PushState(templateManagerState);
    }

    [DataSourceMethod]
    public void ExecuteForceApplyTemplate()
    {
        var currentHero = CurrentHero;
        var heroTemplate = FindCurrentHeroTemplate();

        if (currentHero == null || heroTemplate == null)
        {
            return;
        }

        if (HeroPathSettings.InstanceOrDefault.ResetAllPerksOnForceApplyTemplate)
        {
            PerkSnapshot.TakeAndClear(currentHero);
            // The assignment reads perk selection from the VM, so it must see the cleared perks.
            _vm.RefreshValues();
        }

        if (_vm.CurrentCharacter != null)
        {
            var autoAssignTarget = new CharacterDeveloperAutoAssignTarget(_vm.CurrentCharacter);
            CharacterDeveloperPatches.IsCharacterSelectorRefreshSuppressed = true;
            try
            {
                AutoAssign.CatchUpAssignedHero(autoAssignTarget, heroTemplate);
            }
            finally
            {
                CharacterDeveloperPatches.IsCharacterSelectorRefreshSuppressed = false;
            }

            CharacterDeveloperPatches.RefreshCharacterSelector(_vm);
        }
    }

    [DataSourceProperty]
    public SelectorVM<SelectorItemVM> TemplateSelector
    {
        get => _templateSelector;
        set
        {
            if (value != _templateSelector)
            {
                _templateSelector = value;
                OnPropertyChanged();
            }
        }
    }

    [DataSourceProperty]
    public bool CanSelectTemplate
    {
        get => _canSelectTemplate;
        set
        {
            if (value != _canSelectTemplate)
            {
                _canSelectTemplate = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public bool CanApplyTemplate
    {
        get => _canApplyTemplate;
        set
        {
            if (value != _canApplyTemplate)
            {
                _canApplyTemplate = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public string TitleTemplateText { get; } = new TextObject("{=templates_title}Templates").ToString();

    [DataSourceProperty]
    public string ForceApplyTemplateText { get; } =
        new TextObject("{=templates_force_apply}Apply Template").ToString();

    [DataSourceProperty]
    public HintViewModel ApplyTemplateHint { get; } = new HintViewModel(new TextObject(
        "{=templates_force_apply_hint}Applies the hero's assigned template by automatically assigning available attribute points, focus points and perks.{newline}Existing assignments will not be changed, unless the option to reset all perks when using this button is enabled.{newline}Use this button if automatic assignment stops working or after resetting attributes, focus points or perks with another mod or to reset perks with the activated options in MCM."));
}