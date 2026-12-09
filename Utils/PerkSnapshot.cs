using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.ObjectSystem;

namespace HeroPathAutoBuildAssignment.Utils;

/// <summary>
/// Remembers the perks each hero had before "Apply Template" clears them (option "Reset all perks using Apply Template"),
/// so that cancelling or resetting the Character Developer screen gives them back.
/// Lifecycle: <see cref="TakeAndClear"/> on apply, then <see cref="Restore"/> on cancel or reset, or <see cref="Discard"/> once the screen is confirmed.
/// </summary>
internal static class PerkSnapshot
{
    private static readonly Dictionary<Hero, List<PerkObject>> PerksByHero = new();

    // Only the first clear of each hero is recorded, so applying twice before leaving the screen still restores the original perks.
    public static void TakeAndClear(Hero hero)
    {
        if (!PerksByHero.ContainsKey(hero))
        {
            PerksByHero[hero] = PerkObject.All
                .Where(hero.GetPerkValue)
                .ToList();
        }

        hero.ClearPerks();
    }

    public static bool Restore()
    {
        if (PerksByHero.Count == 0)
            return false;

        foreach (var heroPerks in PerksByHero)
        {
            foreach (var perk in heroPerks.Value)
            {
                if (!heroPerks.Key.GetPerkValue(perk))
                    heroPerks.Key.HeroDeveloper.AddPerk(perk);
            }
        }

        Discard();
        return true;
    }

    public static void Discard()
    {
        PerksByHero.Clear();
    }
}