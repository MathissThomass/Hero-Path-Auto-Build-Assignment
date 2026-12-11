using System;
using System.IO;
using System.Linq;
using HeroPathAutoBuildAssignment.Utils;
using Newtonsoft.Json.Linq;

namespace HeroPathAutoBuildAssignment.Data;

internal static class TemplateBackupManager
{
    private static readonly TimeSpan MinimumBackupAge = TimeSpan.FromHours(24);

    public static void CreateBackup()
    {
        try
        {
            var filesToBackup = TemplateSaveManager.ListSavedTemplates().ToList();
            var sharedFilePaths = new[] { TemplateOrderStore.GetOrderFilePath(), TemplateWeightStore.GetWeightFilePath() };
            foreach (var sharedFilePath in sharedFilePaths)
            {
                if (File.Exists(sharedFilePath))
                {
                    filesToBackup.Add(sharedFilePath);
                }
            }

            var backupsFolder = TemplateStoragePaths.GetBackupsFolder();
            foreach (var file in filesToBackup)
            {
                try
                {
                    BackupFile(file, backupsFolder);
                }
                catch (Exception e)
                {
                    // One locked or unreadable file must not prevent the others from being backed up.
                    TM_Log.Error($"Template backup failed for {file}: {e.Message}");
                }
                
            }
        }
        catch (Exception e)
        {
            // A failed backup must never block the game or the template save.
            TM_Log.Error($"Template backup failed: {e.Message}");
        }
    }

    private static void BackupFile(string file, string backupsFolder)
    {
        var backupFile = Path.Combine(backupsFolder, Path.GetFileName(file));
        if (IsBackupRecent(backupFile))
        {
            return;
        }

        // A damaged file must never replace the last good backup.
        if (!IsValidJson(file))
        {
            TM_Log.Error($"Template file is not valid, backup skipped: {file}");
            return;
        }

        File.Copy(file, backupFile, true);
        // File.Copy keeps the source modification date, which would make the backup look old right away.
        File.SetLastWriteTimeUtc(backupFile, DateTime.UtcNow);
    }

    // A recent backup is kept so that a bad save is not copied over the last good file before it is noticed.
    private static bool IsBackupRecent(string backupFile)
    {
        return File.Exists(backupFile) && DateTime.UtcNow - File.GetLastWriteTimeUtc(backupFile) < MinimumBackupAge;
    }

    private static bool IsValidJson(string file)
    {
        try
        {
            JToken.Parse(File.ReadAllText(file));
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}