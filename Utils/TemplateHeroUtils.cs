using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;

namespace HeroPathAutoBuildAssignment.Utils;

public static class TemplateHeroUtils
{
    public static List<HeroSelectionItem> GetHeroSelectionEntries(IEnumerable<TemplateManagerCharacter> allTemplates,
        TemplateManagerCharacter currentTemplate)
    {
        var clan = Clan.PlayerClan;
        if (clan == null) return new List<HeroSelectionItem>();

        var heroesInOtherTemplates = allTemplates
            .Where(template => template != currentTemplate)
            .SelectMany(template => template.HeroList)
            .ToHashSet();

        return clan.Heroes
            .Where(hero => hero.IsAlive)
            .Select(hero =>
            {
                bool isSelected = currentTemplate.HeroList.Contains(hero);
                return new HeroSelectionItem
                {
                    Hero = hero,
                    // Enabled if the hero is in no other template, or is already selected in the current one.
                    IsEnabled = isSelected || !heroesInOtherTemplates.Contains(hero),
                    IsSelected = isSelected
                };
            })
            .ToList();
    }

    public static List<HeroSelectionItem> GetHeroEntriesForPerkImport()
    {
        var result = new List<HeroSelectionItem>();

        var clan = Clan.PlayerClan;
        if (clan == null)
            return result;

        var clanHeroes = clan.Heroes.Where(hero => hero.IsAlive).ToList();

        foreach (var hero in clanHeroes)
        {
            result.Add(new HeroSelectionItem
            {
                Hero = hero,
                IsEnabled = true,
                IsSelected = false
            });
        }

        return result;
    }

    public static TemplateManagerCharacter? FindHeroAssignedTemplate(Hero hero,
        List<TemplateManagerCharacter> templateList)
    {
        foreach (var template in templateList)
        {
            if (template.HeroList.Contains(hero))
            {
                return template;
            }
        }

        return null;
    }

    public static int FindTemplateIndexForHero(List<TemplateManagerCharacter> templates, Hero? hero)
    {
        if (hero == null)
        {
            return 0;
        }

        int templateIndex = templates.FindIndex(template => template.HeroList.Contains(hero));
        return templateIndex < 0 ? 0 : templateIndex;
    }

    public static void CopyPerksFromHeroToTemplate(TemplateManagerCharacter template, Hero hero)
    {
        foreach (PerkObject perk in PerkObject.All)
        {
            bool selected = hero.GetPerkValue(perk);
            template.SetPerkValue(perk, selected);
        }
    }
}