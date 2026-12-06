using System;
using System.IO;

namespace HeroPathAutoBuildAssignment.Utils;

internal static class TemplateStoragePaths
{
    internal static string GetConfigFolder()
    {
        var savesFolder = GetSavesFolder();
        return Directory.GetParent(savesFolder)?.FullName ?? savesFolder;
    }
    
    internal static string GetSavesFolder()
    {
        var savesFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Mount and Blade II Bannerlord", "Configs", "Hero's Path", "SavedTemplates");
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