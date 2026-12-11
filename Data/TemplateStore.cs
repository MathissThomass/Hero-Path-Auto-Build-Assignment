using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Settings;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Data;

/// <summary>
/// In-memory copy of the saved templates used by automatic assignment. It is separate from the instances
/// edited in the Template Manager screen: call <see cref="LoadFromDisk"/> after a save game is loaded
/// or the screen is closed so that hero references stay valid.
/// </summary>
public sealed class TemplateStore
{
    private List<TemplateManagerCharacter>? _loadedTemplateList;

    public static TemplateStore Instance { get; } = new TemplateStore();

    public List<TemplateManagerCharacter> TemplateList =>
        _loadedTemplateList ??= TemplateSaveManager.LoadSavedTemplatesList();

    private TemplateStore()
    {
    }

    public void LoadFromDisk()
    {
        _loadedTemplateList = TemplateSaveManager.LoadSavedTemplatesList();
        TemplateWeightSettingsPage.Rebuild(_loadedTemplateList.Select(template => template.Name).ToList());
    }

    public TemplateManagerCharacter? FindPlayerClanHeroTemplate(Hero hero)
    {
        // The clan is checked first because the events using this lookup are raised for any hero of the game.
        return hero.Clan == Clan.PlayerClan
            ? TemplateHeroUtils.FindHeroAssignedTemplate(hero, TemplateList)
            : null;
    }

    /// <summary>
    /// Assigns pending perks, attribute points and focus points to the heroes assigned to a template since the
    /// Template Manager opened. Heroes already assigned when it opened were caught up earlier.
    /// </summary>
    public void CatchUpNewlyAssignedHeroes(HashSet<Hero> heroesAssignedBefore)
    {
        var processedHeroes = new HashSet<Hero>();
        foreach (var template in TemplateList)
        {
            foreach (var hero in template.HeroList)
            {
                if (!processedHeroes.Add(hero) || heroesAssignedBefore.Contains(hero))
                {
                    continue;
                }

                AutoAssign.CatchUpAssignedHero(new HeroAutoAssignTarget(hero), template);
                EducationAutoResolver.ResolvePendingNotification(hero);
            }
        }
    }

    /// <summary>
    /// Moves the hero to <paramref name="targetTemplate"/> (null to unassign) and saves the templates that changed.
    /// A hero belongs to at most one template.
    /// Returns false and leaves the assignment unchanged when a template file cannot be written:
    /// <paramref name="unsavedTemplateName"/> is then the name of that template (null if no file was involved).
    /// </summary>
    public bool TryAssignHeroToTemplate(Hero hero, TemplateManagerCharacter? targetTemplate,
        out string? unsavedTemplateName)
    {
        unsavedTemplateName = null;

        if (targetTemplate != null && !TemplateList.Contains(targetTemplate))
            return false;

        var previousTemplate = TemplateHeroUtils.FindHeroAssignedTemplate(hero, TemplateList);

        if (previousTemplate == targetTemplate)
            return true;

        if (previousTemplate != null)
        {
            previousTemplate.HeroList.RemoveAll(assignedHero => assignedHero == hero);

            if (!TemplateSaveManager.SaveTemplate(previousTemplate))
            {
                previousTemplate.HeroList.Add(hero);
                unsavedTemplateName = previousTemplate.Name;
                return false;
            }
        }

        if (targetTemplate != null)
        {
            if (!targetTemplate.HeroList.Contains(hero))
            {
                targetTemplate.HeroList.Add(hero);
            }

            if (!TemplateSaveManager.SaveTemplate(targetTemplate))
            {
                targetTemplate.HeroList.Remove(hero);

                // The file of the previous template was already written without the hero: it gets the hero back.
                if (previousTemplate != null)
                {
                    previousTemplate.HeroList.Add(hero);
                    TemplateSaveManager.SaveTemplate(previousTemplate);
                }

                unsavedTemplateName = targetTemplate.Name;
                return false;
            }

            EducationAutoResolver.ResolvePendingNotification(hero);
        }

        return true;
    }

    public void UnassignHero(Hero hero)
    {
        TryAssignHeroToTemplate(hero, null, out _);
    }
}