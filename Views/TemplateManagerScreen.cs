using System.Collections.Generic;
using HeroPathAutoBuildAssignment.AutoAssignment;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.HarmonyPatches;
using HeroPathAutoBuildAssignment.State;
using HeroPathAutoBuildAssignment.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;
using TaleWorlds.TwoDimension;

namespace HeroPathAutoBuildAssignment.Views;

[GameStateScreen(typeof(TemplateManagerState))]
public class TemplateManagerScreen(TemplateManagerState state) : ScreenBase, IGameStateListener
{
    private static readonly string[] SpriteCategoryNames =
        ["ui_clan", "ui_town_management", "ui_partyscreen", "ui_naval_character_developer"];

    private readonly List<SpriteCategory> _spriteCategoriesLoadedByScreen = new();
    private TemplateManagerVM? _dataSource;
    private GauntletLayer? _layer;
    private GauntletMovieIdentifier? _movie;
    private bool _wasInquiryActive;

    protected override void OnFrameTick(float dt)
    {
        base.OnFrameTick(dt);

        if (_dataSource == null || _layer == null)
        {
            return;
        }

        bool isInquiryActive = InformationManager.IsAnyInquiryActive();

        // Keys are also ignored for one frame after an inquiry closes, so the key that closed it does not trigger a screen action.
        if (_layer.IsFocusedOnInput() || isInquiryActive || _wasInquiryActive)
        {
            _wasInquiryActive = isInquiryActive;
            return;
        }

        _wasInquiryActive = false;

        if (Input.IsKeyReleased(InputKey.Delete) && _dataSource.TemplateListVM.HasTemplates)
        {
            _dataSource.ExecuteDeleteSelectedTemplate();
        }

        if (Input.IsKeyReleased(InputKey.Escape))
        {
            _dataSource.ExecuteCancel();
        }

        if (Input.IsKeyReleased(InputKey.Enter) || Input.IsKeyReleased(InputKey.NumpadEnter))
        {
            _dataSource.ExecuteDone();
        }
    }

    void IGameStateListener.OnInitialize()
    {
        ShowSkillLimitCompatibilityPatch.OnTemplateManagerOpened();
    }

    void IGameStateListener.OnActivate()
    {
        foreach (string categoryName in SpriteCategoryNames)
        {
            LoadSpriteCategory(categoryName);
        }

        _layer = new GauntletLayer("TemplateManagerLayer", 11, true);
        _dataSource = new TemplateManagerVM(state);
        _movie = _layer.LoadMovie("TemplateManagerScreen", _dataSource);
        _layer.InputRestrictions.SetInputRestrictions();
        ScreenManager.TrySetFocus(_layer);
        AddLayer(_layer);
    }

    void IGameStateListener.OnDeactivate()
    {
        var heroesAssignedAtOpen = _dataSource?.HeroesAssignedAtOpen;

        if (_layer != null)
        {
            _layer.InputRestrictions.ResetInputRestrictions();
            if (_movie != null)
            {
                _layer.ReleaseMovie(_movie);
            }

            RemoveLayer(_layer);
        }

        _dataSource?.OnFinalize();
        _dataSource = null;
        _layer = null;
        _movie = null;
        UnloadSpriteCategories();

        TemplateStore.Instance.LoadFromDisk();
        if (heroesAssignedAtOpen != null)
        {
            CatchUpHeroesSavedDuringSession(heroesAssignedAtOpen);
        }
    }

    void IGameStateListener.OnFinalize()
    {
        ShowSkillLimitCompatibilityPatch.OnTemplateManagerClosed();
    }

    private void LoadSpriteCategory(string categoryName)
    {
        if (!UIResourceManager.SpriteData.SpriteCategories.TryGetValue(categoryName, out var spriteCategory)
            || spriteCategory.IsLoaded)
        {
            return;
        }

        spriteCategory.Load(UIResourceManager.ResourceContext, UIResourceManager.ResourceDepot);
        _spriteCategoriesLoadedByScreen.Add(spriteCategory);
    }

    private void UnloadSpriteCategories()
    {
        foreach (var spriteCategory in _spriteCategoriesLoadedByScreen)
        {
            spriteCategory.Unload();
        }

        _spriteCategoriesLoadedByScreen.Clear();
    }

    private static void CatchUpHeroesSavedDuringSession(HashSet<Hero> heroesAssignedAtOpen)
    {
        var processedHeroes = new HashSet<Hero>();
        foreach (var template in TemplateStore.Instance.TemplateList)
        {
            foreach (var hero in template.HeroList)
            {
                if (!processedHeroes.Add(hero) || heroesAssignedAtOpen.Contains(hero))
                {
                    continue;
                }

                AutoAssign.CatchUpAssignedHero(new HeroAutoAssignTarget(hero), template);
                EducationAutoResolver.ResolvePendingNotification(hero);
            }
        }
    }
}