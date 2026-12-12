using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using HeroPathAutoBuildAssignment.ViewModels.HeroSelection;
using HeroPathAutoBuildAssignment.ViewModels.Inquiries;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels.Skills;

public class TemplateManagerSkillGridVM : ViewModel
{
    private readonly List<TemplateManagerCharacter> _allTemplates;
    private readonly bool _useWarSailsSkillGrid;
    private readonly bool _useVanillaSkillGrid;
    private readonly Action<TemplateManagerCharacter> _onSaveTemplate;
    private readonly Action _onExecuteOpenHeroSelectionForImportPerks;
    private readonly TemplateHeroSelectionPopupVM _heroSelectionPopupVm;
    private MBBindingList<TemplateManagerSkillVM> _skillsVM;
    private TemplateManagerSkillVM _currentSkillVM;
    private float _skillPriorityValue;

    // Set while the slider is synchronized with the selected skill, so the programmatic update is not written back to the template.
    private bool _suppressPriorityApply;

    private TemplateManagerCharacter Template { get; }

    public SkillObject CurrentSkillObject => _currentSkillVM.Skill;

    public TemplateManagerSkillGridVM(TemplateManagerCharacter template,
        List<TemplateManagerCharacter> allTemplates, Action<TemplateManagerCharacter> onSaveTemplate,
        Action onExecuteOpenHeroSelectionForImportPerks, TemplateHeroSelectionPopupVM heroSelectionPopupVm)
    {
        Template = template;
        _allTemplates = allTemplates;
        _skillsVM = new MBBindingList<TemplateManagerSkillVM>();
        _useWarSailsSkillGrid = CharacterUtils.IsWarSailsActive();
        _useVanillaSkillGrid = !_useWarSailsSkillGrid;
        _onSaveTemplate = onSaveTemplate;
        _onExecuteOpenHeroSelectionForImportPerks = onExecuteOpenHeroSelectionForImportPerks;
        _heroSelectionPopupVm = heroSelectionPopupVm;
        RefreshHeroSkills();
    }

    public void RefreshAllSkillPerksState()
    {
        foreach (var skillVm in _skillsVM)
        {
            skillVm.RefreshSkillPerksState();
        }
    }

    public void RefreshFromTemplate()
    {
        foreach (var skillVm in _skillsVM)
        {
            skillVm.SkillPriority = Template.GetSkillPriority(skillVm.Skill);
        }

        RefreshAllSkillPerksState();
        SyncSliderWithCurrentSkill();
    }

    public void SelectSkill(SkillObject skill)
    {
        var skillVm = SkillsVM.FirstOrDefault(skillItem => skillItem.Skill == skill);
        if (skillVm == null || skillVm == _currentSkillVM)
        {
            return;
        }

        _currentSkillVM.IsInspected = false;
        skillVm.IsInspected = true;
        CurrentSkill = skillVm;
        SyncSliderWithCurrentSkill();
    }

    public void ExecuteSaveTemplate()
    {
        if (!Template.IsFromNewCreatedTemplate || Template.IsNameConfirmed)
        {
            SaveTemplate();
        }
        else
        {
            TemplateNameInquiry.Show(OnEnterNameAfter, Template, _allTemplates);
        }
    }

    public void ExecuteOpenHeroSelectionForImportPerks()
    {
        _onExecuteOpenHeroSelectionForImportPerks();
    }

    public void OnHeroSelectionModeChanged()
    {
        OnPropertyChanged(nameof(ImportPerkButtonBrushStringId));
    }

    private void ExecuteClearSkillPerks()
    {
        Template.ClearPerkSkill(_currentSkillVM.Skill);
        _currentSkillVM.RefreshSkillPerksState();
    }

    private void ExecuteClearAllPerks()
    {
        Template.ClearAllPerks();
        RefreshAllSkillPerksState();
    }

    private void OnEnterNameAfter(string saveName)
    {
        Template.Name = saveName;
        Template.IsNameConfirmed = true;
        SaveTemplate();
    }

    private void SaveTemplate()
    {
        if (!TemplateSaveManager.SaveTemplate(Template))
        {
            TemplateFileErrorInquiry.Show([Template.Name]);
            return;
        }

        _onSaveTemplate(Template);
    }

    private void RefreshHeroSkills()
    {
        SkillsVM.Clear();
        var skillObjectList = CharacterUtils.GetSkillsInGridOrder();
        foreach (SkillObject current in skillObjectList)
        {
            SkillsVM.Add(new TemplateManagerSkillVM(current, Template,
                Template.GetSkillPriority(current), OnSkillSelectedChange));
        }

        SkillsVM[0].IsInspected = true;
        _currentSkillVM = SkillsVM[0];
        OnPropertyChanged(nameof(CurrentSkill));
        SyncSliderWithCurrentSkill();
    }

    private void OnSkillSelectedChange(TemplateManagerSkillVM templateManagerSkillVM)
    {
        if (templateManagerSkillVM != _currentSkillVM)
        {
            _currentSkillVM.IsInspected = false;
            CurrentSkill = templateManagerSkillVM;
        }

        SyncSliderWithCurrentSkill();
    }

    private void SyncSliderWithCurrentSkill()
    {
        _suppressPriorityApply = true;
        SkillPriorityValue = _currentSkillVM.SkillPriority;
        _suppressPriorityApply = false;
    }

    private void ApplyPriorityToCurrentSkill(float skillPriority)
    {
        _currentSkillVM.SkillPriority = skillPriority;
        Template.SetSkillPriority(_currentSkillVM.Skill, skillPriority);
    }

    [DataSourceProperty] public bool UseWarSailsSkillGrid => _useWarSailsSkillGrid;

    [DataSourceProperty] public bool UseVanillaSkillGrid => _useVanillaSkillGrid;

    [DataSourceProperty]
    public MBBindingList<TemplateManagerSkillVM> SkillsVM
    {
        get => _skillsVM;
        set
        {
            if (value != _skillsVM)
            {
                _skillsVM = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public TemplateManagerSkillVM CurrentSkill
    {
        get => _currentSkillVM;
        set
        {
            if (value != _currentSkillVM)
            {
                _currentSkillVM = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public float SkillPriorityValue
    {
        get => _skillPriorityValue;
        set
        {
            var roundedValue = TemplateManagerCharacter.ClampSkillPriority(value);
            if (roundedValue != _skillPriorityValue)
            {
                _skillPriorityValue = roundedValue;
                OnPropertyChangedWithValue(roundedValue);
                OnPropertyChanged(nameof(SkillPriorityValueText));
                if (!_suppressPriorityApply)
                {
                    ApplyPriorityToCurrentSkill(roundedValue);
                }
            }
        }
    }

    [DataSourceProperty] public string SkillPriorityValueText => $"{_skillPriorityValue}";

    [DataSourceProperty] public string SaveText { get; } = new TextObject("{=bV75iwKa}Save").ToString();

    [DataSourceProperty]
    public string ClearAllPerksText { get; } = new TextObject("{=clear_all_perks_text}Clear all perks").ToString();

    [DataSourceProperty]
    public string ClearAllSkillPerkText { get; } =
        new TextObject("{=clear_all_skill_perk_text}Clear this skill perks").ToString();

    [DataSourceProperty]
    public string SetSkillPriorityText { get; } =
        new TextObject("{=set_skill_priority_text}Set the priority of this skill :").ToString();

    [DataSourceProperty]
    public string ImportPerkText { get; } = new TextObject("{=import_perk_text}Import perks").ToString();

    [DataSourceProperty]
    public string ImportPerkButtonBrushStringId => _heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Single
        ? "ButtonBrush1"
        : "ButtonBrush2";
}