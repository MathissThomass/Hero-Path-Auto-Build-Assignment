using System;
using HeroPathAutoBuildAssignment.Models;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class TemplateSkillOverviewVM : ViewModel
{
    private readonly string _valueText;
    private readonly bool _hasValue;
    private readonly Func<string>? _extraHintProvider;
    private string _skillId;
    private SkillObject _skill;
    private BasicTooltipViewModel _hint;

    
    public TemplateSkillOverviewVM(SkillObject skillObject, float skillPriority)
        : this(skillObject,
            TemplateManagerCharacter.ClampSkillPriority(skillPriority).ToString("0.##"),
            TemplateManagerCharacter.ClampSkillPriority(skillPriority) != 0f,
            null)
    {
    }
    
    public TemplateSkillOverviewVM(SkillObject skillObject, string valueText, bool hasValue,
        Func<string>? extraHintProvider)
    {
        _skillId = skillObject.StringId;
        _skill = skillObject;
        _valueText = valueText;
        _hasValue = hasValue;
        _extraHintProvider = extraHintProvider;
        RefreshValues();
    }

    public override void RefreshValues()
    {
        base.RefreshValues();
        string name = _skill.Name.ToString();
        string desc = _skill.Description.ToString();
        var extraProvider = _extraHintProvider;
        Hint = new BasicTooltipViewModel(delegate()
        {
            GameTexts.SetVariable("STR1", name);
            GameTexts.SetVariable("STR2", desc);
            string text = GameTexts.FindText("str_string_newline_string", null).ToString();
            string? extra = extraProvider?.Invoke();
            return string.IsNullOrEmpty(extra) ? text : text + "\n" + extra;
        });
    }

    [DataSourceProperty]
    public string ValueText => _valueText;

    [DataSourceProperty] public bool HasValue => _hasValue;

    [DataSourceProperty]
    public string SkillId
    {
        get { return _skillId; }
        set
        {
            if (value != _skillId)
            {
                _skillId = value;
                OnPropertyChangedWithValue(value, "SkillId");
            }
        }
    }

    [DataSourceProperty]
    public BasicTooltipViewModel Hint
    {
        get { return _hint; }
        set
        {
            if (value != _hint)
            {
                _hint = value;
                OnPropertyChangedWithValue(value, "Hint");
            }
        }
    }
}