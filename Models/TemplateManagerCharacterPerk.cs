namespace HeroPathAutoBuildAssignment.Models;

public class TemplateManagerCharacterPerk(string perkStringId, string belongToSkillStringId, bool enable)
{
    public string StringId { set; get; } = perkStringId;

    public string BelongToSkillStringId { set; get; } = belongToSkillStringId;

    public bool Enable { set; get; } = enable;
}