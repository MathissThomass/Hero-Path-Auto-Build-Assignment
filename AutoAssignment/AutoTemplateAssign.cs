using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.AutoAssignment;

public static class AutoTemplateAssign
{
    public static void AssignTemplateBasedOnSkills(Hero hero)
    {
        var templateList = TemplateStore.Instance.TemplateList;

        if (!NeedsTemplate(hero) || templateList.Count == 0)
        {
            return;
        }

        AssignTemplate(hero, FindBestMatchTemplateBasedOnSkill(hero, templateList));
    }

    public static void AssignTemplateBasedOnClanNeeds(Hero hero)
    {
        if (!NeedsTemplate(hero))
        {
            return;
        }

        var templateList = TemplateStore.Instance.TemplateList;

        // Equal weights (all zero included) express no preference: the template is drawn at random.
        if (templateList.Select(template => TemplateWeightStore.GetWeight(template.Name)).Distinct().Count() <= 1)
        {
            AssignRandomTemplate(hero);
            return;
        }

        AssignTemplate(hero, FindMostNeededTemplate(templateList));
    }

    public static void AssignRandomTemplate(Hero hero)
    {
        var templateList = TemplateStore.Instance.TemplateList;
        if (!NeedsTemplate(hero) || templateList.Count == 0)
        {
            return;
        }

        AssignTemplate(hero, templateList[MBRandom.RandomInt(templateList.Count)]);
    }

    private static bool NeedsTemplate(Hero hero)
    {
        return hero.IsAlive && hero.Clan == Clan.PlayerClan
                            && TemplateStore.Instance.FindPlayerClanHeroTemplate(hero) == null;
    }

    private static void AssignTemplate(Hero hero, TemplateManagerCharacter template)
    {
        if (!TemplateStore.Instance.TryAssignHeroToTemplate(hero, template, out var unsavedTemplateName))
        {
            TM_Log.Error($"Template not assigned to {hero.Name}: {unsavedTemplateName}");
            return;
        }

        AutoAssign.CatchUpAssignedHero(new HeroAutoAssignTarget(hero), template);
        TM_Log.Info($"Template '{template.Name}' assigned to hero {hero.Name}");
    }

    private static TemplateManagerCharacter FindMostNeededTemplate(List<TemplateManagerCharacter> templateList)
    {
        var weightedTemplates = templateList
            .Where(template => TemplateWeightStore.GetWeight(template.Name) > 0)
            .ToList();
        var heroCountByTemplate = CountClanHeroesByTemplate(weightedTemplates);
        var totalWeight = weightedTemplates.Sum(template => TemplateWeightStore.GetWeight(template.Name));
        var heroCountAfterAssignment = heroCountByTemplate.Values.Sum() + 1;

        // The deficit is scaled by the total weight to compare integers only.
        // The list is reversed so that remaining ties follow the Template Manager display order.
        return Enumerable.Reverse(weightedTemplates)
            .OrderByDescending(template =>
                heroCountAfterAssignment * TemplateWeightStore.GetWeight(template.Name)
                - heroCountByTemplate[template] * totalWeight)
            .ThenByDescending(template => TemplateWeightStore.GetWeight(template.Name))
            .First();
    }

    private static TemplateManagerCharacter FindBestMatchTemplateBasedOnSkill(Hero hero,
        List<TemplateManagerCharacter> templates)
    {
        var skillsById = CharacterUtils.GetSkillsInGridOrder()
            .GroupBy(skill => skill.StringId)
            .ToDictionary(skillGroup => skillGroup.Key, skillGroup => skillGroup.First());

        TemplateManagerCharacter bestTemplate = null!;
        var bestScore = float.MaxValue;
        foreach (var template in templates)
        {
            var score = CalculateSkillMatchScore(hero, template, skillsById);
            if (!(score < bestScore)) continue;

            bestScore = score;
            bestTemplate = template;
        }

        return bestTemplate;
    }

    // Starts from the campaign heroes: template files are shared between save games and may list other heroes.
    private static Dictionary<TemplateManagerCharacter, int> CountClanHeroesByTemplate(
        List<TemplateManagerCharacter> templateList)
    {
        var heroCountByTemplate = templateList.ToDictionary(template => template, _ => 0);
        foreach (var clanHero in Hero.AllAliveHeroes.Where(hero => hero.Clan == Clan.PlayerClan))
        {
            var assignedTemplate = TemplateHeroUtils.FindHeroAssignedTemplate(clanHero, templateList);
            if (assignedTemplate != null)
            {
                heroCountByTemplate[assignedTemplate]++;
            }
        }

        return heroCountByTemplate;
    }

    // Compares the hero's skill profile with the template's priorities. Both are brought to [0, 1]:
    // skill level over the max level on one side, priority mapped from [-1, 1] on the other.
    // Lower score means a better match.
    private static float CalculateSkillMatchScore(Hero hero, TemplateManagerCharacter template,
        Dictionary<string, SkillObject> skillsById)
    {
        var squaredDistanceSum = 0f;

        foreach (var skillEntry in template.SkillList)
        {
            if (!skillsById.TryGetValue(skillEntry.StringId, out var skill))
            {
                continue;
            }

            var maxSkillLevel = CharacterUtils.GetMaxSkillLevel(skill);
            var heroNormalizedLevel = maxSkillLevel > 0 ? (float)hero.GetSkillValue(skill) / maxSkillLevel : 0f;
            var templateNormalizedPriority = (skillEntry.SkillPriority + 1f) / 2f;

            var distance = heroNormalizedLevel - templateNormalizedPriority;
            squaredDistanceSum += distance * distance;
        }

        return squaredDistanceSum;
    }
}