using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class HeroSelectionItemVM : ViewModel
{
    public readonly Hero Hero;
    private readonly Action<bool, Hero> _onHeroSelected;
    private readonly Action<Hero?> _onHeroHovered;
    private readonly Action<Hero> _onHeroDetailsPinned;
    private bool _isEnabled;
    private bool _isSelected;
    private bool _isHeroDetailsPinned;

    public HeroSelectionItemVM(Hero hero, bool isEnabled, bool isSelected, Action<bool, Hero> onHeroSelected,
        Action<Hero?> onHeroHovered, Action<Hero> onHeroDetailsPinned)
    {
        Hero = hero;
        _isEnabled = isEnabled;
        _isSelected = isSelected;
        NameText = hero.Name.ToString();
        Visual = new CharacterImageIdentifierVM(CampaignUIHelper.GetCharacterCode(Hero.CharacterObject, true));
        _onHeroSelected = onHeroSelected;
        _onHeroHovered = onHeroHovered;
        _onHeroDetailsPinned = onHeroDetailsPinned;
        IsChild = (FaceGen.GetMaturityTypeWithAge(Hero.Age) <= BodyMeshMaturityType.Child);
        
    }

    private void ExecuteToggleHero()
    {
        if (!IsEnabled)
        {
            return;
        }

        IsSelected = !IsSelected;
        _onHeroSelected(IsSelected, Hero);
    }

    private void ExecuteHover() => _onHeroHovered(Hero);

    private void ExecuteEndHover() => _onHeroHovered(null);
    
    private void ExecutePinHeroDetails() => _onHeroDetailsPinned(Hero);

    [DataSourceProperty] public string NameText { get; }

    [DataSourceProperty] public CharacterImageIdentifierVM Visual { get; }

    [DataSourceProperty] public bool IsChild { get; }
    
    [DataSourceProperty]
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (value != _isEnabled)
            {
                _isEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    [DataSourceProperty]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (value != _isSelected)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }
    
    [DataSourceProperty]
    public bool IsHeroDetailsPinned
    {
        get => _isHeroDetailsPinned;
        set
        {
            if (value != _isHeroDetailsPinned)
            {
                _isHeroDetailsPinned = value;
                OnPropertyChanged();
            }
        }
    }
}