using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroPathAutoBuildAssignment.Models;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json;

namespace HeroPathAutoBuildAssignment.Data;

internal static class TemplateOrderStore
{
    private const string OrderFileName = "TemplateOrder.json";

    // Stored next to the SavedTemplates folder, not inside it, so it is never listed as a template file.
    internal static string GetOrderFilePath()
    {
        return Path.Combine(TemplateStoragePaths.GetConfigFolder(), OrderFileName);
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
        var index = order.FindIndex(templateName =>
            string.Equals(templateName, oldName, StringComparison.OrdinalIgnoreCase));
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
        if (order.RemoveAll(templateName => string.Equals(templateName, name, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Save(order);
        }
    }

    public static List<TemplateManagerCharacter> SortBySavedOrder(List<TemplateManagerCharacter> templates)
    {
        var positions = GetPositionBySavedOrder();
        return templates
            .OrderBy(template =>
                positions.TryGetValue(template.Name, out var savedPosition) ? savedPosition : int.MaxValue)
            .ThenBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static List<string> SortNamesBySavedOrder(List<string> templateNames)
    {
        var positions = GetPositionBySavedOrder();
        return templateNames
            .OrderBy(templateName =>
                positions.TryGetValue(templateName, out var savedPosition) ? savedPosition : int.MaxValue)
            .ThenBy(templateName => templateName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static Dictionary<string, int> GetPositionBySavedOrder()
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

        return positions;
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
}