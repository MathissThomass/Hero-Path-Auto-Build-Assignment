using System.Collections.Generic;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Data;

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

    public void AssignHeroToTemplate(Hero hero, TemplateManagerCharacter? targetTemplate)
    {
        if (targetTemplate != null && !TemplateList.Contains(targetTemplate))
            return;

        // Find the template currently assigned to this hero.
        TemplateManagerCharacter? heroAssignedTemplate = CharacterUtils.FindHeroAssignedTemplate(hero, TemplateList);

        // Nothing to change.
        if (heroAssignedTemplate == targetTemplate)
            return;

        // Remove the hero from the previous template and save it.
        if (heroAssignedTemplate != null)
        {
            heroAssignedTemplate.HeroList.RemoveAll(assigned =>
                assigned != null && assigned.StringId == hero.StringId);

            SaveTemplate(heroAssignedTemplate);
        }

        // Assign the hero to the new template, if one was selected.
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