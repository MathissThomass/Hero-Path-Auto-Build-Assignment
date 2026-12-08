using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Models;

// Public property names are the JSON keys of the saved template files: renaming one breaks existing templates.
public class TemplateCharacterDto
{
    public string Name { get; set; }
    public Dictionary<string, float> SkillPriorityById { get; set; }
    public List<string> EnabledPerkIdList { get; set; }
    public List<string> HeroIdList { get; set; }

    private TemplateCharacterDto()
    {
        Name = string.Empty;
        SkillPriorityById = new Dictionary<string, float>();
        EnabledPerkIdList = new List<string>();
        HeroIdList = new List<string>();
    }

    public static TemplateCharacterDto FromModel(TemplateManagerCharacter model)
    {
        return new TemplateCharacterDto
        {
            Name = model.Name,
            SkillPriorityById = model.SkillList.ToDictionary(skill => skill.StringId, skill => skill.SkillPriority),
            EnabledPerkIdList = model.PerkList.Where(perk => perk.Enable).Select(perk => perk.StringId).ToList(),
            HeroIdList = model.HeroList.Select(hero => hero.StringId).Concat(model.AbsentHeroIdList).ToList(),
        };
    }

    // Heroes missing from the player clan of the loaded campaign are kept by id, so that the file still serves other campaigns.
    public void ApplyToModel(TemplateManagerCharacter model)
    {
        model.Name = Name;

        foreach (var skillPriority in SkillPriorityById)
        {
            model.SetSkillPriority(skillPriority.Key, skillPriority.Value);
        }

        foreach (string perkId in EnabledPerkIdList)
        {
            model.SetPerkValue(perkId, true);
        }

        foreach (string heroId in HeroIdList)
        {
            Hero? assignedHero = Hero.MainHero.Clan.Heroes.Find(clanHero => clanHero.StringId == heroId);
            if (assignedHero != null)
            {
                model.HeroList.Add(assignedHero);
            }
            else
            {
                model.AbsentHeroIdList.Add(heroId);
            }
        }
    }
}