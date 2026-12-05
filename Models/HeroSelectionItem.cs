using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Models;

public class HeroSelectionItem
{
    public Hero Hero { get; init; }
    public bool IsEnabled { get; init; } // Enable = can be clicked, Disable = is in another template
    public bool IsSelected { get; init; } // IsSelected = In the current template
}