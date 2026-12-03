using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public interface IAutoAssignTarget
{
    Hero Hero { get; }

    int UnspentAttributePoints { get; }
    int UnspentFocusPoints { get; }

    int GetAttributeValue(CharacterAttribute attribute);
    int GetFocus(SkillObject skill);
    bool GetPerkValue(PerkObject perk);
    IReadOnlyPropertyOwner<CharacterAttribute> GetCharacterAttributes();

    bool CanAddFocusToSkill(SkillObject skill);

    void AddAttributePoint(CharacterAttribute attribute);
    void AddFocusPoint(SkillObject skill);
    void AddPerk(PerkObject perk);
}