using TaleWorlds.Core;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels;

public class HeroAttributeHeaderVM : ViewModel
{
    public HeroAttributeHeaderVM(CharacterAttribute attribute, int value)
    {
        AttributeText = $"{attribute.Abbreviation} {value}";
    }

    // Cellule vide (colonne des skills War Sails)
    public HeroAttributeHeaderVM()
    {
        AttributeText = string.Empty;
    }

    [DataSourceProperty] public string AttributeText { get; }
}