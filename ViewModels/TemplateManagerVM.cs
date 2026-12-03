using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.State;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateManagerVM : ViewModel
{
    private readonly List<TemplateManagerCharacter> _templateManagerCharacterList;
    private readonly Dictionary<TemplateManagerCharacter, TemplateManagerSkillGridVM> _skillGridByTemplate = new();
    private readonly TemplateListVM _templateListVM;
    private TemplateHeroSelectionPopupVM _heroSelectionPopupVm;
    private TemplateManagerCharacter _currentTemplate;
    private string _cancelLbl;
    private string _doneLbl;
    private HintViewModel _resetHint;
    private bool _hasOrderChanged;

    /// <summary>
    /// Ids of heroes that already had a template when the screen opened.
    /// <see cref="TemplateManagerScreen"/> uses it on close to catch up only heroes newly assigned during the session.
    /// </summary>
    public HashSet<string> HeroesAssignedAtOpen { get; }

    public TemplateManagerVM(TemplateManagerState templateManagerState)
    {
        _templateManagerCharacterList = TemplateSaveManager.LoadSavedTemplatesList();
        if (_templateManagerCharacterList.Count == 0)
        {
            _templateManagerCharacterList.Add(CreateDefaultTemplate());
        }

        _heroSelectionPopupVm = new TemplateHeroSelectionPopupVM();
        _heroSelectionPopupVm.SetTemplateList(_templateManagerCharacterList);

        int selectedIndex = TemplateHeroUtils.FindTemplateIndexForHero(_templateManagerCharacterList,
            templateManagerState.SelectedHero);
        _currentTemplate = _templateManagerCharacterList[selectedIndex];


        foreach (var template in _templateManagerCharacterList)
        {
            _skillGridByTemplate[template] = CreateSkillGridVm(template);
        }

        _templateListVM = new TemplateListVM(_templateManagerCharacterList, OnTemplateCharacterSelectedChange,
            OnCreateNewTemplate, OnDeleteTemplate, _heroSelectionPopupVm, OnOpenHeroListToAssign, OnTemplateMoved,
            selectedIndex);

        _cancelLbl = new TextObject("{=3CpNUnVl}Cancel").ToString();
        _doneLbl = new TextObject("{=WiNRdfsm}Done").ToString();
        _resetHint = new HintViewModel(GameTexts.FindText("str_reset", null), null);
        HeroesAssignedAtOpen = CollectAssignedHeroIds(_templateManagerCharacterList);
        _heroSelectionPopupVm.ModeChanged += () =>
        {
            _templateListVM.OnHeroSelectionModeChanged();
            TemplateSkillGridVM?.OnHeroSelectionModeChanged();
        };
        RefreshValues();
    }

    public override void RefreshValues()
    {
        base.RefreshValues();
        OnPropertyChanged(nameof(CancelLbl));
        OnPropertyChanged(nameof(DoneLbl));
        OnPropertyChanged(nameof(TemplateListVM));
        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    public void ExecuteCancel()
    {
        bool hasUnsavedTemplate = _templateManagerCharacterList.Any(template =>
            template.GetIsFromNewCreatedTemplate() || template.HasUnsavedChanges());

        if (hasUnsavedTemplate || _hasOrderChanged)
        {
            string unsavedInquiryTitle =
                new TextObject("{=unsaved_inquiry_title}There is some unsaved template").ToString();
            string unsavedInquiryText =
                new TextObject("{=unsaved_inquiry_text}Are you sure you want to continue?").ToString();

            var inquiry = new InquiryData(
                titleText: unsavedInquiryTitle,
                text: unsavedInquiryText,
                isAffirmativeOptionShown: true,
                isNegativeOptionShown: true,
                affirmativeText: new TextObject("{=unsaved_inquiry_continue_text}Continue").ToString(),
                negativeText: new TextObject("{=3CpNUnVl}Cancel").ToString(),
                affirmativeAction: Close,
                negativeAction: InformationManager.HideInquiry
            );
            InformationManager.ShowInquiry(inquiry);
        }
        else
        {
            Close();
        }
    }

    public void ExecuteDone()
    {
        foreach (var template in _templateManagerCharacterList)
        {
            _skillGridByTemplate[template].SaveUsingCurrentName();
        }

        TemplateSaveManager.SaveTemplateOrder(_templateManagerCharacterList.Select(template => template.Name));
        Close();
    }

    public void ExecuteReset()
    {
        int previousIndex = _templateManagerCharacterList.IndexOf(_currentTemplate);

        RemoveNewlyCreatedTemplates();
        RestoreUnsavedTemplates();

        int selectedIndex = _templateManagerCharacterList.IndexOf(_currentTemplate);
        if (selectedIndex < 0)
        {
            selectedIndex = Math.Max(0, Math.Min(previousIndex, _templateManagerCharacterList.Count - 1));
        }

        _templateListVM.RefreshTemplateList(selectedIndex);
        if (_templateManagerCharacterList.Count == 0)
        {
            return;
        }

        _currentTemplate = _templateManagerCharacterList[selectedIndex];
        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    public void ExecuteDeleteSelectedTemplate()
    {
        _templateListVM.ExecuteDeleteCurrent();
    }

    private void Close()
    {
        GameStateManager.Current.PopState();
    }

    private static TemplateManagerCharacter CreateDefaultTemplate()
    {
        var defaultTemplate = new TemplateManagerCharacter
        {
            Name = new TextObject("{=new_created_template_text}New created template").ToString()
        };
        defaultTemplate.CreateNewTemplate();
        defaultTemplate.UpdateSavedStateSnapshot();
        return defaultTemplate;
    }

    private void RemoveNewlyCreatedTemplates()
    {
        var newlyCreatedTemplates = _templateManagerCharacterList
            .Where(template => template.GetIsFromNewCreatedTemplate())
            .ToList();

        foreach (var newlyCreatedTemplate in newlyCreatedTemplates)
        {
            _templateManagerCharacterList.Remove(newlyCreatedTemplate);
            _skillGridByTemplate.Remove(newlyCreatedTemplate);
        }
    }

    private static HashSet<string> CollectAssignedHeroIds(List<TemplateManagerCharacter> templates)
    {
        var heroIds = new HashSet<string>();
        foreach (var template in templates)
        {
            if (template?.HeroList == null)
            {
                continue;
            }

            foreach (var hero in template.HeroList)
            {
                if (hero != null && !string.IsNullOrEmpty(hero.StringId))
                {
                    heroIds.Add(hero.StringId);
                }
            }
        }

        return heroIds;
    }

    private void RestoreUnsavedTemplates()
    {
        foreach (var template in _templateManagerCharacterList)
        {
            if (!template.HasUnsavedChanges())
            {
                continue;
            }

            template.RestoreSavedState();
            _skillGridByTemplate[template].RefreshFromTemplate();
        }
    }

    private TemplateManagerSkillGridVM CreateSkillGridVm(TemplateManagerCharacter template)
    {
        return new TemplateManagerSkillGridVM(template, OnSaveTemplate,
            OnExecuteOpenHeroSelectionForImportPerks, _heroSelectionPopupVm);
    }

    private void ImportAllPerksFromHeroToCurrentTemplate(Hero hero)
    {
        _currentTemplate.ClearAllPerks();
        TemplateHeroUtils.CopyPerksFromHeroToTemplate(_currentTemplate, hero);
        TemplateSkillGridVM?.RefreshAllSkillPerksState();
    }

    private void OnTemplateCharacterSelectedChange(TemplateManagerCharacter selectedTemplate, int index)
    {
        _currentTemplate = selectedTemplate;
        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    private void OnCreateNewTemplate(TemplateManagerCharacter newTemplate)
    {
        newTemplate.SetIsFromNewCreatedTemplate(true);
        _skillGridByTemplate[newTemplate] = CreateSkillGridVm(newTemplate);
        _currentTemplate = newTemplate;
        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    private void OnDeleteTemplate(TemplateManagerCharacter deletedTemplate)
    {
        _skillGridByTemplate.Remove(deletedTemplate);
        if (_templateManagerCharacterList.Count == 0)
        {
            return;
        }

        _currentTemplate = _templateManagerCharacterList[_templateManagerCharacterList.Count - 1];
        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    private void OnSaveTemplate(TemplateManagerCharacter savedTemplate)
    {
        savedTemplate.SetIsFromNewCreatedTemplate(false);
        int savedTemplateIndex = _templateManagerCharacterList.IndexOf(savedTemplate);
        if (savedTemplateIndex < 0)
        {
            return;
        }

        _templateListVM.RefreshTemplateList(savedTemplateIndex);
    }

    private void OnOpenHeroListToAssign(TemplateListItemVM currentTemplateListItemVm)
    {
        if (_heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple)
        {
            _heroSelectionPopupVm.Close();
            return;
        }

        var currentTemplate = currentTemplateListItemVm.TemplateCharacter;
        _heroSelectionPopupVm.OpenForTemplate(currentTemplate, _templateManagerCharacterList);
    }

    private void OnExecuteOpenHeroSelectionForImportPerks()
    {
        if (_heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Single)
        {
            _heroSelectionPopupVm.Close();
            return;
        }

        _heroSelectionPopupVm.OpenForSingleHeroSelection(ImportAllPerksFromHeroToCurrentTemplate);
    }

    private void OnTemplateMoved(int oldIndex, int newIndex)
    {
        _currentTemplate = _templateManagerCharacterList[newIndex];
        _hasOrderChanged = true;
        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    [DataSourceProperty]
    public string CancelLbl
    {
        get => _cancelLbl;
        set
        {
            if (_cancelLbl != value)
            {
                _cancelLbl = value;
                OnPropertyChanged(nameof(CancelLbl));
            }
        }
    }

    [DataSourceProperty]
    public string DoneLbl
    {
        get => _doneLbl;
        set
        {
            if (_doneLbl != value)
            {
                _doneLbl = value;
                OnPropertyChanged(nameof(DoneLbl));
            }
        }
    }

    [DataSourceProperty]
    public HintViewModel ResetHint
    {
        get => _resetHint;
        set
        {
            if (value != _resetHint)
            {
                _resetHint = value;
                OnPropertyChangedWithValue(value, nameof(ResetHint));
            }
        }
    }

    [DataSourceProperty]
    public TemplateManagerSkillGridVM? TemplateSkillGridVM =>
        _skillGridByTemplate.TryGetValue(_currentTemplate, out var skillGridVm) ? skillGridVm : null;

    [DataSourceProperty]
    public TemplateListVM TemplateListVM
    {
        get { return _templateListVM; }
    }

    [DataSourceProperty]
    public TemplateHeroSelectionPopupVM HeroSelectionPopupVm
    {
        get { return _heroSelectionPopupVm; }
        set
        {
            if (value != _heroSelectionPopupVm)
            {
                _heroSelectionPopupVm = value;
                OnPropertyChangedWithValue(value, "HeroSelectionPopupVm");
            }
        }
    }

    [DataSourceProperty]
    public string TitleTemplateText { get; set; } = new TextObject("{=templates_title}Templates").ToString();
}