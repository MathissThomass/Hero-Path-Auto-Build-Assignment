using System;
using System.Collections.Generic;
using System.IO;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Data;

/// <summary>
/// Converts templates saved when a skill could only be flagged important: skills listed in ImportantSkillIdList
/// get a priority of 0.5, all others 0. Files already using SkillPriorityById are left untouched.
/// </summary>
internal static class LegacyTemplateMigration
{
    private const string SkillPriorityProperty = "SkillPriorityById";
    private const float LegacyImportantSkillPriority = 0.5f;
    private const string LegacyImportantSkillListProperty = "ImportantSkillIdList";

    public static void ConvertSkillPriorities()
    {
        if (Game.Current?.ObjectManager == null)
        {
            return;
        }

        foreach (var file in TemplateSaveManager.ListSavedTemplates())
        {
            try
            {
                ConvertSkillPriorityFile(file);
            }
            catch (Exception e)
            {
                TM_Log.Error($"Failed to convert legacy skill priorities in {file}: {e.Message}");
            }
        }
    }

    private static void ConvertSkillPriorityFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var data = JObject.Parse(json);
        if (data[SkillPriorityProperty] != null)
        {
            return;
        }

        var importantSkillIds = new HashSet<string>(StringComparer.Ordinal);
        if (data[LegacyImportantSkillListProperty] is JArray importantSkills)
        {
            foreach (var skillId in importantSkills)
            {
                var id = skillId?.ToString();
                if (!string.IsNullOrEmpty(id))
                {
                    importantSkillIds.Add(id);
                }
            }
        }

        var priorities = new JObject();
        foreach (var skill in CharacterUtils.GetSkillsInGridOrder())
        {
            if (skill == null || string.IsNullOrEmpty(skill.StringId))
            {
                continue;
            }

            var priority = importantSkillIds.Contains(skill.StringId) ? LegacyImportantSkillPriority : 0f;
            priorities[skill.StringId] = priority;
        }

        foreach (var skillId in importantSkillIds)
        {
            if (priorities[skillId] == null)
            {
                priorities[skillId] = LegacyImportantSkillPriority;
            }
        }

        data.Remove(LegacyImportantSkillListProperty);
        data[SkillPriorityProperty] = priorities;
        File.WriteAllText(filePath, data.ToString(Formatting.Indented));
    }
}