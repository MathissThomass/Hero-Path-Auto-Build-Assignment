using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.ObjectSystem;

namespace HeroPathAutoBuildAssignment.Utils;

internal static class PerkSnapshot
{
    private static Hero? _snapshotHero;
    private static List<PerkObject>? _snapshotPerks;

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