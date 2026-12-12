# Hero's Path - Auto Build Assignment

A Mount & Blade II: Bannerlord mod that assigns attribute points, focus points and perks to clan heroes according to reusable character templates.

This README is for developers. For the player-facing description, see the [Nexus Mods page](https://www.nexusmods.com/mountandblade2bannerlord/mods/14696).

## Requirements

| Component | Version |
|---|---|
| Bannerlord | 1.4.8 or higher |
| Target frameworks | `net472` (Steam, GOG, Epic) and `net6` (Xbox Game Pass PC), x64 |
| Build SDK | .NET SDK 10 or higher (`LangVersion` is `latest`, the code uses C# 14) |
| Mod dependencies | Harmony, UIExtenderEx, Mod Configuration Menu (MCM) |
| Optional | War Sails DLC (NavalDLC) |

## Building

The project uses [`Bannerlord.BUTRModule.Sdk`](https://github.com/BUTR/Bannerlord.BUTRModule.Sdk).

1. Set the `BANNERLORD_GAME_DIR` environment variable to your game folder.
2. Build the project:

```
dotnet build -c Release
```

To build for a single platform, add `-f net472` or `-f net6`.

The mod version is set in `HeroPathAutoBuildAssignment.csproj`, along with the Harmony, UIExtenderEx and MCM versions.

## Project layout

| Namespace | Content |
|---|---|
| root (`Main`) | Module entry point: Harmony, UIExtenderEx and campaign behavior registration |
| `Behaviors` | Campaign event listeners |
| `AutoAssignment` | Point, perk, template and child education assignment logic |
| `Data` | Template persistence, order, weights, backups, legacy migration |
| `Models` | Template model and its JSON DTO |
| `Settings` | MCM settings and the template weights page |
| `State`, `Views` | Template Manager game state and screen |
| `ViewModels` | Gauntlet view models and the Character Developer mixin |
| `PrefabExtensions` | UIExtenderEx insertion into the Character Developer |
| `HarmonyPatches` | Harmony patches |
| `Commands` | Console commands for testing |
| `Utils` | Helpers and logging |

## Architecture

### Assignment flow

- `AutoAssign` contains the weighting algorithm. It works against `IAutoAssignTarget`, with two implementations:
  - `HeroAutoAssignTarget` writes directly to the `Hero`.
  - `CharacterDeveloperAutoAssignTarget` goes through the Character Developer view models, so changes stay pending until the player confirms.
- `PerkCapRules` keeps room for perk bonuses and avoids wasting them.
- `AutoAssignBehavior` reacts to level ups, skill gains, hero deaths and game loading.
- `AutoTemplateAssignBehavior` gives templates to newborns and heroes joining the clan.
- `EducationAutoResolver` answers child education stages from the template priorities.

### Templates

Nothing is stored in the save game. Templates live in `Documents\Mount and Blade II Bannerlord\Configs\Hero's Path\`:

| Path | Content |
|---|---|
| `SavedTemplates\*.json` | One file per template |
| `TemplateOrder.json` | Display order |
| `TemplateWeights.json` | Clan needs weights |
| `Backups\` | Copies of the above, refreshed at most once every 24 hours |

Hero assignments are stored as hero ids inside each template. Ids missing from the loaded campaign are preserved.

The property names of `TemplateCharacterDto` (`Name`, `SkillPriorityById`, `EnabledPerkIdList`, `HeroIdList`) are the JSON keys: renaming one breaks existing templates.

`TemplateStore` holds the in-memory copy used by automatic assignment. The Template Manager edits its own instances, and the store is reloaded when the screen closes.

### Harmony patches

| Patch | Reason |
|---|---|
| `CharacterDeveloperPatches` | Restores cleared perks on Reset/Cancel and suppresses the costly selector refresh |
| `EducationCampaignBehaviorPatches` | No campaign event allows replacing the education notification |
| `ShowSkillLimitCompatibilityPatch` | Temporarily removes the ShowSkillLimit postfix while the Template Manager is open |

## Testing

With cheat mode enabled, the in-game console provides:

| Command | Effect |
|---|---|
| `heropath.join_clan` | Adds a wanderer to the player clan |
| `heropath.give_birth` | Delivers a child to a married woman of the clan |
| `heropath.create_clan_hero` | Creates a new hero in the clan |

Some errors are also written to `TemplateManagerLog.txt` on the desktop when `TM_Log` is called with `writeLogInFile = true`.

## Contributing

- Comments, logs and error messages are written in English.
- Use `TM_Log` instead of `InformationManager` for logs.
- Every user-facing text goes through the translation files: EN, BR, CNs, CNt, DE, FR, IT, JP, KO, PL, RU, SP, TR.
- Use Harmony only when campaign events or game models are not enough.

Bug reports and suggestions are welcome.

## License

This project is released under the [MIT License](LICENSE).
