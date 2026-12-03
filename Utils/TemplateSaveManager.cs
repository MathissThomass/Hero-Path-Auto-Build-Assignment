using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using Path = System.IO.Path;

namespace HeroPathAutoBuildAssignment.Utils;

public static class TemplateSaveManager
{
    private const float LegacyImportantSkillPriority = 0.5f;
    private const string LegacyImportantSkillListProperty = "ImportantSkillIdList";
    private const string SkillPriorityProperty = "SkillPriorityById";
    private const string OrderFileName = "TemplateOrder.json";
    private const string TemplateFileExtension = ".json";


    private static string SanitizeFileName(string name)
    {
        var invalid = new string(Path.GetInvalidFileNameChars());
        var regex = new Regex($"[{Regex.Escape(invalid)}]");
        var cleaned = regex.Replace(name, "_").Trim();
        if (string.IsNullOrEmpty(cleaned)) cleaned = "template";
        return cleaned;
    }

    private static string GetTemplateFilePath(string templateName)
    {
        return Path.Combine(GetSavesFolder(), SanitizeFileName(templateName) + TemplateFileExtension);
    }

    private static string GetSavesFolder()
    {
        var savesFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Mount and Blade II Bannerlord", "Configs", "Hero's Path", "SavedTemplates");
        if (!Directory.Exists(savesFolder)) Directory.CreateDirectory(savesFolder);
        return savesFolder;
    }

    public static void SaveTemplate(TemplateCharacterDto templateDto)
    {
        try
        {
            string json = JsonConvert.SerializeObject(templateDto, Formatting.Indented);
            File.WriteAllText(GetTemplateFilePath(templateDto.Name), json);
        }
        catch (JsonException e)
        {
            TM_Log.Error(e.Message);
            throw;
        }
    }

    public static void SaveTemplate(TemplateManagerCharacter template)
    {
        var dto = TemplateCharacterDto.FromModel(template);
        SaveTemplate(dto);
    }

