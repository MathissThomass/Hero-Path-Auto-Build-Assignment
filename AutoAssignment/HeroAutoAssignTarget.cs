using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public class HeroAutoAssignTarget(Hero hero) : IAutoAssignTarget
{
    public Hero Hero => hero;

    public int UnspentAttributePoints =>
        hero.HeroDeveloper.UnspentAttributePoints;

    public int UnspentFocusPoints =>
        hero.HeroDeveloper.UnspentFocusPoints;

    public int GetAttributeValue(CharacterAttribute attribute) =>
        hero.GetAttributeValue(attribute);

    public int GetFocus(SkillObject skill) =>
        hero.HeroDeveloper.GetFocus(skill);

    public bool IsPerkSelected(PerkObject perk) =>
        hero.HeroDeveloper.GetPerkValue(perk);
    
    // No pending selection outside the Character Developer, so applied equals selected.
    public bool IsPerkApplied(PerkObject perk) =>
        hero.HeroDeveloper.GetPerkValue(perk);

    public IReadOnlyPropertyOwner<CharacterAttribute> GetCharacterAttributes() =>
        hero.CharacterAttributes;

    public bool CanAddFocusToSkill(SkillObject skill) =>
        hero.HeroDeveloper.CanAddFocusToSkill(skill);

    public void AddAttributePoint(CharacterAttribute attribute) =>
        hero.HeroDeveloper.AddAttribute(attribute, 1);

    public void AddFocusPoint(SkillObject skill) =>
        hero.HeroDeveloper.AddFocus(skill, 1);

    public void AddPerk(PerkObject perk) =>
        hero.HeroDeveloper.AddPerk(perk);
}