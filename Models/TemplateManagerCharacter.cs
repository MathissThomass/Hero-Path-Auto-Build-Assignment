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

    public List<TemplateManagerCharacterSkill> SkillList { get; set; }
    public List<TemplateManagerCharacterPerk> PerkList { get; set; }
    public List<Hero> HeroList { get; set; }
    private bool _isFromNewCreatedTemplate;
    private bool _isNameConfirmed;

    public TemplateCharacterDto SavedStateSnapshot { get; private set; }


    public TemplateManagerCharacter()
    {
        Name = string.Empty;
        SkillList = new List<TemplateManagerCharacterSkill>();
        PerkList = new List<TemplateManagerCharacterPerk>();
        HeroList = new List<Hero>();
        _isFromNewCreatedTemplate = false;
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
        TemplateManagerCharacterPerk? result = PerkList.FirstOrDefault(cp => cp.StringId.Equals(perk.StringId));
        if (result != null)
        {
            result.Enable = enable;
        }
        else
        {
            PerkList.Add(new TemplateManagerCharacterPerk(perk.StringId, perk.Skill.StringId, enable));
        }
    }

    public void SetPerkValue(string perkId, bool enable)
    {
        TemplateManagerCharacterPerk? result = PerkList.FirstOrDefault(cp => cp.StringId.Equals(perkId));
        if (result != null)
        {
            result.Enable = enable;
        }
    }

    public bool GetPerkValue(PerkObject perk)
    {
        return PerkList.Any(cp => cp.StringId.Equals(perk.StringId) && cp.Enable);
    }

    public void CreateNewTemplate()
    {
        var listPerks = PerkObject.All.OrderBy(p => p.RequiredSkillValue);
        var seenPerks = new HashSet<string>();
        foreach (var perk in listPerks)
        {
            if (perk == null)
            {
                continue;
            }

            var pid = perk.StringId ?? perk.GetType().Name;
            if (!seenPerks.Add(pid)) continue;
            var belongSkillId = perk.Skill?.StringId ?? string.Empty;
            var perkEntry = new TemplateManagerCharacterPerk(pid, belongSkillId, false);
            PerkList.Add(perkEntry);
        }

        var listSkills = CharacterUtils.GetSkillsWithWarSails();
        foreach (var skill in listSkills)
        {
            var pid = skill.StringId ?? skill.GetType().Name;
            var skillEntry = new TemplateManagerCharacterSkill(skill, pid, 0f);
            SkillList.Add(skillEntry);
        }
    }

    public bool GetIsFromNewCreatedTemplate()
    {
        return _isFromNewCreatedTemplate;
    }

    public void SetIsFromNewCreatedTemplate(bool newValue)
    {
        _isFromNewCreatedTemplate = newValue;
    }

    public bool GetIsNameConfirmed()
    {
        return _isNameConfirmed;
    }

    public void SetIsNameConfirmed(bool newValue)
    {
        _isNameConfirmed = newValue;
    }

    public void UpdateSavedStateSnapshot()
    {
        SavedStateSnapshot = TemplateCharacterDto.FromModel(this);
    }

    public bool HasUnsavedChanges()
    {
        if (SavedStateSnapshot == null)
            return true;

        var currentDto = TemplateCharacterDto.FromModel(this);

        string savedJson = JsonConvert.SerializeObject(SavedStateSnapshot);
        string currentJson = JsonConvert.SerializeObject(currentDto);

        return savedJson != currentJson;
    }

    public void RestoreSavedState()
    {
        if (SavedStateSnapshot == null)
        {
            return;
        }

        foreach (var templateSkill in SkillList)
        {
            templateSkill.SkillPriority = 0f;
        }

        ClearAllPerks();
        HeroList.Clear();
        SavedStateSnapshot.ApplyToModel(this);
    }
}