    public static TemplateCharacterDto LoadTemplateFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonConvert.DeserializeObject<TemplateCharacterDto>(json);
    }

    internal static string[] ListSavedTemplates()
    {
        return Directory.GetFiles(GetSavesFolder(), "*" + TemplateFileExtension);
    }

    public static void ConvertLegacySkillPriorities()
    {
        if (Game.Current?.ObjectManager == null)
        {
            return;
        }

        foreach (var file in ListSavedTemplates())
        {
            try
            {
                ConvertLegacySkillPriorityFile(file);
            }
            catch (Exception e)
            {
                TM_Log.Error($"Failed to convert legacy skill priorities in {file}: {e.Message}");
            }
        }
    }

    private static void ConvertLegacySkillPriorityFile(string filePath)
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
        foreach (var skill in CharacterUtils.GetSkillsWithWarSails())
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

    public static List<TemplateManagerCharacter> LoadSavedTemplatesList()
    {
        var templateManagerCharacterList = new List<TemplateManagerCharacter>();
        foreach (string filePath in ListSavedTemplates())
        {
            try
            {
                var templateDto = LoadTemplateFromFile(filePath);
                var template = new TemplateManagerCharacter();
                template.CreateNewTemplate();
                templateDto.ApplyToModel(template);
                template.UpdateSavedStateSnapshot();
                templateManagerCharacterList.Add(template);
            }
            catch (Exception exception)
            {
                // One faulty file must not prevent the other templates from loading.
                TM_Log.Error($"Template file skipped, it could not be read: {filePath} ({exception.Message})");
            }
        }

        return SortBySavedOrder(templateManagerCharacterList);
    }

    public static void DeleteTemplate(string templateName)
    {
        try
        {
            string filePath = GetTemplateFilePath(templateName);
            if (!File.Exists(filePath))
            {
                return;
            }

            File.Delete(filePath);
            RemoveFromOrderFile(templateName);
        }
        catch (IOException e)
        {
            TM_Log.Error($"IO error while deleting template: {e.Message}");
        }
    }

    public static Tuple<bool, string> ValidateNewTemplateName(string templateName)
    {
        if (!File.Exists(GetTemplateFilePath(templateName)))
        {
            return new Tuple<bool, string>(true, string.Empty);
        }

        return new Tuple<bool, string>(false,
            new TextObject("{=template_name_already_exists}Name already exists").ToString());
    }

    public static void RenameSaveFile(string newTemplateName, string oldTemplateName)
    {
        string oldFilePath = GetTemplateFilePath(oldTemplateName);
        string newFilePath = GetTemplateFilePath(newTemplateName);

        if (!File.Exists(oldFilePath))
        {
            TM_Log.Error($"Template file to rename does not exist: {oldFilePath}");
            return;
        }

        try
        {
            var templateDto = JsonConvert.DeserializeObject<TemplateCharacterDto>(File.ReadAllText(oldFilePath));
            templateDto?.Name = newTemplateName;
            File.WriteAllText(newFilePath, JsonConvert.SerializeObject(templateDto, Formatting.Indented));

            // Two names can map to the same file name once sanitized: never delete the file just written.
            if (!string.Equals(oldFilePath, newFilePath, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(oldFilePath);
            }

            RenameInOrderFile(oldTemplateName, newTemplateName);
        }
        catch (Exception e)
        {
            TM_Log.Error($"Failed to rename template: {e.Message}");
        }
    }

    public static void RemoveHeroFromTemplate(Hero hero)
    {
        if (string.IsNullOrEmpty(hero.StringId))
        {
            return;
        }

        var files = ListSavedTemplates();
        if (files == null)
        {
            return;
        }

        foreach (var file in files)
        {
            var dto = LoadTemplateFromFile(file);
            if (!dto.HeroIdList.Contains(hero.StringId))
            {
                continue;
            }

            dto.HeroIdList.Remove(hero.StringId);
            SaveTemplate(dto);
            RemoveHeroFromLoadedStore(hero);
            return;
        }
    }

    private static void RemoveHeroFromLoadedStore(Hero hero)
    {
        foreach (var template in TemplateStore.Instance.TemplateList)
        {
            int removed = template.HeroList.RemoveAll(assigned =>
                assigned != null && assigned.StringId == hero.StringId);
            if (removed <= 0)
            {
                continue;
            }

            template.UpdateSavedStateSnapshot();
            return;
        }
    }

    private static string GetOrderFilePath()
    {
        var savesFolder = GetSavesFolder();
        var parent = Directory.GetParent(savesFolder)?.FullName ?? savesFolder;
        return Path.Combine(parent, OrderFileName);
    }

    public static List<string> LoadTemplateOrder()
    {
        try
        {
            var path = GetOrderFilePath();
            if (!File.Exists(path))
            {
                return new List<string>();
            }

            return JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(path)) ?? new List<string>();
        }
        catch (Exception e)
        {
            TM_Log.Error($"Failed to read template order: {e.Message}");
            return new List<string>();
        }
    }

    public static void SaveTemplateOrder(IEnumerable<string> templateNames)
    {
        try
        {
            var json = JsonConvert.SerializeObject(templateNames.ToList(), Formatting.Indented);
            File.WriteAllText(GetOrderFilePath(), json);
        }
        catch (Exception e)
        {
            TM_Log.Error($"Failed to write template order: {e.Message}");
        }
    }

    private static void RenameInOrderFile(string oldName, string newName)
    {
        var order = LoadTemplateOrder();
        var index = order.FindIndex(n => string.Equals(n, oldName, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return;
        }

        order[index] = newName;
        SaveTemplateOrder(order);
    }

    private static void RemoveFromOrderFile(string name)
    {
        var order = LoadTemplateOrder();
        if (order.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            SaveTemplateOrder(order);
        }
    }

    private static List<TemplateManagerCharacter> SortBySavedOrder(List<TemplateManagerCharacter> templates)
    {
        var order = LoadTemplateOrder();
        var positions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < order.Count; i++)
        {
            if (!positions.ContainsKey(order[i]))
            {
                positions[order[i]] = i;
            }
        }

        return templates
            .OrderBy(t => positions.TryGetValue(t.Name ?? string.Empty, out var p) ? p : int.MaxValue)
            .ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}