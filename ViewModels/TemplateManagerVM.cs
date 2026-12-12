using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.State;
using HeroPathAutoBuildAssignment.Utils;
using HeroPathAutoBuildAssignment.ViewModels.HeroSelection;
using HeroPathAutoBuildAssignment.ViewModels.Inquiries;
using HeroPathAutoBuildAssignment.ViewModels.Skills;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateManagerVM : ViewModel
{
    private readonly List<TemplateManagerCharacter> _templateList;
    private readonly Dictionary<TemplateManagerCharacter, TemplateManagerSkillGridVM> _skillGridByTemplate = new();
    private readonly TemplateListVM _templateListVM;
    private readonly TemplateHeroSelectionPopupVM _heroSelectionPopupVm;
    private TemplateManagerCharacter _currentTemplate;
    private bool _hasOrderChanged;
    private SkillObject? _lastSelectedSkill;
    private readonly List<TemplateManagerCharacter> _templateOrderAtOpen;

    /// <summary>
    /// Heroes that already had a template when the screen opened.
    /// <see cref="TemplateManagerScreen"/> uses it on close to catch up only heroes newly assigned during the session.
    /// </summary>
    public HashSet<Hero> HeroesAssignedAtOpen { get; }

    public TemplateManagerVM(TemplateManagerState templateManagerState)
    {
        _templateList = TemplateSaveManager.LoadSavedTemplatesList();
        if (_templateList.Count == 0)
        {
            _templateList.Add(CreateDefaultTemplate());
        }

        _templateOrderAtOpen = new List<TemplateManagerCharacter>(_templateList);

        _heroSelectionPopupVm = new TemplateHeroSelectionPopupVM();
        _heroSelectionPopupVm.SetTemplateList(_templateList);

        int selectedIndex = TemplateHeroUtils.FindTemplateIndexForHero(_templateList,
            templateManagerState.SelectedHero);
        _currentTemplate = _templateList[selectedIndex];


        foreach (var template in _templateList)
        {
            _skillGridByTemplate[template] = CreateSkillGridVm(template);
        }

        _templateListVM = new TemplateListVM(_templateList, SetCurrentTemplate,
            OnCreateNewTemplate, OnDeleteTemplate, _heroSelectionPopupVm, OnOpenHeroListToAssign, OnTemplateMoved,
            selectedIndex);

        HeroesAssignedAtOpen = CollectAssignedHeroes(_templateList);
        _heroSelectionPopupVm.ModeChanged += () =>
        {
            _templateListVM.OnHeroSelectionModeChanged();
            TemplateSkillGridVM?.OnHeroSelectionModeChanged();
        };
    }

    public void ExecuteCancel()
    {
        bool hasUnsavedTemplate = _templateList.Any(IsSaveRequired);

        if (hasUnsavedTemplate || _hasOrderChanged)
        {
            TemplateConfirmInquiry.Show(
                new TextObject("{=unsaved_inquiry_title}There is some unsaved template").ToString(),
                new TextObject("{=unsaved_inquiry_text}Are you sure you want to continue?").ToString(),
                new TextObject("{=unsaved_inquiry_continue_text}Continue").ToString(),
                Close);
        }
        else
        {
            Close();
        }
    }

    public void ExecuteDone()
    {
        TemplateBackupManager.CreateBackup();

        var templatesToSave = _templateList.Where(IsSaveRequired).ToList();

        // Checked before writing anything: templates already written could not be undone by Reset.
        var unwritableTemplateNames = templatesToSave
            .Where(template => !TemplateSaveManager.IsWritable(template))
            .Select(template => template.Name)
            .ToList();
        if (unwritableTemplateNames.Count > 0)
        {
            // The screen stays open so the unsaved edits are not lost.
            TemplateFileErrorInquiry.Show(unwritableTemplateNames);
            return;
        }

        // Saved directly: the screen closes right after, so the template list is not rebuilt for each saved template.
        var failedTemplateNames = new List<string>();
        foreach (var template in templatesToSave)
        {
            if (!TemplateSaveManager.SaveTemplate(template))
            {
                failedTemplateNames.Add(template.Name);
            }
        }

        if (failedTemplateNames.Count > 0)
        {
            TemplateFileErrorInquiry.Show(failedTemplateNames);
            return;
        }

        TemplateOrderStore.Save(_templateList.Select(template => template.Name));
        Close();
    }

    public void ExecuteReset()
    {
        RememberSelectedSkill();
        int previousIndex = _templateList.IndexOf(_currentTemplate);

        RemoveNewlyCreatedTemplates();
        RestoreOriginalOrder();
        RestoreUnsavedTemplates();

        int selectedIndex = _templateList.IndexOf(_currentTemplate);
        if (selectedIndex < 0)
        {
            selectedIndex = Math.Max(0, Math.Min(previousIndex, _templateList.Count - 1));
        }

        _templateListVM.RefreshTemplateList(selectedIndex);
        if (_templateList.Count == 0)
        {
            return;
        }

        SetCurrentTemplate(_templateList[selectedIndex]);
    }

    public void ExecuteDeleteSelectedTemplate()
    {
        RememberSelectedSkill();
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
        defaultTemplate.UpdateSavedStateSnapshot();
        return defaultTemplate;
    }

    private static bool IsSaveRequired(TemplateManagerCharacter template)
    {
        return template.IsFromNewCreatedTemplate || template.HasUnsavedChanges();
    }

    private void RemoveNewlyCreatedTemplates()
    {
        var newlyCreatedTemplates = _templateList
            .Where(template => template.IsFromNewCreatedTemplate)
            .ToList();

        foreach (var newlyCreatedTemplate in newlyCreatedTemplates)
        {
            _templateList.Remove(newlyCreatedTemplate);
            _skillGridByTemplate.Remove(newlyCreatedTemplate);
        }
    }

    private void RestoreOriginalOrder()
    {
        var restoredOrder = _templateOrderAtOpen.Where(_templateList.Contains).ToList();
        _templateList.Clear();
        _templateList.AddRange(restoredOrder);
        _hasOrderChanged = false;
    }

    private static HashSet<Hero> CollectAssignedHeroes(List<TemplateManagerCharacter> templates)
    {
        return templates.SelectMany(template => template.HeroList).ToHashSet();
    }

    private void RestoreUnsavedTemplates()
    {
        foreach (var template in _templateList)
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
        return new TemplateManagerSkillGridVM(template, _templateList, OnSaveTemplate,
            OnExecuteOpenHeroSelectionForImportPerks, _heroSelectionPopupVm);
    }

    private void ImportAllPerksFromHeroToCurrentTemplate(Hero hero)
    {
        _currentTemplate.ClearAllPerks();
        TemplateHeroUtils.CopyPerksFromHeroToTemplate(_currentTemplate, hero);
        TemplateSkillGridVM?.RefreshAllSkillPerksState();
    }

    // The grid of the previous template may already be removed (delete, reset), so the last known skill is kept as fallback.
    private void RememberSelectedSkill()
    {
        _lastSelectedSkill = TemplateSkillGridVM?.CurrentSkillObject ?? _lastSelectedSkill;
    }

    // Keeps the selected skill across templates so perks can be compared.
    private void SetCurrentTemplate(TemplateManagerCharacter template)
    {
        RememberSelectedSkill();
        _currentTemplate = template;

        if (_lastSelectedSkill != null)
        {
            TemplateSkillGridVM?.SelectSkill(_lastSelectedSkill);
        }

        OnPropertyChanged(nameof(TemplateSkillGridVM));
    }

    private void OnCreateNewTemplate(TemplateManagerCharacter newTemplate)
    {
        newTemplate.IsFromNewCreatedTemplate = true;
        _skillGridByTemplate[newTemplate] = CreateSkillGridVm(newTemplate);
        SetCurrentTemplate(newTemplate);
    }

    private void OnDeleteTemplate(TemplateManagerCharacter deletedTemplate)
    {
        _skillGridByTemplate.Remove(deletedTemplate);
        if (_templateList.Count == 0)
        {
            return;
        }

        SetCurrentTemplate(_templateList[_templateList.Count - 1]);
    }

    private void OnSaveTemplate(TemplateManagerCharacter savedTemplate)
    {
        savedTemplate.IsFromNewCreatedTemplate = false;
        int savedTemplateIndex = _templateList.IndexOf(savedTemplate);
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

        var currentTemplate = currentTemplateListItemVm.Template;
        _heroSelectionPopupVm.OpenForTemplate(currentTemplate, _templateList);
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
        _hasOrderChanged = true;
        SetCurrentTemplate(_templateList[newIndex]);
    }

    [DataSourceProperty] public string CancelLbl { get; } = new TextObject("{=3CpNUnVl}Cancel").ToString();

    [DataSourceProperty] public string DoneLbl { get; } = new TextObject("{=WiNRdfsm}Done").ToString();

    [DataSourceProperty] public HintViewModel ResetHint { get; } = new(GameTexts.FindText("str_reset"));

    [DataSourceProperty]
    public TemplateManagerSkillGridVM? TemplateSkillGridVM =>
        _skillGridByTemplate.TryGetValue(_currentTemplate, out var skillGridVm) ? skillGridVm : null;

    [DataSourceProperty] public TemplateListVM TemplateListVM => _templateListVM;

    [DataSourceProperty] public TemplateHeroSelectionPopupVM HeroSelectionPopupVm => _heroSelectionPopupVm;

    [DataSourceProperty]
    public string TitleTemplateText { get; } = new TextObject("{=templates_title}Templates").ToString();
}