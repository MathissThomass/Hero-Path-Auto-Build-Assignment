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
    // Selected state: includes perks picked in the Character Developer but not yet applied to the hero.
    bool GetPerkValue(PerkObject perk);
    // Applied state: only perks already owned by the hero.
    bool IsPerkApplied(PerkObject perk);
    IReadOnlyPropertyOwner<CharacterAttribute> GetCharacterAttributes();

    bool CanAddFocusToSkill(SkillObject skill);

    void AddAttributePoint(CharacterAttribute attribute);
    void AddFocusPoint(SkillObject skill);
    void AddPerk(PerkObject perk);
}