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
    
    private string _nameText;
    private string _skillId;
    private MBBindingList<TemplateManagerPerkVM> _perks;
    private TemplateManagerCharacter _template;
    private bool _isInspected;
    private float _learningRate;
    private int _fullLearningRateLevel;
    private bool _canLearnSkill;
    private int _level;
    private int _maxLevel;
    private float _skillPriority;
    private int _numOfUnopenedPerks;
    private readonly Action<TemplateManagerSkillVM> _onSkillSelection;

    public TemplateManagerSkillVM(SkillObject skillObject, TemplateManagerCharacter template, float skillPriority,
        Action<TemplateManagerSkillVM> onSkillSelection)
    {
        _perks = new MBBindingList<TemplateManagerPerkVM>();
        _template = template;
        _onSkillSelection = onSkillSelection;
        Skill = skillObject;
        _skillPriority = TemplateManagerCharacter.ClampSkillPriority(skillPriority);
        SkillId = skillObject.StringId;
        NameText = skillObject.Name.ToString();
        InitializeFromTemplate();
        RefreshPerks();
        RefreshNumOfUnopenedPerks();
    }
    
    private void InitializeFromTemplate()
    {
        var maxSkillLevel = CharacterUtils.GetMaxSkillLevel(Skill);
        CanLearnSkill = true;
        FullLearningRateLevel  = maxSkillLevel;
        Level = maxSkillLevel;
        MaxLevel = maxSkillLevel;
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
    
    [DataSourceProperty]
    public MBBindingList<TemplateManagerPerkVM> Perks
    {
        get => _perks;
        set
        {
            if (value != _perks)
            {
                _perks = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public int FullLearningRateLevel
    {
        get => _fullLearningRateLevel;
        set
        {
            if (value != _fullLearningRateLevel)
            {
                _fullLearningRateLevel = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public bool CanLearnSkill
    {
        get => _canLearnSkill;
        set
        {
            if (value != _canLearnSkill)
            {
                _canLearnSkill = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public float LearningRate
    {
        get => _learningRate;
        set
        {
            if (value != _learningRate)
            {
                _learningRate = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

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
    public string NameText
    {
        get => _nameText;
        set
        {
            if (value != _nameText)
            {
                _nameText = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public string SkillId
    {
        get => _skillId;
        set
        {
            if (value != _skillId)
            {
                _skillId = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public int Level
    {
        get => _level;
        set
        {
            if (value != _level)
            {
                _level = value;
                OnPropertyChangedWithValue(value);
            }
        }
    }

    [DataSourceProperty]
    public int MaxLevel
    {
        get => _maxLevel;
        set
        {
            if (value != _maxLevel)
            {
                _maxLevel = value;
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

    [DataSourceProperty]
    public string SkillPriorityText => _skillPriority.ToString("0.##");

    [DataSourceProperty]
    public bool HasSkillPriority => _skillPriority != 0f;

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