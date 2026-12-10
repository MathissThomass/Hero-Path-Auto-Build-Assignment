using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.ViewModels.HeroSelection;
using HeroPathAutoBuildAssignment.ViewModels.Inquiries;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateListVM : ViewModel
{
    private readonly List<TemplateManagerCharacter> _templateList;
    private readonly TemplateHeroSelectionPopupVM _heroSelectionPopupVm;
    private readonly Action<TemplateManagerCharacter> _onTemplateSelectedChanged;
    private readonly Action<TemplateManagerCharacter> _onCreateNewTemplate;
    private readonly Action<TemplateManagerCharacter> _onDeleteTemplate;
    private readonly Action<TemplateListItemVM> _onOpenHeroListToAssign;
    private readonly Action<int, int> _onTemplateMoved;
    private MBBindingList<TemplateListItemVM> _listItemVm;
    private TemplateListItemVM _currentTemplateListItemVM;

    public TemplateListVM(List<TemplateManagerCharacter> templateList,
        Action<TemplateManagerCharacter> onTemplateSelectedChanged,
        Action<TemplateManagerCharacter> onCreateNewTemplate,
        Action<TemplateManagerCharacter> onDeleteTemplate,
        TemplateHeroSelectionPopupVM heroSelectionPopupVm,
        Action<TemplateListItemVM> onOpenHeroListToAssign,
        Action<int, int> onTemplateMoved,
        int initialIndex = 0)
    {
        _templateList = templateList;
        _listItemVm = new MBBindingList<TemplateListItemVM>();
        _onTemplateSelectedChanged = onTemplateSelectedChanged;
        _onCreateNewTemplate = onCreateNewTemplate;
        _onDeleteTemplate = onDeleteTemplate;
        _onOpenHeroListToAssign = onOpenHeroListToAssign;
        _heroSelectionPopupVm = heroSelectionPopupVm;
        _onTemplateMoved = onTemplateMoved;
        RefreshTemplateList(initialIndex);
    }

    public void RefreshTemplateList(int inspectedIndex)
    {
        ListItemVM.Clear();
        for (int i = 0; i < _templateList.Count; i++)
        {
            ListItemVM.Add(new TemplateListItemVM(_templateList[i], OnTemplateSelectedChanged,
                OnMoveRequested, OnItemDropped, i, _templateList.Count));
        }

        if (ListItemVM.Count > 0)
        {
            inspectedIndex = Math.Max(0, Math.Min(inspectedIndex, ListItemVM.Count - 1));

            ListItemVM[inspectedIndex].IsInspected = true;
            _currentTemplateListItemVM = ListItemVM[inspectedIndex];
        }

        if (_heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple)
        {
            _heroSelectionPopupVm.RefreshItemListForTemplate(_templateList);
        }

        OnPropertyChanged(nameof(ListItemVM));
        OnPropertyChanged(nameof(HasTemplates));
    }

    public void ExecuteDeleteCurrent()
    {
        TemplateConfirmInquiry.Show(
            new TextObject("{=delete_template_inquiry_title}Delete current template").ToString(),
            new TextObject("{=delete_template_inquiry_text}Are you sure you want to delete the current template?")
                .ToString(),
            new TextObject("{=deletekey}Delete").ToString(),
            OnDeleteCurrentTemplate);
    }

    private void ExecuteCreateNew()
    {
        string newCreatedTemplateText = new TextObject("{=new_created_template_text}New created template").ToString();

        var newTemplate = new TemplateManagerCharacter
        {
            Name = GenerateUniqueName(newCreatedTemplateText)
        };
        _templateList.Add(newTemplate);
        var index = _templateList.Count - 1;
        RefreshTemplateList(index);
        _onCreateNewTemplate(newTemplate);
    }

    private void ExecuteDuplicateCurrentTemplate()
    {
        var original = _currentTemplateListItemVM.Template;

        var duplicateDto = TemplateCharacterDto.FromModel(original);
        duplicateDto.Name = GenerateUniqueName(
            new TextObject("{=duplicate_template_name}Duplicate {TEMPLATE_NAME}")
                .SetTextVariable("TEMPLATE_NAME", original.Name)
                .ToString());
        // A hero can only be assigned to one template, so the duplicate starts without heroes.
        duplicateDto.HeroIdList = new List<string>();

        var newTemplate = new TemplateManagerCharacter();
        duplicateDto.ApplyToModel(newTemplate);
        newTemplate.UpdateSavedStateSnapshot();

        _templateList.Add(newTemplate);
        int newTemplateIndex = _templateList.Count - 1;
        RefreshTemplateList(newTemplateIndex);
        _onCreateNewTemplate(newTemplate);
    }

    private void ExecuteRenameCurrentTemplate()
    {
        TemplateNameInquiry.Show(OnEnterNameAfter, _currentTemplateListItemVM.Template,
            _templateList, _currentTemplateListItemVM.TemplateName);
    }

    private void ExecuteOpenHeroListToAssign()
    {
        _onOpenHeroListToAssign(_currentTemplateListItemVM);
        OnPropertyChanged(nameof(HeroListButtonBrushStringId));
    }

    public void OnHeroSelectionModeChanged()
    {
        OnPropertyChanged(nameof(HeroListButtonBrushStringId));
    }

    private void OnEnterNameAfter(string newName)
    {
        var currentTemplate = _currentTemplateListItemVM.Template;

        // The default template has no file until its first save: renaming it is an unsaved change, not a file rename.
        if (!currentTemplate.IsFromNewCreatedTemplate &&
            TemplateSaveManager.SaveFileExists(_currentTemplateListItemVM.TemplateName))
        {
            if (!TemplateSaveManager.RenameSaveFile(newName, _currentTemplateListItemVM.TemplateName))
            {
                TemplateFileErrorInquiry.Show(new[] { _currentTemplateListItemVM.TemplateName });
                return;
            }

            currentTemplate.UpdateSavedStateName(newName);
        }

        var index = _listItemVm.FindIndex(listItem => listItem.Equals(_currentTemplateListItemVM));
        _currentTemplateListItemVM.TemplateName = newName;
        _templateList[index].Name = newName;
        _templateList[index].IsNameConfirmed = true;
        RefreshTemplateList(index);
    }

    private void OnTemplateSelectedChanged(TemplateListItemVM templateListItemVm)
    {
        if (templateListItemVm != _currentTemplateListItemVM)
        {
            _currentTemplateListItemVM.IsInspected = false;

            _currentTemplateListItemVM = templateListItemVm;
            _onTemplateSelectedChanged(_currentTemplateListItemVM.Template);

            if (_heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple)
            {
                _heroSelectionPopupVm.OpenForTemplate(templateListItemVm.Template,
                    _templateList);
            }
        }
    }

    private void OnDeleteCurrentTemplate()
    {
        var deletedTemplate = _currentTemplateListItemVM.Template;
        if (!TemplateSaveManager.DeleteTemplate(deletedTemplate.Name))
        {
            // The template stays in the list: its file still exists and would come back on the next load.
            TemplateFileErrorInquiry.Show(new[] { deletedTemplate.Name });
            return;
        }

        _templateList.Remove(deletedTemplate);
        _onDeleteTemplate(deletedTemplate);
        int indexToSelect = _templateList.Count > 0
            ? _templateList.Count - 1
            : 0;
        RefreshTemplateList(indexToSelect);
    }

    private string GenerateUniqueName(string baseName)
    {
        var existingNames = _templateList.Select(template => template.Name).ToList();

        // Case is ignored because template names become file names, which are case-insensitive on Windows.
        if (!existingNames.Contains(baseName, StringComparer.OrdinalIgnoreCase))
        {
            return baseName;
        }

        int counter = 2;
        string candidate;

        do
        {
            candidate = $"{baseName} {counter}";
            counter++;
        } while (existingNames.Contains(candidate, StringComparer.OrdinalIgnoreCase));

        return candidate;
    }

    private void OnMoveRequested(TemplateListItemVM item, int delta)
    {
        int oldIndex = _listItemVm.IndexOf(item);
        MoveTemplate(oldIndex, oldIndex + delta);
    }

    private void MoveTemplate(int oldIndex, int newIndex)
    {
        int count = _templateList.Count;
        if (oldIndex == newIndex || oldIndex < 0 || newIndex < 0 || oldIndex >= count || newIndex >= count)
        {
            return;
        }

        var template = _templateList[oldIndex];
        _templateList.RemoveAt(oldIndex);
        _templateList.Insert(newIndex, template);

        _onTemplateMoved(oldIndex, newIndex);
        RefreshTemplateList(newIndex);
    }

    private void OnItemDropped(TemplateListItemVM dragged, TemplateListItemVM target)
    {
        int oldIndex = _listItemVm.IndexOf(dragged);
        int newIndex = _listItemVm.IndexOf(target);
        MoveTemplate(oldIndex, newIndex);
    }

    [DataSourceProperty]
    public MBBindingList<TemplateListItemVM> ListItemVM
    {
        get => _listItemVm;
        set
        {
            if (value != _listItemVm)
            {
                _listItemVm = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public string HeroListButtonBrushStringId => _heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple
        ? "ButtonBrush1"
        : "ButtonBrush2";

    [DataSourceProperty]
    public string TemplateListTitle { get; } = new TextObject("{=template_list_title}Template list").ToString();

    [DataSourceProperty]
    public string DeleteCurrentText { get; } = new TextObject("{=delete_current_text}Delete current").ToString();

    [DataSourceProperty]
    public string CreateNewText { get; } = new TextObject("{=create_new_text}Create New").ToString();

    [DataSourceProperty]
    public string DuplicateCurrentTemplateText { get; } =
        new TextObject("{=duplicate_current_template_text}Duplicate current template").ToString();

    [DataSourceProperty]
    public string RenameCurrentTemplateText { get; } =
        new TextObject("{=rename_current_template_text}Rename current template").ToString();

    [DataSourceProperty]
    public string AssignToHeroText { get; } = new TextObject("{=assign_to_hero_text}Assign to hero").ToString();

    [DataSourceProperty] public bool HasTemplates => _templateList.Count > 0;
}