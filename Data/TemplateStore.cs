using System.Collections.Generic;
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

    public void SaveTemplate(TemplateManagerCharacter template)
    {
        TemplateSaveManager.SaveTemplate(template);
        template.UpdateSavedStateSnapshot();
    }

    /// <summary>
    /// Moves the hero to <paramref name="targetTemplate"/> (null to unassign) and saves the templates that changed.
    /// A hero belongs to at most one template.
    /// </summary>
    public void AssignHeroToTemplate(Hero hero, TemplateManagerCharacter? targetTemplate)
    {
        if (targetTemplate != null && !TemplateList.Contains(targetTemplate))
            return;

        TemplateManagerCharacter? heroAssignedTemplate = CharacterUtils.FindHeroAssignedTemplate(hero, TemplateList);

        if (heroAssignedTemplate == targetTemplate)
            return;

        if (heroAssignedTemplate != null)
        {
            heroAssignedTemplate.HeroList.RemoveAll(assigned =>
                assigned != null && assigned.StringId == hero.StringId);

            SaveTemplate(heroAssignedTemplate);
        }

        if (targetTemplate != null)
        {
            if (!targetTemplate.HeroList.Exists(assigned =>
                    assigned != null && assigned.StringId == hero.StringId))
            {
                targetTemplate.HeroList.Add(hero);
            }

            SaveTemplate(targetTemplate);
        }
    }
    
    public void UnassignHero(Hero hero)
    {
        AssignHeroToTemplate(hero, null);
    }
}