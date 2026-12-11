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

    private static bool IsFileAccessError(Exception exception)
    {
        return exception is IOException || exception is UnauthorizedAccessException;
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
        catch (Exception e) when (IsFileAccessError(e) || e is JsonException)
        {
            TM_Log.Error($"Template not saved: {templateDto.Name} ({e.Message})");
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

    // Opens the file for writing without changing it, so a save can be refused before any template is written.
    public static bool IsWritable(TemplateManagerCharacter template)
    {
        try
        {
            string filePath = GetTemplateFilePath(template.Name);
            if (!File.Exists(filePath))
            {
                return true;
            }

            using (new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.Read))
            {
            }

            return true;
        }
        catch (Exception e) when (IsFileAccessError(e))
        {
            TM_Log.Error($"Template file not writable: {template.Name} ({e.Message})");
            return false;
        }
    }

    private static TemplateCharacterDto LoadTemplateFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonConvert.DeserializeObject<TemplateCharacterDto>(json);
    }

    internal static string[] ListSavedTemplates()
    {
        try
        {
            return Directory.GetFiles(TemplateStoragePaths.GetSavesFolder(), "*" + TemplateFileExtension);
        }
        catch (Exception e) when (IsFileAccessError(e))
        {
            TM_Log.Error($"Template folder could not be read: {e.Message}");
            return Array.Empty<string>();
        }
    }

    // Names only, without building the models: used before any campaign exists (weights page at the main menu),
    // where hero references cannot be resolved yet.
    internal static List<string> ListSavedTemplateNames()
    {
        var templateNames = new List<string>();
        foreach (string filePath in ListSavedTemplates())
        {
            try
            {
                var templateDto = LoadTemplateFromFile(filePath);
                if (templateDto != null)
                {
                    templateNames.Add(templateDto.Name);
                }
            }
            catch (Exception exception)
            {
                // One faulty file must not prevent the other templates from loading.
                TM_Log.Error($"Template file skipped, it could not be read: {filePath} ({exception.Message})");
            }
        }

        return templateNames;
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

    // Returns false when the file could not be deleted, so the caller keeps the template instead of letting it come back on the next load.
    public static bool DeleteTemplate(string templateName)
    {
        try
        {
            string filePath = GetTemplateFilePath(templateName);
            if (!File.Exists(filePath))
            {
                return true;
            }

            File.Delete(filePath);
            TemplateOrderStore.Remove(templateName);
            TemplateWeightStore.Remove(templateName);
            return true;
        }
        catch (Exception e) when (IsFileAccessError(e))
        {
            TM_Log.Error($"Template not deleted: {templateName} ({e.Message})");
            return false;
        }
    }

    internal static bool SaveFileExists(string templateName)
    {
        try
        {
            return File.Exists(GetTemplateFilePath(templateName));
        }
        catch (Exception e) when (IsFileAccessError(e))
        {
            TM_Log.Error($"Template file existence not checked: {templateName} ({e.Message})");
            return false;
        }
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

    // Returns false when the file could not be renamed, so the caller keeps the old name instead of leaving a second file behind.
    public static bool RenameSaveFile(string newTemplateName, string oldTemplateName)
    {
        try
        {
            string oldFilePath = GetTemplateFilePath(oldTemplateName);
            string newFilePath = GetTemplateFilePath(newTemplateName);

            // A template never saved has no file yet: it is written under its new name on the next save.
            if (!File.Exists(oldFilePath))
            {
                return true;
            }

            var templateDto = JsonConvert.DeserializeObject<TemplateCharacterDto>(File.ReadAllText(oldFilePath));
            templateDto?.Name = newTemplateName;
            File.WriteAllText(newFilePath, JsonConvert.SerializeObject(templateDto, Formatting.Indented));

            // Two names can map to the same file name once sanitized: never delete the file just written.
            if (!string.Equals(oldFilePath, newFilePath, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    File.Delete(oldFilePath);
                }
                catch (Exception e) when (IsFileAccessError(e))
                {
                    // Roll back the copy, otherwise both files would be loaded as two templates.
                    File.Delete(newFilePath);
                    throw;
                }
            }

            TemplateOrderStore.Rename(oldTemplateName, newTemplateName);
            TemplateWeightStore.Rename(oldTemplateName, newTemplateName);
            return true;
        }
        catch (Exception e)
        {
            TM_Log.Error($"Template not renamed: {oldTemplateName} ({e.Message})");
            return false;
        }
    }
}