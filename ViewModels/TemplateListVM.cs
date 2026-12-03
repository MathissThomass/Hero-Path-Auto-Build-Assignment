using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateListVM : ViewModel
{
    private readonly List<TemplateManagerCharacter> _templateManagerCharacterList;
    private readonly TemplateHeroSelectionPopupVM _heroSelectionPopupVm;
    private readonly Action<TemplateManagerCharacter, int> _onTemplateSelectedChanged;
    private readonly Action<TemplateManagerCharacter> _onCreateNewTemplate;
    private readonly Action<TemplateManagerCharacter> _onDeleteTemplate;
    private readonly Action<TemplateListItemVM> _onOpenHeroListToAssign;
    private readonly Action<int, int> _onTemplateMoved;
    private MBBindingList<TemplateListItemVM> _listItemVm;
    private TemplateListItemVM _currentTemplateListItemVM;

    public TemplateListVM(List<TemplateManagerCharacter> templateManagerCharacterList,
        Action<TemplateManagerCharacter, int> onTemplateSelectedChanged,
        Action<TemplateManagerCharacter> onCreateNewTemplate,
        Action<TemplateManagerCharacter> onDeleteTemplate,
        TemplateHeroSelectionPopupVM heroSelectionPopupVm,
        Action<TemplateListItemVM> onOpenHeroListToAssign,
        Action<int, int> onTemplateMoved,
        int initialIndex = 0)
    {
        _templateManagerCharacterList = templateManagerCharacterList;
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
        for (int i = 0; i < _templateManagerCharacterList.Count; i++)
        {
            ListItemVM.Add(new TemplateListItemVM(_templateManagerCharacterList[i], OnTemplateSelectedChanged,
                OnMoveRequested, OnItemDropped, i, _templateManagerCharacterList.Count));
        }

        if (ListItemVM.Count > 0)
        {
            inspectedIndex = Math.Max(0, Math.Min(inspectedIndex, ListItemVM.Count - 1));

            ListItemVM[inspectedIndex].IsInspected = true;
            _currentTemplateListItemVM = ListItemVM[inspectedIndex];
        }

        if (_heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple)
        {
            _heroSelectionPopupVm.RefreshItemListForTemplate(_templateManagerCharacterList);
        }

        OnPropertyChanged("ListItemVM");
    }

    public void ExecuteDeleteCurrent()
    {
        string deleteTemplateInquiryTitle =
            new TextObject("{=delete_template_inquiry_title}Delete current template").ToString();
        string deleteTemplateInquiryText =
            new TextObject("{=delete_template_inquiry_text}Are you sure you want to delete the current template?")
                .ToString();
        string deleteBtnText = new TextObject("{=deletekey}Delete").ToString();
        string cancelBtnText = new TextObject("{=3CpNUnVl}Cancel").ToString();

        var inquiry = new InquiryData(
            titleText: deleteTemplateInquiryTitle,
            text: deleteTemplateInquiryText,
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            affirmativeText: deleteBtnText,
            negativeText: cancelBtnText,
            affirmativeAction: OnDeleteCurrentTemplate,
            negativeAction: InformationManager.HideInquiry
        );
        InformationManager.ShowInquiry(inquiry);
    }

    private void ExecuteCreateNew()
    {
        string newCreatedTemplateText = new TextObject("{=new_created_template_text}New created template").ToString();

        var newTemplate = new TemplateManagerCharacter
        {
            Name = GenerateUniqueName(newCreatedTemplateText)
        };
        newTemplate.CreateNewTemplate();
        _templateManagerCharacterList.Add(newTemplate);
        var index = _templateManagerCharacterList.Count - 1;
        RefreshTemplateList(index);
        _onCreateNewTemplate(newTemplate);
    }

    private void ExecuteDuplicateCurrentTemplate()
    {
        var original = _currentTemplateListItemVM.TemplateCharacter;

        var originalHeroList = original.HeroList;
        string json;

        try
        {
            original.HeroList = new List<Hero>();
            json = JsonConvert.SerializeObject(original);
        }
        finally
        {
            original.HeroList = originalHeroList;
        }

        var newTemplate = JsonConvert.DeserializeObject<TemplateManagerCharacter>(json);
        newTemplate.Name = GenerateUniqueName("Duplicate " + newTemplate.Name);
        newTemplate.UpdateSavedStateSnapshot();
        _templateManagerCharacterList.Add(newTemplate);
        var index = _templateManagerCharacterList.Count - 1;
        RefreshTemplateList(index);
        _onCreateNewTemplate(newTemplate);
    }

    private void ExecuteRenameCurrentTemplate()
    {
        string newTemplateInquiryTitle =
            new TextObject("{=new_template_inquiry_title}Enter the template name").ToString();
        string newTemplateInquiryText = new TextObject("{=new_template_inquiry_text}New template name :").ToString();

        var textInquiry = new TextInquiryData(
            titleText: newTemplateInquiryTitle,
            text: newTemplateInquiryText,
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            affirmativeText: GameTexts.FindText("str_done", null).ToString(),
            negativeText: GameTexts.FindText("str_cancel", null).ToString(),
            affirmativeAction: OnEnterNameAfter,
            negativeAction: InformationManager.HideInquiry,
            textCondition: TemplateSaveManager.CheckIfNameExists,
            defaultInputText: _currentTemplateListItemVM.TemplateName
        );
        InformationManager.ShowTextInquiry(textInquiry);
    }

    private void ExecuteOpenHeroListToAssign()
    {
        _onOpenHeroListToAssign(_currentTemplateListItemVM);
        OnPropertyChanged("HeroListButtonBrushStringId");
    }

    public void OnHeroSelectionModeChanged()
    {
        OnPropertyChanged("HeroListButtonBrushStringId");
    }

    private void OnEnterNameAfter(string newName)
    {
        if (!_currentTemplateListItemVM.TemplateCharacter.GetIsFromNewCreatedTemplate())
        {
            TemplateSaveManager.RenameSaveFile(newName, _currentTemplateListItemVM.TemplateName);
        }

        var index = _listItemVm.FindIndex(obj => obj.Equals(_currentTemplateListItemVM));
        _currentTemplateListItemVM.TemplateName = newName;
        _templateManagerCharacterList[index].Name = newName;
        _templateManagerCharacterList[index].SetIsNameConfirmed(true);
        RefreshTemplateList(index);
    }

    public void OnTemplateSelectedChanged(TemplateListItemVM templateListItemVm)
    {
        if (templateListItemVm != _currentTemplateListItemVM)
        {
            if (_currentTemplateListItemVM != null)
            {
                _currentTemplateListItemVM.IsInspected = false;
            }

            CurrentTemplateItemVM = templateListItemVm;
            int index = _listItemVm.IndexOf(templateListItemVm);
            _onTemplateSelectedChanged(CurrentTemplateItemVM.TemplateCharacter, index);

            if (_heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple)
            {
                _heroSelectionPopupVm.OpenForTemplate(templateListItemVm.TemplateCharacter,
                    _templateManagerCharacterList);
            }
        }
    }

    private void OnDeleteCurrentTemplate()
    {
        var deletedTemplate = _currentTemplateListItemVM.TemplateCharacter;
        TemplateSaveManager.DeleteTemplate(deletedTemplate.Name);

        _templateManagerCharacterList.Remove(deletedTemplate);
        _onDeleteTemplate(deletedTemplate);
        int indexToSelect = _templateManagerCharacterList.Count > 0
            ? _templateManagerCharacterList.Count - 1
            : 0;
        RefreshTemplateList(indexToSelect);
    }

    private string GenerateUniqueName(string baseName)
    {
        var existingNames = _templateManagerCharacterList.Select(t => t.Name).ToList();

        if (!existingNames.Contains(baseName))
        {
            return baseName;
        }

        int counter = 2;
        string candidate;

        do
        {
            candidate = $"{baseName} {counter}";
            counter++;
        } while (existingNames.Contains(candidate));

        return candidate;
    }
    
    private void OnMoveRequested(TemplateListItemVM item, int delta)
    {
        int oldIndex = _listItemVm.IndexOf(item);
        MoveTemplate(oldIndex, oldIndex + delta);
    }

    public void MoveTemplate(int oldIndex, int newIndex)
    {
        int count = _templateManagerCharacterList.Count;
        if (oldIndex == newIndex || oldIndex < 0 || newIndex < 0 || oldIndex >= count || newIndex >= count)
        {
            return;
        }

        var template = _templateManagerCharacterList[oldIndex];
        _templateManagerCharacterList.RemoveAt(oldIndex);
        _templateManagerCharacterList.Insert(newIndex, template);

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
        get { return _listItemVm; }
        set
        {
            if (value != _listItemVm)
            {
                _listItemVm = value;
                OnPropertyChangedWithValue(value, "ListItemVM");
            }
        }
    }

    [DataSourceProperty]
    public TemplateListItemVM CurrentTemplateItemVM
    {
        get { return _currentTemplateListItemVM; }
        set
        {
            if (value != _currentTemplateListItemVM)
            {
                _currentTemplateListItemVM = value;
                OnPropertyChangedWithValue(value, "CurrentTemplateItemVM");
            }
        }
    }

    [DataSourceProperty]
    public string HeroListButtonBrushStringId
    {
        get
        {
            return _heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Multiple ? "ButtonBrush1" : "ButtonBrush2";
        }
    }

    [DataSourceProperty]
    public string TemplateListTitle { get; set; } = new TextObject("{=template_list_title}Template list").ToString();

    [DataSourceProperty]
    public string DeleteCurrentText { get; set; } = new TextObject("{=delete_current_text}Delete current").ToString();

    [DataSourceProperty]
    public string CreateNewText { get; set; } = new TextObject("{=create_new_text}Create New").ToString();

    [DataSourceProperty]
    public string DuplicateCurrentTemplateText { get; set; } =
        new TextObject("{=duplicate_current_template_text}Duplicate current template").ToString();

    [DataSourceProperty]
    public string RenameCurrentTemplateText { get; set; } =
        new TextObject("{=rename_current_template_text}Rename current template").ToString();

    [DataSourceProperty]
    public string AssignToHeroText { get; set; } = new TextObject("{=assign_to_hero_text}Assign to hero").ToString();
}