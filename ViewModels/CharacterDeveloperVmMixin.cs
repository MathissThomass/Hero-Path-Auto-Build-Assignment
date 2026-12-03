using System.Collections.Generic;
using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using HeroPathAutoBuildAssignment.Behaviors;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Services;
using HeroPathAutoBuildAssignment.Settings;
using HeroPathAutoBuildAssignment.State;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Core.ViewModelCollection.Selector;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

[ViewModelMixin("RefreshValues")]
internal class CharacterDeveloperVmMixin : BaseViewModelMixin<CharacterDeveloperVM>
{
    private readonly CharacterDeveloperVM _vm;
    private bool _canApplyTemplate = false;

    private SelectorVM<SelectorItemVM> _templateSelector;
    private List<TemplateManagerCharacter?> _selectorTemplates = new();
    private bool _canSelectTemplate;

    public CharacterDeveloperVmMixin(CharacterDeveloperVM vm) : base(vm)
    {
        _vm = vm;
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
        var currentHero = _vm.CurrentCharacter?.Hero;
        bool canApply = false;

        if (currentHero != null)
        {
            var templateList = TemplateStore.Instance.TemplateList;
            var heroTemplate = CharacterUtils.FindHeroAssignedTemplate(currentHero, templateList);
            canApply = heroTemplate != null;
        }

        if (_canApplyTemplate != canApply)
        {
            _canApplyTemplate = canApply;
            OnPropertyChangedWithValue(canApply, nameof(CanApplyTemplate));
        }
    }

    private void UpdateTemplateSelector()
    {
        var templates = TemplateStore.Instance.TemplateList;
        var currentHero = _vm.CurrentCharacter?.Hero;

        CanSelectTemplate = templates.Count > 0;

        if (!CanSelectTemplate || currentHero == null)
            return;

        _selectorTemplates.Clear();
        _selectorTemplates.Add(null);

        var items = new List<TextObject> { new TextObject("{=koX9okuG}None") };

        foreach (var template in templates)
        {
            _selectorTemplates.Add(template);
            items.Add(new TextObject(template.Name));
        }

        var assignedTemplate = CharacterUtils.FindHeroAssignedTemplate(currentHero, templates);
        int selectedIndex = assignedTemplate == null ? 0 : _selectorTemplates.IndexOf(assignedTemplate);

        TemplateSelector = new SelectorVM<SelectorItemVM>(items, selectedIndex, OnTemplateSelectionChanged);
    }

    private void OnTemplateSelectionChanged(SelectorVM<SelectorItemVM> selector)
    {
        var currentHero = _vm.CurrentCharacter?.Hero;
        if (currentHero == null)
            return;

        int selectedIndex = selector.SelectedIndex;

        if (selectedIndex < 0 || selectedIndex >= _selectorTemplates.Count)
            return;

        var selectedTemplate = _selectorTemplates[selectedIndex];

        TemplateStore.Instance.AssignHeroToTemplate(currentHero, selectedTemplate);

        UpdateCanApplyTemplate();
    }

    public override void OnRefresh()
    {
        base.OnRefresh();
        UpdateCanApplyTemplate();
        UpdateTemplateSelector();
    }

    [DataSourceMethod]
    public void ExecuteOpenTemplateManager() => OpenTemplate();

    [DataSourceMethod]
    public void ExecuteForceApplyTemplate() => ForceApplyTemplate();

    [DataSourceProperty]
    public SelectorVM<SelectorItemVM> TemplateSelector
    {
        get => _templateSelector;
        set
        {
            if (value != _templateSelector)
            {
                _templateSelector = value;
                OnPropertyChanged(nameof(TemplateSelector));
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
                OnPropertyChangedWithValue(value, nameof(CanSelectTemplate));
            }
        }
    }

    private void OpenTemplate()
    {
        _vm.ExecuteReset();
        var gameState = GameStateManager.Current.CreateState<TemplateManagerState>();
        gameState.SelectedHero = _vm.CurrentCharacter?.Hero;
        GameStateManager.Current.PushState(gameState, 0);
    }

    private void ForceApplyTemplate()
    {
        var currentHero = _vm.CurrentCharacter?.Hero;
        var templateList = TemplateStore.Instance.TemplateList;

        if (currentHero == null)
        {
            return;
        }

        var heroTemplate = CharacterUtils.FindHeroAssignedTemplate(currentHero, templateList);

        if (heroTemplate == null)
        {
            return;
        }

        var settings = HeroPathSettings.Instance;
        if (settings is { ResetAllPerksOnForceApplyTemplate: true })
        {
            PerkSnapshot.TakeAndClear(currentHero);
            _vm.RefreshValues();
        }

        var target = new CharacterDeveloperAutoAssignTarget(_vm.CurrentCharacter);

        AutoAssign.CatchUpAssignedHero(target, heroTemplate);
        _vm.RefreshValues();
    }

    [DataSourceProperty]
    public bool CanApplyTemplate
    {
        get { return _canApplyTemplate; }
        set
        {
            if (value != _canApplyTemplate)
            {
                _canApplyTemplate = value;
                OnPropertyChangedWithValue(value, "CanApplyTemplate");
            }
        }
    }

    [DataSourceProperty]
    public string TitleTemplateText { get; set; } = new TextObject("{=templates_title}Templates").ToString();

    [DataSourceProperty]
    public string ForceApplyTemplateText { get; set; } =
        new TextObject("{=templates_force_apply}Apply Template").ToString();

    [DataSourceProperty]
    public HintViewModel ApplyTemplateHint { get; set; } = new HintViewModel(new TextObject(
        "{=templates_force_apply_hint}Applies the hero assigned template by automatically assigning available attribute, focus points and perks. Existing assignments will not be changed.{newline}Use This button if automatic assignment stops working or after resetting attributes, focus points or perks with another mod."));
}