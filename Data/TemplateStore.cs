using System;
using System.Collections.Generic;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Data;

public sealed class TemplateStore
{
    private static readonly Lazy<TemplateStore> _lazy = new Lazy<TemplateStore>(() =>
    {
        var s = new TemplateStore();
        s.LoadFromDisk();
        return s;
    });

    public static TemplateStore Instance => _lazy.Value;
    public List<TemplateManagerCharacter> TemplateList { get; private set; }

    private TemplateStore()
    {
        TemplateList = new List<TemplateManagerCharacter>();
    }

    public void LoadFromDisk()
    {
        TemplateList = TemplateSaveManager.LoadSavedTemplatesList() ?? new List<TemplateManagerCharacter>();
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
}