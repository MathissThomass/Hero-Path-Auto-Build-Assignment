using System;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateManagerSkillVM : ViewModel
{
    public SkillObject Skill { get; }

    private readonly TemplateManagerCharacter _template;
    private readonly Action<TemplateManagerSkillVM> _onSkillSelection;
    private bool _isInspected;
    private float _skillPriority;
    private int _numOfUnopenedPerks;

    public TemplateManagerSkillVM(SkillObject skillObject, TemplateManagerCharacter template, float skillPriority,
        Action<TemplateManagerSkillVM> onSkillSelection)
    {
        _template = template;
        _onSkillSelection = onSkillSelection;
        Skill = skillObject;
        _skillPriority = TemplateManagerCharacter.ClampSkillPriority(skillPriority);
        SkillId = skillObject.StringId;
        NameText = skillObject.Name.ToString();
        MaxLevel = CharacterUtils.GetMaxSkillLevel(skillObject);
        RefreshPerks();
        RefreshNumOfUnopenedPerks();
    
    }

    public void RefreshSkillPerksState()
    {
        foreach (var perkVM in Perks)
        {
            perkVM.RefreshState();
        }

        RefreshNumOfUnopenedPerks();
    }

    private void ExecuteInspect()
    {
        IsInspected = true;
        _onSkillSelection(this);
    }

    private void RefreshPerks()
    {
        Perks.Clear();

        var listPerks = PerkObject.All
            .Where(p => p.Skill == Skill)
            .OrderBy(p => p.RequiredSkillValue);

        foreach (var perk in listPerks)
        {
            TemplateManagerPerkVM.PerkAlternativeType altType;

            if (perk.AlternativePerk == null)
            {
                altType = TemplateManagerPerkVM.PerkAlternativeType.NoAlternative;
            }
            else
            {
                altType = perk.StringId.CompareTo(perk.AlternativePerk.StringId) < 0
                    ? TemplateManagerPerkVM.PerkAlternativeType.FirstAlternative
                    : TemplateManagerPerkVM.PerkAlternativeType.SecondAlternative;
            }

            Perks.Add(new TemplateManagerPerkVM(perk, altType, IsPerkSelected, OnPerkSelectedChange));
        }
    }

    private void RefreshNumOfUnopenedPerks()
    {
        int num = 0;
        foreach (var perkVM in Perks)
        {
            // A pair of alternative perks is counted once, through its first perk.
            if (perkVM.CurrentState == TemplateManagerPerkVM.PerkStates.EarnedButNotSelected &&
                perkVM.AlternativeType != (int)TemplateManagerPerkVM.PerkAlternativeType.SecondAlternative)
            {
                num++;
            }
        }

        NumOfUnopenedPerks = num;
    }

    private void OnPerkSelectedChange(PerkObject perk, bool selected, TemplateManagerPerkVM perkVM)
    {
        _template.SetPerkValue(perk, selected);
        if (perk.AlternativePerk != null)
        {
            RefreshAlternativePerkState(perk.StringId);
        }

        perkVM.RefreshState();
        RefreshNumOfUnopenedPerks();
    }

    private void RefreshAlternativePerkState(string perkStringId)
    {
        if (string.IsNullOrEmpty(perkStringId)) return;

        foreach (var perkVM in Perks)
        {
            if (perkVM?.Perk.AlternativePerk == null) continue;
            if (string.IsNullOrEmpty(perkVM.Perk.AlternativePerk.StringId)) continue;
            if (perkVM.Perk.AlternativePerk.StringId != perkStringId) continue;
            perkVM.RefreshState();
            return;
        }
    }

    private bool IsPerkSelected(PerkObject perk)
    {
        return _template.GetPerkValue(perk);
    }
    
    [DataSourceProperty] public MBBindingList<TemplateManagerPerkVM> Perks { get; } = new();

    [DataSourceProperty] public string NameText { get; }

    [DataSourceProperty] public string SkillId { get; }

    [DataSourceProperty] public int MaxLevel { get; }

    // The template perk bar always shows the skill at the highest level it covers.
    [DataSourceProperty] public int Level => MaxLevel;

    [DataSourceProperty] public int FullLearningRateLevel => MaxLevel;

    [DataSourceProperty] public bool CanLearnSkill => true;

    [DataSourceProperty]
    public bool IsInspected
    {
        get => _isInspected;
        set
        {
            if (value != _isInspected)
            {
                _isInspected = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public float SkillPriority
    {
        get => _skillPriority;
        set
        {
            var roundedValue = TemplateManagerCharacter.ClampSkillPriority(value);
            if (roundedValue != _skillPriority)
            {
                _skillPriority = roundedValue;
                OnPropertyChangedWithValue(roundedValue);
                OnPropertyChanged(nameof(SkillPriorityText));
                OnPropertyChanged(nameof(HasSkillPriority));
            }
        }
    }

    [DataSourceProperty] public string SkillPriorityText => _skillPriority.ToString("0.##");

    [DataSourceProperty] public bool HasSkillPriority => _skillPriority != 0f;

    [DataSourceProperty]
    public int NumOfUnopenedPerks
    {
        get => _numOfUnopenedPerks;
        set
        {
            if (value != _numOfUnopenedPerks)
            {
                _numOfUnopenedPerks = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }
}