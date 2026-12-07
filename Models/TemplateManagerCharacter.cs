using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.Models;

public class TemplateManagerCharacter
{
    public string Name { get; set; }

    public List<TemplateManagerCharacterSkill> SkillList { get; }
    public List<TemplateManagerCharacterPerk> PerkList { get; }
    public List<Hero> HeroList { get; }

    // Ids of saved heroes missing from the player clan of the loaded campaign: kept so that saving does not erase the assignments of another campaign.
    public List<string> AbsentHeroIdList { get; }
    public bool IsFromNewCreatedTemplate { get; set; }
    public bool IsNameConfirmed { get; set; }

    // State at the last load or save. Used to detect unsaved changes and to restore them on reset.
    private TemplateCharacterDto SavedStateSnapshot { get; set; }


    public TemplateManagerCharacter()
    {
        Name = string.Empty;
        SkillList = CreateSkillEntries();
        PerkList = CreatePerkEntries();
        HeroList = new List<Hero>();
        AbsentHeroIdList = new List<string>();
    }

    public void SetSkillPriority(SkillObject skill, float skillPriority)
    {
        SetSkillPriority(skill.StringId, skillPriority);
    }

    public void SetSkillPriority(string skillId, float skillPriority)
    {
        TemplateManagerCharacterSkill? result = SkillList.FirstOrDefault(obj => obj.StringId.Equals(skillId));
        if (result != null)
        {
            result.SkillPriority = ClampSkillPriority(skillPriority);
        }
    }

    public float GetSkillPriority(SkillObject skill)
    {
        TemplateManagerCharacterSkill? result = SkillList.FirstOrDefault((obj) => obj.StringId.Equals(skill.StringId));
        if (result != null)
        {
            return result.SkillPriority;
        }

        return 0f;
    }

    // Priority range: -1 excludes the skill from focus and attribute assignment, 0 is neutral, 1 doubles its weight (weight is multiplied by 1 + priority).
    public static float ClampSkillPriority(float skillPriority)
    {
        var rounded = MathF.Round(skillPriority, 1);
        if (rounded < -1f)
        {
            return -1f;
        }

        if (rounded > 1f)
        {
            return 1f;
        }

        return rounded;
    }

    public void ClearPerkSkill(SkillObject skill)
    {
        List<TemplateManagerCharacterPerk> results =
            PerkList.FindAll((obj) => obj.BelongToSkillStringId.Equals(skill.StringId));

        if (!results.IsEmpty())
        {
            foreach (TemplateManagerCharacterPerk perk in results)
            {
                perk.Enable = false;
            }
        }
    }

    public void ClearAllPerks()
    {
        foreach (TemplateManagerCharacterPerk perk in PerkList)
        {
            perk.Enable = false;
        }
    }

    public void SetPerkValue(PerkObject perk, bool enable)
    {
        TemplateManagerCharacterPerk? perkEntry = FindPerkEntry(perk.StringId);
        if (perkEntry != null)
        {
            perkEntry.Enable = enable;
        }
        else
        {
            PerkList.Add(new TemplateManagerCharacterPerk(perk.StringId, perk.Skill.StringId, enable));
        }
    }

    // A saved perk id unknown to the loaded game (e.g. a perk from an unloaded mod) is ignored, so it is dropped on the next save.
    public void SetPerkValue(string perkId, bool enable)
    {
        TemplateManagerCharacterPerk? perkEntry = FindPerkEntry(perkId);
        if (perkEntry != null)
        {
            perkEntry.Enable = enable;
        }
    }

    public bool GetPerkValue(PerkObject perk)
    {
        return FindPerkEntry(perk.StringId)?.Enable ?? false;
    }

    public void UpdateSavedStateSnapshot()
    {
        SavedStateSnapshot = TemplateCharacterDto.FromModel(this);
    }

    // The file of a saved template is renamed right away: the snapshot must follow, or Reset would bring the old name back.
    public void UpdateSavedStateName(string templateName)
    {
        SavedStateSnapshot.Name = templateName;
    }

    public bool HasUnsavedChanges()
    {
        var currentDto = TemplateCharacterDto.FromModel(this);

        string savedJson = JsonConvert.SerializeObject(SavedStateSnapshot);
        string currentJson = JsonConvert.SerializeObject(currentDto);

        return savedJson != currentJson;
    }

    public void RestoreSavedState()
    {
        foreach (var templateSkill in SkillList)
        {
            templateSkill.SkillPriority = 0f;
        }

        ClearAllPerks();
        HeroList.Clear();
        AbsentHeroIdList.Clear();
        SavedStateSnapshot.ApplyToModel(this);
    }

    private static List<TemplateManagerCharacterSkill> CreateSkillEntries()
    {
        return CharacterUtils.GetSkillsInGridOrder()
            .Select(skill => new TemplateManagerCharacterSkill(skill, 0f))
            .ToList();
    }

    private static List<TemplateManagerCharacterPerk> CreatePerkEntries()
    {
        var perkEntries = new List<TemplateManagerCharacterPerk>();
        var addedPerkIds = new HashSet<string>();

        foreach (var perk in PerkObject.All.OrderBy(perk => perk.RequiredSkillValue))
        {
            if (addedPerkIds.Add(perk.StringId))
            {
                perkEntries.Add(new TemplateManagerCharacterPerk(perk.StringId, perk.Skill?.StringId ?? string.Empty,
                    false));
            }
        }

        return perkEntries;
    }

    private TemplateManagerCharacterPerk? FindPerkEntry(string perkId)
    {
        return PerkList.FirstOrDefault(perkEntry => perkEntry.StringId.Equals(perkId));
    }
}