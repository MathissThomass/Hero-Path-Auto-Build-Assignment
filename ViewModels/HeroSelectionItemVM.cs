using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class HeroSelectionItemVM : ViewModel
{
    private bool _isEnabled;
    private bool _isSelected;
    private string _nameText;
    private CharacterImageIdentifierVM _visual;
    public readonly Hero Hero;
    private Action<bool, Hero> _onHeroSelected;
    private Action<Hero?> _onHeroHovered;
    private Action<Hero> _onHeroDetailsPinned;
    private bool _isHeroDetailsPinned;
    private bool _isChild;

    public HeroSelectionItemVM(Hero hero, bool isEnabled, bool isSelected, Action<bool, Hero> onHeroSelected,
        Action<Hero?> onHeroHovered, Action<Hero> onHeroDetailsPinned)
    {
        Hero = hero;
        _isEnabled = isEnabled;
        _isSelected = isSelected;
        _nameText = hero?.Name?.ToString() ?? "Unknown";
        _visual = new CharacterImageIdentifierVM(CampaignUIHelper.GetCharacterCode(Hero.CharacterObject, true));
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

    [DataSourceProperty]
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (value != _isEnabled)
            {
                _isEnabled = value;
                OnPropertyChanged("IsEnabled");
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
                OnPropertyChanged("IsSelected");
            }
        }
    }

    [DataSourceProperty]
    public string NameText
    {
        get => _nameText;
        set
        {
            if (value != _nameText)
            {
                _nameText = value;
                OnPropertyChanged("NameText");
            }
        }
    }

    [DataSourceProperty]
    public CharacterImageIdentifierVM Visual
    {
        get => _visual;
        set
        {
            if (value != _visual)
            {
                _visual = value;
                OnPropertyChanged("Visual");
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
                OnPropertyChanged("IsHeroDetailsPinned");
            }
        }
    }
    
    [DataSourceProperty]
    public bool IsChild
    {
        get
        {
            return _isChild;
        }
        set
        {
            if (value != _isChild)
            {
                _isChild = value;
                OnPropertyChangedWithValue(value, "IsChild");
            }
        }
    }
}