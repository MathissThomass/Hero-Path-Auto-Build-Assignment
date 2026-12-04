using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using Newtonsoft.Json;

namespace HeroPathAutoBuildAssignment.Utils;

internal static class TemplateOrderStore
{
    private const string OrderFileName = "TemplateOrder.json";

    // Stored next to the SavedTemplates folder, not inside it, so it is never listed as a template file.
    private static string GetOrderFilePath()
    {
        var savesFolder = TemplateStoragePaths.GetSavesFolder();
        var parent = Directory.GetParent(savesFolder)?.FullName ?? savesFolder;
        return Path.Combine(parent, OrderFileName);
    }

    private static List<string> Load()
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

    public static void Save(IEnumerable<string> templateNames)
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

    public static void Rename(string oldName, string newName)
    {
        var order = Load();
        var index = order.FindIndex(n => string.Equals(n, oldName, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return;
        }

        order[index] = newName;
        Save(order);
    }

    public static void Remove(string name)
    {
        var order = Load();
        if (order.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Save(order);
        }
    }

    public static List<TemplateManagerCharacter> SortBySavedOrder(List<TemplateManagerCharacter> templates)
    {
        var order = Load();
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