using TaleWorlds.CampaignSystem;

namespace HeroPathAutoBuildAssignment.Models;

public class HeroSelectionItem
{
    public Hero Hero { get; init; }

    // False when the hero is already assigned to another template, so it cannot be clicked.
    public bool IsEnabled { get; init; }
    public bool IsSelected { get; init; }
}