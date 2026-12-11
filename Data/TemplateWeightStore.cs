using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.Data;

internal static class TemplateWeightStore
{
    public const int MinWeight = 0;
    public const int MaxWeight = 100;

    private const string WeightFileName = "TemplateWeights.json";

    private static Dictionary<string, int>? _loadedWeightByTemplateName;

    private static Dictionary<string, int> WeightByTemplateName => _loadedWeightByTemplateName ??= Load();

    public static int GetWeight(string templateName)
    {
        return WeightByTemplateName.TryGetValue(templateName, out var weight) ? weight : MinWeight;
    }

    public static void SetWeight(string templateName, int weight)
    {
        WeightByTemplateName[templateName] = MBMath.ClampInt(weight, MinWeight, MaxWeight);
    }

    // Only the given templates count: an entry left by a template file removed by hand must not lower the others.
    public static float GetPercentage(string templateName, IEnumerable<string> existingTemplateNames)
    {
        var totalWeight = existingTemplateNames.Sum(GetWeight);
        return totalWeight == 0 ? 0f : GetWeight(templateName) * 100f / totalWeight;
    }

    public static void Save()
    {
        try
        {
            var json = JsonConvert.SerializeObject(WeightByTemplateName, Formatting.Indented);
            File.WriteAllText(GetWeightFilePath(), json);
        }
        catch (Exception e)
        {
            TM_Log.Error($"Failed to write template weights: {e.Message}");
        }
    }

    public static void Rename(string oldName, string newName)
    {
        if (!WeightByTemplateName.TryGetValue(oldName, out var weight))
        {
            return;
        }

        WeightByTemplateName.Remove(oldName);
        WeightByTemplateName[newName] = weight;
        Save();
    }

    public static void Remove(string templateName)
    {
        if (WeightByTemplateName.Remove(templateName))
        {
            Save();
        }
    }

    internal static string GetWeightFilePath()
    {
        return Path.Combine(TemplateStoragePaths.GetConfigFolder(), WeightFileName);
    }

    private static Dictionary<string, int> Load()
    {
        var weightByTemplateName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var path = GetWeightFilePath();
            if (!File.Exists(path))
            {
                return weightByTemplateName;
            }

            var savedWeights = JsonConvert.DeserializeObject<Dictionary<string, int>>(File.ReadAllText(path));
            if (savedWeights != null)
            {
                foreach (var savedWeight in savedWeights)
                {
                    weightByTemplateName[savedWeight.Key] = MBMath.ClampInt(savedWeight.Value, MinWeight, MaxWeight);
                }
            }
        }
        catch (Exception e)
        {
            TM_Log.Error($"Failed to read template weights: {e.Message}");
        }

        return weightByTemplateName;
    }
}