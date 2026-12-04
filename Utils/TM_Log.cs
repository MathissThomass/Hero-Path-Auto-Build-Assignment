using TaleWorlds.Library;
using Debug = System.Diagnostics.Debug;

namespace HeroPathAutoBuildAssignment.Utils;

public static class TM_Log
{
    public static void Info(string msg)
    {
        InformationManager.DisplayMessage(new InformationMessage($"[TemplateManager] {msg}"));
        Debug.Print($"[TemplateManager] {msg}");
    }

    public static void Error(string msg)
    {
        InformationManager.DisplayMessage(new InformationMessage($"[TemplateManager] {msg}", Colors.Red));
        Debug.Print($"[TemplateManager][ERROR] {msg}");
    }
}