using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Models;

public class TemplateManagerCharacterSkill(SkillObject skillObject, string stringId, float skillPriority)
{
    public string StringId { get; set; } = stringId;
    public float SkillPriority { get; set; } = skillPriority;

    public SkillObject Skill { get; set; } = skillObject;
}