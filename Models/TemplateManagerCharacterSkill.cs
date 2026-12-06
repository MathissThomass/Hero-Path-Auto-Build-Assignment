using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Models;

public class TemplateManagerCharacterSkill(SkillObject skillObject, float skillPriority)
{
    public SkillObject Skill { get; set; } = skillObject;
    
    public string StringId => Skill.StringId;
    
    public float SkillPriority { get; set; } = skillPriority;
}