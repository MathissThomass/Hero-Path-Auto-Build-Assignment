using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.ObjectSystem;

namespace HeroPathAutoBuildAssignment.Utils;

internal static class PerkSnapshot
{
    private static Hero? _hero;
    private static List<PerkObject>? _perks;

    public static void TakeAndClear(Hero hero)
    {
        if (_hero != hero)
        {
            Restore();
        }
        
        if (_hero != hero || _perks == null)
        {
            _hero = hero;
            _perks = MBObjectManager.Instance.GetObjectTypeList<PerkObject>()
                .Where(p => hero.GetPerkValue(p))
                .ToList();
        }

        hero.ClearPerks();
    }

    public static void Restore()
    {
        if (_hero == null || _perks == null)
            return;

        foreach (var perk in _perks)
        {
            if (!_hero.GetPerkValue(perk))
                _hero.HeroDeveloper.AddPerk(perk);
        }

        Discard();
    }

    public static void Discard()
    {
        _hero = null;
        _perks = null;
    }
}