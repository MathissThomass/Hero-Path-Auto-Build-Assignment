using System;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateManagerSkillGridVM : ViewModel
{
    public TemplateManagerCharacter TemplateCharacter { get; }
    private readonly bool _useWarSailsSkillGrid;
    private readonly bool _useVanillaSkillGrid;
    private readonly Action<TemplateManagerCharacter> _onSaveTemplate;
    private readonly Action _onExecuteOpenHeroSelectionForImportPerks;
    private readonly TemplateHeroSelectionPopupVM _heroSelectionPopupVm;
    private MBBindingList<TemplateManagerSkillVM> _skillsVM;
    private TemplateManagerSkillVM _currentSkillVM;
    private float _skillPriorityValue = 0f;
    private bool _suppressPriorityApply;

    public TemplateManagerSkillGridVM(TemplateManagerCharacter templateCharacter,
        Action<TemplateManagerCharacter> onSaveTemplate, Action onExecuteOpenHeroSelectionForImportPerks,
        TemplateHeroSelectionPopupVM heroSelectionPopupVm)
    {
        TemplateCharacter = templateCharacter;
        _skillsVM = new MBBindingList<TemplateManagerSkillVM>();
        _useWarSailsSkillGrid = CharacterUtils.IsWarSailsActive();
        _useVanillaSkillGrid = !_useWarSailsSkillGrid;
        _onSaveTemplate = onSaveTemplate;
        _onExecuteOpenHeroSelectionForImportPerks = onExecuteOpenHeroSelectionForImportPerks;
        _heroSelectionPopupVm = heroSelectionPopupVm;
        RefreshHeroSkills();
    }

    [DataSourceProperty] public bool UseWarSailsSkillGrid => _useWarSailsSkillGrid;

    [DataSourceProperty] public bool UseVanillaSkillGrid => _useVanillaSkillGrid;

    [DataSourceProperty]
    public MBBindingList<TemplateManagerSkillVM> SkillsVM
    {
        get { return _skillsVM; }
        set
        {
            if (value != _skillsVM)
            {
                _skillsVM = value;
                OnPropertyChangedWithValue(value, "SkillsVM");
            }
        }
    }

    [DataSourceProperty]
    public TemplateManagerSkillVM CurrentSkill
    {
        get { return _currentSkillVM; }
        set
        {
            if (value != _currentSkillVM)
            {
                _currentSkillVM = value;
                OnPropertyChangedWithValue(value, "CurrentSkill");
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
                OnPropertyChangedWithValue(roundedValue, "SkillPriorityValue");
                OnPropertyChanged("SkillPriorityValueText");
                if (!_suppressPriorityApply)
                {
                    ApplyPriorityToCurrentSkill(roundedValue);
                }
            }
        }
    }

    [DataSourceProperty]
    public string SkillPriorityValueText
    {
        get { return $"{_skillPriorityValue}"; }
    }

    private void ExecuteClearSkillPerks()
    {
        TemplateCharacter.ClearPerkSkill(_currentSkillVM.Skill);
        _currentSkillVM.RefreshSkillPerksState();
    }

    private void ExecuteClearAllPerks()
    {
        TemplateCharacter.ClearAllPerks();
        RefreshAllSkillPerksState();
    }

    public void SaveUsingCurrentName()
    {
        SaveTemplate();
    }

    public void ExecuteSaveTemplate()
    {
        if (!TemplateCharacter.GetIsFromNewCreatedTemplate() || TemplateCharacter.GetIsNameConfirmed())
        {
            SaveTemplate();
        }
        else
        {
            var textInquiry = new TextInquiryData(
                titleText: "Enter the template name",
                text: "Template name :",
                isAffirmativeOptionShown: true,
                isNegativeOptionShown: true,
                affirmativeText: GameTexts.FindText("str_done", null).ToString(),
                negativeText: GameTexts.FindText("str_cancel", null).ToString(),
                affirmativeAction: OnEnterNameAfter,
                negativeAction: InformationManager.HideInquiry,
                textCondition: TemplateSaveManager.CheckIfNameExists
            );
            InformationManager.ShowTextInquiry(textInquiry);
        }
    }

    public void ExecuteOpenHeroSelectionForImportPerks()
    {
        _onExecuteOpenHeroSelectionForImportPerks();
    }

    public void OnHeroSelectionModeChanged()
    {
        OnPropertyChanged("ImportPerkButtonBrushStringId");
    }

    private void OnEnterNameAfter(string saveName)
    {
        TemplateCharacter.Name = saveName;
        TemplateCharacter.SetIsNameConfirmed(true);
        SaveTemplate();
    }

    private void SaveTemplate()
    {
        var data = TemplateCharacterDto.FromModel(TemplateCharacter);
        TemplateSaveManager.SaveTemplate(data);
        TemplateCharacter.UpdateSavedStateSnapshot();
        _onSaveTemplate(TemplateCharacter);
    }

    private void RefreshHeroSkills()
    {
        SkillsVM.Clear();
        var skillObjectList = CharacterUtils.GetSkillsWithWarSails();
        foreach (SkillObject current in skillObjectList)
        {
            SkillsVM.Add(new TemplateManagerSkillVM(current, TemplateCharacter,
                TemplateCharacter.GetSkillPriority(current), OnSkillSelectedChange));
        }

        SkillsVM[0].IsInspected = true;
        _currentSkillVM = SkillsVM[0];
        OnPropertyChanged("CurrentSkill");
        SyncSliderWithCurrentSkill();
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
            skillVm.SkillPriority = TemplateCharacter.GetSkillPriority(skillVm.Skill);
        }

        RefreshAllSkillPerksState();
        SyncSliderWithCurrentSkill();
    }

    public void OnSkillSelectedChange(TemplateManagerSkillVM templateManagerSkillVM)
    {
        if (templateManagerSkillVM != _currentSkillVM)
        {
            _currentSkillVM.IsInspected = false;
            CurrentSkill = templateManagerSkillVM;
        }

        SyncSliderWithCurrentSkill();
    }

    public void SyncSliderWithCurrentSkill()
    {
        if (_currentSkillVM == null)
        {
            return;
        }

        _suppressPriorityApply = true;
        SkillPriorityValue = _currentSkillVM.SkillPriority;
        _suppressPriorityApply = false;
    }

    private void ApplyPriorityToCurrentSkill(float skillPriority)
    {
        if (_currentSkillVM == null)
        {
            return;
        }

        _currentSkillVM.SkillPriority = skillPriority;
        TemplateCharacter.SetSkillPriority(_currentSkillVM.Skill, skillPriority);
    }

    [DataSourceProperty] public string SaveText { get; set; } = new TextObject("{=bV75iwKa}Save").ToString();

    [DataSourceProperty]
    public string ClearAllPerksText { get; set; } = new TextObject("{=clear_all_perks_text}Clear all perks").ToString();

    [DataSourceProperty]
    public string ClearAllSkillPerkText { get; set; } =
        new TextObject("{=clear_all_skill_perk_text}Clear this skill perks").ToString();

    [DataSourceProperty]
    public string SetSkillPriorityText { get; set; } =
        new TextObject("{=set_skill_priority_text}Set the priority of this skill :").ToString();

    [DataSourceProperty]
    public string ImportPerkText { get; set; } = new TextObject("{=import_perk_text}Import perk").ToString();

    [DataSourceProperty]
    public string ImportPerkButtonBrushStringId
    {
        get { return _heroSelectionPopupVm.CurrentMode == HeroSelectionMode.Single ? "ButtonBrush1" : "ButtonBrush2"; }
    }
}