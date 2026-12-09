using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public class CharacterDeveloperAutoAssignTarget(CharacterDeveloperHeroItemVM vm) : IAutoAssignTarget
{
    public Hero Hero => vm.Hero;

    public int UnspentAttributePoints =>
        vm.UnspentAttributePoints;

    public int UnspentFocusPoints =>
        vm.UnspentCharacterPoints;

    public int GetAttributeValue(CharacterAttribute attribute) =>
        GetAttributeVM(attribute)?.AttributeValue ?? 0;

    public int GetFocus(SkillObject skill) =>
        GetSkillVM(skill)?.CurrentFocusLevel ?? 0;

    public bool IsPerkSelected(PerkObject perk)
    {
        return vm.PerkSelection.IsPerkSelected(perk);
    }
    
    public bool IsPerkApplied(PerkObject perk)
    {
        return vm.Hero.GetPerkValue(perk);
    }

    public IReadOnlyPropertyOwner<CharacterAttribute> GetCharacterAttributes()
    {
        return vm.CharacterAttributes;
    }

    public bool CanAddFocusToSkill(SkillObject skill)
    {
        var skillVM = GetSkillVM(skill);

        return skillVM.CanAddFocus;
    }

    public void AddAttributePoint(CharacterAttribute attribute)
    {
        var attributeVM = GetAttributeVM(attribute);

        attributeVM.ExecuteAddAttributePoint();
    }

    public void AddFocusPoint(SkillObject skill)
    {
        var skillVM = GetSkillVM(skill);

        skillVM.ExecuteAddFocus();
    }

    public void AddPerk(PerkObject perk)
    {
        var perkVM = GetPerkVM(perk);

        perkVM.ExecuteStartSelection();
    }

    private CharacterAttributeItemVM GetAttributeVM(CharacterAttribute attribute)
    {
        return vm.Attributes.FirstOrDefault(x => x.AttributeType == attribute);
    }

    private SkillVM GetSkillVM(SkillObject skill)
    {
        return vm.Skills.FirstOrDefault(x => x.Skill == skill);
    }

    private PerkVM GetPerkVM(PerkObject perk)
    {
        return vm.Skills
            .SelectMany(skillVM => skillVM.Perks)
            .FirstOrDefault(perkVM => perkVM.Perk == perk);
    }
}