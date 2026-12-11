using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace HeroPathAutoBuildAssignment.Commands;

public static class HeroPathTestCommands
{
    private const string CommandGroup = "heropath";

    [CommandLineFunctionality.CommandLineArgumentFunction("join_clan", CommandGroup)]
    public static string JoinClan(List<string> arguments)
    {
        var errorMessage = string.Empty;
        if (!CampaignCheats.CheckCheatUsage(ref errorMessage))
        {
            return errorMessage;
        }

        var wanderer = Hero.AllAliveHeroes.FirstOrDefault(hero => hero.IsWanderer && hero.Clan == null);
        if (wanderer == null)
        {
            return "No wanderer without a clan was found";
        }

        AddCompanionAction.Apply(Clan.PlayerClan, wanderer);
        return $"{wanderer.Name} joined the player clan";
    }

    [CommandLineFunctionality.CommandLineArgumentFunction("give_birth", CommandGroup)]
    public static string GiveBirth(List<string> arguments)
    {
        var errorMessage = string.Empty;
        if (!CampaignCheats.CheckCheatUsage(ref errorMessage))
        {
            return errorMessage;
        }

        var mother = Hero.AllAliveHeroes.FirstOrDefault(hero =>
            hero.Clan == Clan.PlayerClan && hero.IsFemale && !hero.IsChild && hero.Spouse != null);
        if (mother == null)
        {
            return "No married woman was found in the player clan";
        }

        var child = HeroCreator.DeliverOffSpring(mother, mother.Spouse, MBRandom.RandomFloat < 0.5f);

        // DeliverOffSpring only creates the child: the birth event is raised by the vanilla pregnancy behavior.
        CampaignEventDispatcher.Instance.OnGivenBirth(mother, new List<Hero> { child }, 0);
        return $"{mother.Name} gave birth to {child.Name}";
    }

    [CommandLineFunctionality.CommandLineArgumentFunction("create_clan_hero", CommandGroup)]
    public static string CreateClanHero(List<string> arguments)
    {
        var errorMessage = string.Empty;
        if (!CampaignCheats.CheckCheatUsage(ref errorMessage))
        {
            return errorMessage;
        }

        var wandererTemplate = CharacterObject.All.FirstOrDefault(character =>
            character.IsTemplate && character.Occupation == Occupation.Wanderer
                                 && character.Culture == Hero.MainHero.Culture);
        if (wandererTemplate == null)
        {
            return "No wanderer template was found for the player culture";
        }

        var createdHero = HeroCreator.CreateSpecialHero(wandererTemplate, null, Clan.PlayerClan, null, 25);
        return $"{createdHero.Name} was created in the player clan";
    }
}