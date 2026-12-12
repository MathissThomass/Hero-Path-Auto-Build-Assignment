using Bannerlord.UIExtenderEx;
using HarmonyLib;
using HeroPathAutoBuildAssignment.Behaviors;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.ModuleManager;
using TaleWorlds.MountAndBlade;

namespace HeroPathAutoBuildAssignment
{
    public class Main : MBSubModuleBase
    {
        private const string ModuleId = "HeroPathAutoBuildAssignment";
        private Harmony? _harmony;
        private UIExtender? _uiExtender;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            _harmony = new Harmony(ModuleId);
            _harmony.PatchAll();

            _uiExtender = UIExtender.Create(ModuleId);
            _uiExtender.Register(typeof(Main).Assembly);
            _uiExtender.Enable();
        }

        protected override void OnSubModuleUnloaded()
        {
            _uiExtender?.Disable();
            _harmony?.UnpatchAll(ModuleId);

            base.OnSubModuleUnloaded();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            if (game.GameType is Campaign && gameStarterObject is CampaignGameStarter campaignGameStarter)
            {
                campaignGameStarter.AddBehavior(new AutoAssignBehavior());

                // Keep after AutoAssignBehavior: its game-load handler migrates and reloads the templates that education resolution reads.
                campaignGameStarter.AddBehavior(new HeroEducationAutoResolveBehavior());
                campaignGameStarter.AddBehavior(new AutoTemplateAssignBehavior());
            }
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();

            if (!ModuleHelper.IsModuleActive("Bannerlord.MBOptionScreen"))
            {
                return;
            }
            
            TemplateWeightSettingsPage.Rebuild(
                TemplateOrderStore.SortNamesBySavedOrder(TemplateSaveManager.ListSavedTemplateNames()));
        }
    }
}