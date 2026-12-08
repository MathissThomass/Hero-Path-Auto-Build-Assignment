using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

internal static class PerkCapRules
{
    private static CharacterDevelopmentModel DevelopmentModel => Campaign.Current.Models.CharacterDevelopmentModel;
    
    internal static bool HasRoomForFocusPoint(IAutoAssignTarget target, TemplateManagerCharacter template,
        SkillObject skill)
    {
        var maxFocus = DevelopmentModel.MaxFocusPerSkill;
        var currentFocus = target.GetFocus(skill);
        return currentFocus + 1 + CountPendingFocusBonuses(target, template, skill) <= maxFocus;
    }

    internal static bool HasRoomForAttributePoint(IAutoAssignTarget target, TemplateManagerCharacter template,
        CharacterAttribute attribute)
    {
        var maxAttribute = DevelopmentModel.MaxAttribute;
        var currentAttribute = target.GetAttributeValue(attribute);
        return currentAttribute + 1 + CountPendingAttributeBonuses(target, template, attribute) <= maxAttribute;
    }

    internal static PerkObject ChoosePerkRespectingCaps(IAutoAssignTarget target, PerkObject perk)
    {
        if (!GrantsBlockedBonus(target, perk))
        {
            return perk;
        }

        var alternative = perk.AlternativePerk;
        if (alternative == null || GrantsSameBlockedBonus(target, perk, alternative))
        {
            return perk;
        }

        return alternative;
    }

    private static int CountPendingFocusBonuses(IAutoAssignTarget target, TemplateManagerCharacter template,
        SkillObject skill)
    {
        if (skill != DefaultSkills.OneHanded && skill != DefaultSkills.TwoHanded)
        {
            return 0;
        }

        return IsTemplatePerkStillPending(target, template, DefaultPerks.Crafting.WeaponMasterSmith) ? 1 : 0;
    }

    private static int CountPendingAttributeBonuses(IAutoAssignTarget target, TemplateManagerCharacter template,
        CharacterAttribute attribute)
    {
        var count = 0;
        foreach (var perk in EnumerateAttributeGrantingPerks(attribute))
        {
            if (IsTemplatePerkStillPending(target, template, perk))
            {
                count++;
            }
        }

        return count;
    }

    private static bool IsTemplatePerkStillPending(IAutoAssignTarget target, TemplateManagerCharacter template,
        PerkObject? perk)
    {
        // A perk chosen in the Character Developer is only applied on Done, so its bonus is not in the VM values yet.
        if (perk == null || !template.GetPerkValue(perk) || target.IsPerkApplied(perk))
        {
            return false;
        }

        var alternative = perk.AlternativePerk;
        return alternative == null || !target.IsPerkSelected(alternative);
    }

    private static bool GrantsBlockedBonus(IAutoAssignTarget target, PerkObject perk)
    {
        foreach (var bonus in GetPerkBonuses(perk))
        {
            if (IsBonusAtCap(target, bonus))
            {
                return true;
            }
        }

        return false;
    }

    private static bool GrantsSameBlockedBonus(IAutoAssignTarget target, PerkObject chosen, PerkObject alternative)
    {
        foreach (var blocked in GetPerkBonuses(chosen))
        {
            if (!IsBonusAtCap(target, blocked))
            {
                continue;
            }

            foreach (var other in GetPerkBonuses(alternative))
            {
                if (blocked.Attribute != null && blocked.Attribute == other.Attribute)
                {
                    return true;
                }

                if (blocked.Skill != null && blocked.Skill == other.Skill)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsBonusAtCap(IAutoAssignTarget target, PerkBonus bonus)
    {
        if (bonus.Attribute != null)
        {
            return target.GetAttributeValue(bonus.Attribute) >= DevelopmentModel.MaxAttribute;
        }

        if (bonus.Skill != null)
        {
            return target.GetFocus(bonus.Skill) >= DevelopmentModel.MaxFocusPerSkill;
        }

        return false;
    }

    private static IEnumerable<PerkObject> EnumerateAttributeGrantingPerks(CharacterAttribute attribute)
    {
        return PerkObject.All.Where(perk =>
            GetPerkBonuses(perk).Any(bonus => bonus.Attribute == attribute));
    }

    private static IEnumerable<PerkBonus> GetPerkBonuses(PerkObject perk)
    {
        if (perk == DefaultPerks.Crafting.VigorousSmith || perk == DefaultPerks.Athletics.Strong)
        {
            yield return new PerkBonus(DefaultCharacterAttributes.Vigor, null);
        }
        else if (perk == DefaultPerks.Crafting.StrongSmith || perk == DefaultPerks.Athletics.Steady)
        {
            yield return new PerkBonus(DefaultCharacterAttributes.Control, null);
        }
        else if (perk == DefaultPerks.Crafting.EnduringSmith || perk == DefaultPerks.Athletics.Durable)
        {
            yield return new PerkBonus(DefaultCharacterAttributes.Endurance, null);
        }
        else if (perk == DefaultPerks.Crafting.WeaponMasterSmith)
        {
            yield return new PerkBonus(null, DefaultSkills.OneHanded);
            yield return new PerkBonus(null, DefaultSkills.TwoHanded);
        }
    }

    private readonly struct PerkBonus(CharacterAttribute? attribute, SkillObject? skill)
    {
        public CharacterAttribute? Attribute { get; } = attribute;
        public SkillObject? Skill { get; } = skill;
    }
}