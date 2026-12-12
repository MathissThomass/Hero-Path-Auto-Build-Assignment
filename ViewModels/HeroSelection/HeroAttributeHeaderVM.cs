using TaleWorlds.Core;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.ViewModels.HeroSelection;

public class HeroAttributeHeaderVM : ViewModel
{
    public HeroAttributeHeaderVM(CharacterAttribute attribute, int value)
    {
        AttributeText = $"{attribute.Abbreviation} {value}";
    }

    // Empty cell: fills the extra War Sails column so vanilla skills keep their grid columns.
    public HeroAttributeHeaderVM()
    {
        AttributeText = string.Empty;
    }

    [DataSourceProperty] public string AttributeText { get; }
}