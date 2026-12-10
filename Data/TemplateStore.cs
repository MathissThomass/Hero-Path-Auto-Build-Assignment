using System.Collections.Generic;
using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Models;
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
    /// If a file cannot be written, the failure is logged and the change only lasts until the templates are reloaded from disk.
    /// </summary>
    public void AssignHeroToTemplate(Hero hero, TemplateManagerCharacter? targetTemplate)
    {
        if (targetTemplate != null && !TemplateList.Contains(targetTemplate))
            return;

        var previousTemplate = TemplateHeroUtils.FindHeroAssignedTemplate(hero, TemplateList);

        if (previousTemplate == targetTemplate)
            return;

        if (previousTemplate != null)
        {
            previousTemplate.HeroList.RemoveAll(assignedHero => assignedHero == hero);

            TemplateSaveManager.SaveTemplate(previousTemplate);
        }

        if (targetTemplate != null)
        {
            if (!targetTemplate.HeroList.Contains(hero))
            {
                targetTemplate.HeroList.Add(hero);
            }

            TemplateSaveManager.SaveTemplate(targetTemplate);
            EducationAutoResolver.ResolvePendingNotification(hero);
        }
    }

    public void UnassignHero(Hero hero)
    {
        AssignHeroToTemplate(hero, null);
    }
}