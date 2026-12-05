using System;
using System.IO;
using TaleWorlds.Library;
using Debug = System.Diagnostics.Debug;

namespace HeroPathAutoBuildAssignment.Utils;

public static class TM_Log
{
    public static void Info(string msg, bool writeLogInFile = false)
    {
        InformationManager.DisplayMessage(new InformationMessage($"[TemplateManager] {msg}"));
        Debug.Print($"[TemplateManager] {msg}");
        if (writeLogInFile)
            File.AppendAllText(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "TemplateManagerLog.txt"),
                msg + Environment.NewLine);
    }

    public static void Error(string msg, bool writeLogInFile = false)
    {
        InformationManager.DisplayMessage(new InformationMessage($"[TemplateManager] {msg}", Colors.Red));
        Debug.Print($"[TemplateManager][ERROR] {msg}");
        if (writeLogInFile)
            File.AppendAllText(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "TemplateManagerLog.txt"),
                msg + Environment.NewLine);
    }
}