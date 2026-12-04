using System;
using System.IO;

namespace HeroPathAutoBuildAssignment.Utils;

internal static class TemplateStoragePaths
{
    internal static string GetSavesFolder()
    {
        var savesFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Mount and Blade II Bannerlord", "Configs", "Hero's Path", "SavedTemplates");
        Directory.CreateDirectory(savesFolder);
        return savesFolder;
    }
}