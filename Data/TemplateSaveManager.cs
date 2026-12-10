using System;
using System.Collections.Generic;
using System.IO;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json;
using TaleWorlds.Localization;
using Path = System.IO.Path;

namespace HeroPathAutoBuildAssignment.Data;

public static class TemplateSaveManager
{
    private const string TemplateFileExtension = ".json";

    private static string SanitizeFileName(string templateName)
    {
        string sanitizedName = string.Join("_", templateName.Split(Path.GetInvalidFileNameChars())).Trim();
        return string.IsNullOrEmpty(sanitizedName) ? "template" : sanitizedName;
    }

    private static string GetTemplateFilePath(string templateName)
    {
        return Path.Combine(TemplateStoragePaths.GetSavesFolder(),
            SanitizeFileName(templateName) + TemplateFileExtension);
    }

    private static bool SaveTemplate(TemplateCharacterDto templateDto)
    {
        try
        {
            string json = JsonConvert.SerializeObject(templateDto, Formatting.Indented);
            File.WriteAllText(GetTemplateFilePath(templateDto.Name), json);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException)
        {
            TM_Log.Error($"Template not saved: {templateDto.Name} ({e.Message})", true);
            return false;
        }
    }

    // Returns false when the file could not be written: a locked or read-only file must not crash the game from an event handler.
    public static bool SaveTemplate(TemplateManagerCharacter template)
    {
        var dto = TemplateCharacterDto.FromModel(template);
        if (!SaveTemplate(dto))
        {
            return false;
        }

        // The saved file is the new reference for unsaved changes detection.
        template.UpdateSavedStateSnapshot();
        return true;
    }

    private static TemplateCharacterDto LoadTemplateFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonConvert.DeserializeObject<TemplateCharacterDto>(json);
    }

    internal static string[] ListSavedTemplates()
    {
        return Directory.GetFiles(TemplateStoragePaths.GetSavesFolder(), "*" + TemplateFileExtension);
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

        return TemplateOrderStore.SortBySavedOrder(templateManagerCharacterList);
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
            TemplateOrderStore.Remove(templateName);
        }
        catch (IOException e)
        {
            TM_Log.Error($"IO error while deleting template: {e.Message}");
        }
    }

    internal static bool SaveFileExists(string templateName)
    {
        return File.Exists(GetTemplateFilePath(templateName));
    }

    public static Tuple<bool, string> ValidateNewTemplateName(string templateName, bool isUsedByOtherTemplate)
    {
        if (!isUsedByOtherTemplate && !SaveFileExists(templateName))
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

            TemplateOrderStore.Rename(oldTemplateName, newTemplateName);
        }
        catch (Exception e)
        {
            TM_Log.Error($"Failed to rename template: {e.Message}");
        }
    }
}