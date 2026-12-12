using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using HeroPathAutoBuildAssignment.ViewModels.Skills;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels.HeroSelection;

public class HeroDetailsVM : ViewModel
{
    public HeroDetailsVM(Hero hero, ITeleportationCampaignBehavior teleportationBehavior,
        TemplateManagerCharacter? assignedTemplate)
    {
        Name = hero.Name.ToString();

        ActionText = hero != Hero.MainHero
            ? CampaignUIHelper.GetHeroBehaviorText(hero, teleportationBehavior)
            : string.Empty;

        InfoText = new TextObject("{=hero_info_text}Level {LEVEL} - Age {AGE}")
            .SetTextVariable("LEVEL", hero.Level)
            .SetTextVariable("AGE", (int)hero.Age)
            .ToString();

        TemplateText = assignedTemplate != null
            ? new TextObject("{=hero_template_text}Template: {TEMPLATE}")
                .SetTextVariable("TEMPLATE", assignedTemplate.Name)
                .ToString()
            : new TextObject("{=hero_template_none}No template assigned").ToString();

        UseWarSailsSkillGrid = CharacterUtils.IsWarSailsActive();
        UseVanillaSkillGrid = !UseWarSailsSkillGrid;

        var skills = CharacterUtils.GetSkillsInGridOrder();
        AttributesVm = BuildAttributeHeaders(hero, skills, UseWarSailsSkillGrid);
        SkillsVm = BuildSkillOverviews(hero, skills);
    }

    private MBBindingList<HeroAttributeHeaderVM> BuildAttributeHeaders(Hero hero, IReadOnlyList<SkillObject> skills,
        bool useWarSailsSkillGrid)
    {
        var attributeHeaders = new MBBindingList<HeroAttributeHeaderVM>();

        // One header per attribute: the first 6 skills of the grid order use 6 different attributes.
        foreach (var skill in skills.Take(6))
        {
            var attribute = CharacterUtils.GetAttributeFromSkill(skill);
            if (attribute != null)
            {
                attributeHeaders.Add(new HeroAttributeHeaderVM(attribute, hero.GetAttributeValue(attribute)));
            }
        }

        if (useWarSailsSkillGrid)
        {
            attributeHeaders.Add(new HeroAttributeHeaderVM());
        }

        return attributeHeaders;
    }

    private static MBBindingList<TemplateSkillOverviewVM> BuildSkillOverviews(Hero hero,
        IReadOnlyList<SkillObject> skills)
    {
        int maxFocus = Campaign.Current.Models.CharacterDevelopmentModel.MaxFocusPerSkill;
        var skillOverviews = new MBBindingList<TemplateSkillOverviewVM>();

        foreach (var skill in skills)
        {
            int level = hero.GetSkillValue(skill);
            int focus = hero.HeroDeveloper?.GetFocus(skill) ?? 0;

            skillOverviews.Add(new TemplateSkillOverviewVM(skill, level.ToString(), level > 0,
                () => new TextObject("{=hero_skill_level_focus}Level: {LEVEL}{newline}Focus: {FOCUS}/{MAX}")
                    .SetTextVariable("LEVEL", level)
                    .SetTextVariable("FOCUS", focus)
                    .SetTextVariable("MAX", maxFocus)
                    .ToString()));
        }

        return skillOverviews;
    }

    [DataSourceProperty] public string Name { get; }
    [DataSourceProperty] public string ActionText { get; }
    [DataSourceProperty] public string InfoText { get; }
    [DataSourceProperty] public string TemplateText { get; }
    [DataSourceProperty] public bool UseWarSailsSkillGrid { get; }
    [DataSourceProperty] public bool UseVanillaSkillGrid { get; }
    [DataSourceProperty] public MBBindingList<TemplateSkillOverviewVM> SkillsVm { get; }
    [DataSourceProperty] public MBBindingList<HeroAttributeHeaderVM> AttributesVm { get; }
}