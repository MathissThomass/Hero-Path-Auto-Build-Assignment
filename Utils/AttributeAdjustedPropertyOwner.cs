using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Utils;

internal sealed class AttributeAdjustedPropertyOwner(
    IReadOnlyPropertyOwner<CharacterAttribute> source,
    CharacterAttribute adjustedAttribute)
    : IReadOnlyPropertyOwner<CharacterAttribute>
{
    public int GetPropertyValue(CharacterAttribute attribute)
    {
        var currentValue = source.GetPropertyValue(attribute);
        return attribute == adjustedAttribute ? currentValue + 1 : currentValue;
    }

    public bool HasProperty(CharacterAttribute attribute)
    {
        return source.HasProperty(attribute);
    }
}