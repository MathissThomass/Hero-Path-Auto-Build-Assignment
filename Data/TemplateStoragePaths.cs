using System;
using System.IO;

namespace HeroPathAutoBuildAssignment.Data;

internal static class TemplateStoragePaths
{
    internal static string GetConfigFolder()
    {
        var configFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Mount and Blade II Bannerlord", "Configs", "Hero's Path");
        Directory.CreateDirectory(configFolder);
        return configFolder;
    }

    internal static string GetSavesFolder()
    {
        var savesFolder = Path.Combine(GetConfigFolder(), "SavedTemplates");
        Directory.CreateDirectory(savesFolder);
        return savesFolder;
    }

    internal static string GetBackupsFolder()
    {
        var backupsFolder = Path.Combine(GetConfigFolder(), "Backups");
        Directory.CreateDirectory(backupsFolder);
        return backupsFolder;
    }
}