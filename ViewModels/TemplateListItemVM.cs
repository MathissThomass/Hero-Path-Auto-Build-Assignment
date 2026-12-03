using System;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateListItemVM : ViewModel
{
    private bool _isInspected;
    private string _templateName;
    private readonly Action<TemplateListItemVM> _onTemplateSelection;
    private MBBindingList<TemplateSkillOverviewVM> _skillsVm;
    private readonly bool _useWarSailsSkillGrid;
    private readonly bool _useVanillaSkillGrid;
    public TemplateManagerCharacter TemplateCharacter { get; }
    private readonly Action<TemplateListItemVM, int> _onMoveRequested;
    private readonly bool _canMoveUp;
    private readonly bool _canMoveDown;
    private readonly Action<TemplateListItemVM, TemplateListItemVM> _onDropped;

    public TemplateListItemVM(TemplateManagerCharacter templateManagerCharacter,
        Action<TemplateListItemVM> onTemplateSelection, 
        Action<TemplateListItemVM, int> onMoveRequested,
        Action<TemplateListItemVM, TemplateListItemVM> onDropped,
        int index, int totalCount)
    {
        _isInspected = false;
        _templateName = templateManagerCharacter.Name;
        TemplateCharacter = templateManagerCharacter;
        _onTemplateSelection = onTemplateSelection;
        _onMoveRequested = onMoveRequested;
        _canMoveUp = index < totalCount - 1;
        _canMoveDown = index > 0;
        _onDropped = onDropped;
        _skillsVm = new MBBindingList<TemplateSkillOverviewVM>();
        _useWarSailsSkillGrid = CharacterUtils.IsWarSailsActive();
        _useVanillaSkillGrid = !_useWarSailsSkillGrid;
        RefreshSkillsVm(templateManagerCharacter);
    }

    [DataSourceProperty] public bool UseWarSailsSkillGrid => _useWarSailsSkillGrid;

    [DataSourceProperty] public bool UseVanillaSkillGrid => _useVanillaSkillGrid;

    private void OnTemplateSelected()
    {
        IsInspected = true;
        _onTemplateSelection(this);
    }

    public void RefreshSkillsVm(TemplateManagerCharacter templateManagerCharacter)
    {
        SkillsVm.Clear();

        var skillList = CharacterUtils.GetSkillsWithWarSails();
        foreach (var skill in skillList)
        {
            var skillPriority = templateManagerCharacter.GetSkillPriority(skill);
            SkillsVm.Add(new TemplateSkillOverviewVM(skill, skillPriority));
        }

        OnPropertyChanged("SkillsVm");
    }

    public void ExecuteMoveUp() => _onMoveRequested(this, 1);

    public void ExecuteMoveDown() => _onMoveRequested(this, -1);

    public void ExecuteDrop(TemplateListItemVM draggedItem, int index)
    {
        if (draggedItem == null || ReferenceEquals(draggedItem, this))
        {
            return;
        }

        _onDropped(draggedItem, this);
    }

    [DataSourceProperty]
    public string TemplateName
    {
        get { return _templateName; }
        set
        {
            if (_templateName != value)
            {
                _templateName = value;
                OnPropertyChangedWithValue(value, "TemplateName");
            }
        }
    }

    [DataSourceProperty]
    public bool IsInspected
    {
        get { return _isInspected; }
        set
        {
            if (value != _isInspected)
            {
                _isInspected = value;
                OnPropertyChangedWithValue(value, "IsInspected");
            }
        }
    }

    [DataSourceProperty]
    public MBBindingList<TemplateSkillOverviewVM> SkillsVm
    {
        get { return _skillsVm; }
        set
        {
            if (_skillsVm != value)
            {
                _skillsVm = value;
                OnPropertyChangedWithValue(value, "SkillsVm");
            }
        }
    }

    [DataSourceProperty] public bool CanMoveUp => _canMoveUp;

    [DataSourceProperty] public bool CanMoveDown => _canMoveDown;
}