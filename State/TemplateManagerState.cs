using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.State;

public class TemplateManagerState : GameState
{
    public Hero? SelectedHero { get; set; }


    public override bool IsMenuState => true;
}