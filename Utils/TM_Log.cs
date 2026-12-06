using System;
using System.IO;
using TaleWorlds.Library;
using Debug = System.Diagnostics.Debug;

namespace HeroPathAutoBuildAssignment.Utils;

public static class TM_Log
{
    private const string LogFileName = "TemplateManagerLog.txt";

    public static void Info(string msg, bool writeLogInFile = false)
    {
        InformationManager.DisplayMessage(new InformationMessage($"[TemplateManager] {msg}"));
        Debug.Print($"[TemplateManager] {msg}");
        if (writeLogInFile)
        {
            AppendToLogFile(msg);
        }
    }

    public static void Error(string msg, bool writeLogInFile = false)
    {
        InformationManager.DisplayMessage(new InformationMessage($"[TemplateManager] {msg}", Colors.Red));
        Debug.Print($"[TemplateManager][ERROR] {msg}");
        if (writeLogInFile)
        {
            AppendToLogFile(msg);
        }

    }
    
    // Logging is called from catch blocks: a failed file write must not raise a new exception there.
    private static void AppendToLogFile(string msg)
    {
        try
        {
            string logFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), LogFileName);
            File.AppendAllText(logFilePath, msg + Environment.NewLine);
        }
        catch (Exception exception)
        {
            Debug.Print($"[TemplateManager][ERROR] Log file not written: {exception.Message}");
        }
    }
}