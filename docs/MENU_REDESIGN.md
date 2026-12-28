# Menu redesign

## What was wrong with the old menus
- **All screens:** one large gold-framed box in the middle over a dimmed world, everything centred, several gold buttons at once, no visible keyboard focus, no key hints.
- **Main menu:** two slogan paragraphs beside a list of equal buttons; the camp behind it was hidden.
- **Stage select:** four small cards with an empty lower half; no biome picture, difficulty or reward.
- **Shop:** mixed icon styles, a lot of empty space, no merchant.
- **Settings:** text buttons that cycle through values, without groups.
- **Pause:** the battle was hidden and the build was not shown.
- **Results:** a small table where every number had the same weight; the build was missing.
- **Guide:** three pages of dense text.

## Rules
- The world is the picture. Text sits on dithered dark shades at the edge; frames are only for things you pick, buy or confirm.
- Cyan is focus (lance cursor or cyan frame). Gold is a reward or the one main action of a screen.
- Type: title 40, heading 32, body 24, caption 16 on a 1280x720 canvas. Left aligned, 64 units margin.
- Mouse and keyboard share one focus. Esc always goes one step back. Key hints are at the bottom left.

## Code (`Assets/_Game/Scripts/UI/Menus`)
| Part | Job |
| --- | --- |
| `MenuHost` | Canvas, screen stack with Back, shades, key hints, wallet, messages, keeps the focus |
| `MenuScreen` | Base of a screen: build once, refresh on open, first focus, fade |
| `MenuUi`, `MenuFocus`, `KeyHints`, `MenuSound`, `MenuArt` | Styles and builders, focus look, key caps, sounds, sprite list |
| `MainMenuScreen`, `StageSelectScreen`, `ShopScreen`, `SettingsScreen`, `CreditsScreen`, `ConfirmScreen`, `GuideScreen`, `PauseScreen`, `ResultsScreen` | One screen each, without game rules |
| `UpgradeShop`, `SettingsDraft`, `RunSummary` | Data for the screens, without UI |
| `CampHubUI`, `FrontEndUI`, `HowToPlayGuideUI` | Connect the screens to the camp, a stage and the H key |

A new screen: subclass `MenuScreen`, write `Build()` and `FirstFocus`, open it with `menus.Open(menus.Get<MyScreen>())`.

## Art
`python Tools/PixelFX/make_menu_art.py --sheet preview.png`, then **Erevale > Art > Import Pixel Art** (last of the importers).

## Captures
`WhisperOfErevale.exe -autoshot <folder> -automenu -autostage Stage_MireFen -autolang vi` captures every menu screen and quits. The save file is not touched.
