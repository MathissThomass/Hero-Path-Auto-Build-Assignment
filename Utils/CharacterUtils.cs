using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.Utils;

public static class CharacterUtils
{
    private static readonly Dictionary<SkillObject, CharacterAttribute> SkillToAttribute =
        new Dictionary<SkillObject, CharacterAttribute>
        {
            { DefaultSkills.OneHanded, DefaultCharacterAttributes.Vigor },
            { DefaultSkills.TwoHanded, DefaultCharacterAttributes.Vigor },
            { DefaultSkills.Polearm, DefaultCharacterAttributes.Vigor },

            { DefaultSkills.Bow, DefaultCharacterAttributes.Control },
            { DefaultSkills.Crossbow, DefaultCharacterAttributes.Control },
            { DefaultSkills.Throwing, DefaultCharacterAttributes.Control },

            { DefaultSkills.Riding, DefaultCharacterAttributes.Endurance },
            { DefaultSkills.Athletics, DefaultCharacterAttributes.Endurance },
            { DefaultSkills.Crafting, DefaultCharacterAttributes.Endurance },

            { DefaultSkills.Scouting, DefaultCharacterAttributes.Cunning },
            { DefaultSkills.Tactics, DefaultCharacterAttributes.Cunning },
            { DefaultSkills.Roguery, DefaultCharacterAttributes.Cunning },

            { DefaultSkills.Charm, DefaultCharacterAttributes.Social },
            { DefaultSkills.Leadership, DefaultCharacterAttributes.Social },
            { DefaultSkills.Trade, DefaultCharacterAttributes.Social },

            { DefaultSkills.Steward, DefaultCharacterAttributes.Intelligence },
            { DefaultSkills.Medicine, DefaultCharacterAttributes.Intelligence },
            { DefaultSkills.Engineering, DefaultCharacterAttributes.Intelligence },
        };
    private static readonly string[] WarSailsSkillIds = ["Mariner", "Boatswain", "Shipmaster"];

    public static bool IsWarSailsActive()
    {
        var objectManager = Game.Current?.ObjectManager;
        if (objectManager == null)
        {
            return false;
        }

        return WarSailsSkillIds.All(id => objectManager.GetObject<SkillObject>(id) != null);
    }

    public static IReadOnlyList<SkillObject> GetSkillsInGridOrder()
    {
        var skills = new List<SkillObject>
        {
            DefaultSkills.OneHanded,
            DefaultSkills.Bow,
            DefaultSkills.Riding,
            DefaultSkills.Scouting,
            DefaultSkills.Charm,
            DefaultSkills.Steward,
            DefaultSkills.TwoHanded,
            DefaultSkills.Crossbow,
            DefaultSkills.Athletics,
            DefaultSkills.Tactics,
            DefaultSkills.Leadership,
            DefaultSkills.Medicine,
            DefaultSkills.Polearm,
            DefaultSkills.Throwing,
            DefaultSkills.Crafting,
            DefaultSkills.Roguery,
            DefaultSkills.Trade,
            DefaultSkills.Engineering,
        };

        if (!IsWarSailsActive())
        {
            return skills;
        }
        
        // The naval skills end each row of the 7-column grid (rows of 7: indices 0-6, 7-13, 14-20), so vanilla skills keep their columns.
        var objectManager = Game.Current.ObjectManager;
        skills.Insert(6, objectManager.GetObject<SkillObject>("Mariner"));
        skills.Insert(13, objectManager.GetObject<SkillObject>("Boatswain"));
        skills.Insert(20, objectManager.GetObject<SkillObject>("Shipmaster"));
        return skills;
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

    public static CharacterAttribute? GetAttributeFromSkill(SkillObject skill)
    {
        return SkillToAttribute.TryGetValue(skill, out var attribute)
            ? attribute
            : null;
    }
    
    // First level where the learning rate, at max attributes and max focus, stops decreasing: the highest level the template perk bar covers.
    public static int GetMaxSkillLevel(SkillObject skill)
    {
        var model = Campaign.Current.Models.CharacterDevelopmentModel;
        var maxAttributes = new MaxAttributePropertyOwner(model.MaxAttribute);
        var maxFocus = model.MaxFocusPerSkill;

        float RateAt(int level) =>
            model.CalculateLearningRate(maxAttributes, maxFocus, level, skill, false).ResultNumber;

        bool HasReachedMinimumRate(int level) => RateAt(level + 1) >= RateAt(level);

        var lastDecreasing = GetLearningLimit(skill);
        if (HasReachedMinimumRate(lastDecreasing))
        {
            return lastDecreasing;
        }

        var step = 1;
        var firstAtMinimum = lastDecreasing + step;
        while (!HasReachedMinimumRate(firstAtMinimum))
        {
            if (firstAtMinimum >= int.MaxValue / 2)
            {
                TM_Log.Error($"Max level not found for skill {skill.StringId}, falling back to the learning limit.");
                return GetLearningLimit(skill);
            }

            lastDecreasing = firstAtMinimum;
            step *= 2;
            firstAtMinimum += step;
        }

        while (firstAtMinimum - lastDecreasing > 1)
        {
            var middle = lastDecreasing + (firstAtMinimum - lastDecreasing) / 2;
            if (HasReachedMinimumRate(middle))
            {
                firstAtMinimum = middle;
            }
            else
            {
                lastDecreasing = middle;
            }
        }

        return firstAtMinimum;
    }

    private static int GetLearningLimit(SkillObject skill)
    {
        var model = Campaign.Current.Models.CharacterDevelopmentModel;
        var maxAttributes = new MaxAttributePropertyOwner(model.MaxAttribute);

        return MathF.Round(
            model.CalculateLearningLimit(maxAttributes, model.MaxFocusPerSkill, skill).ResultNumber);
    }
}