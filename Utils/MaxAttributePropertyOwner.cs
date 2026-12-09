using TaleWorlds.Core;

namespace HeroPathAutoBuildAssignment.Utils;

internal sealed class MaxAttributePropertyOwner : IReadOnlyPropertyOwner<CharacterAttribute>
{
    private readonly int _maxAttribute;

    public MaxAttributePropertyOwner(int maxAttribute)
    {
        _maxAttribute = maxAttribute;
    }

    public int GetPropertyValue(CharacterAttribute attribute) => _maxAttribute;
    public bool HasProperty(CharacterAttribute attribute) => true;
}