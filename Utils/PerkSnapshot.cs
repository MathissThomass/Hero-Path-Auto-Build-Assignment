using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.ObjectSystem;

namespace HeroPathAutoBuildAssignment.Utils;

/// <summary>
/// Remembers the perks a hero had before "Apply Template" clears them (option "Reset all perks using Apply Template"),
/// so that cancelling or resetting the Character Developer screen gives them back.
/// Lifecycle: <see cref="TakeAndClear"/> on apply, then <see cref="Restore"/> on cancel or reset, or <see cref="Discard"/> once the screen is confirmed.
/// </summary>
internal static class PerkSnapshot
{
    private static Hero? _snapshotHero;
    private static List<PerkObject>? _snapshotPerks;

    // Only the first clear is recorded, so applying twice before leaving the screen still restores the original perks.
    public static void TakeAndClear(Hero hero)
    {
        if (_snapshotHero != hero)
        {
            Restore();
            _snapshotHero = hero;
            _snapshotPerks = MBObjectManager.Instance.GetObjectTypeList<PerkObject>()
                .Where(hero.GetPerkValue)
                .ToList();
        }

        hero.ClearPerks();
    }

    public static bool Restore()
    {
        if (_snapshotHero == null || _snapshotPerks == null)
            return false;

        foreach (var perk in _snapshotPerks)
        {
            if (!_snapshotHero.GetPerkValue(perk))
                _snapshotHero.HeroDeveloper.AddPerk(perk);
        }

        Discard();
        return true;
    }

    public static void Discard()
    {
        _snapshotHero = null;
        _snapshotPerks = null;
    }
}