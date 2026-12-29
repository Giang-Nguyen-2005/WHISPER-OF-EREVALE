# Whisper of Erevale

A 2D top-down survival game for Windows, made with **Unity 6 (6000.3.10f1) and C#**. Survive three minutes of growing waves, build a set of skills from level-up cards, then beat the stage's boss. Four stages, English and Vietnamese.

![Flame orbs circle the player, lightning strikes and a group of enemies explodes in Frozen Bastion](docs/media/fight.gif)

| | |
| --- | --- |
| ![Main menu over the camp](docs/screenshots/menu.jpg) | ![Choosing a stage](docs/screenshots/stages.jpg) |
| ![Picking a legendary card that evolves Flame Orbit, then the new orbs in action](docs/media/cards.gif) | ![An evolved skill explodes](docs/screenshots/orbit.jpg) |

**The core choice:** bullets put a mark on enemies that survive them. Dashing through a marked enemy sets off a blast and can give a guard that blocks one hit. The dash is also the only dodge, so attacking with it means waiting before the next escape.

![The player dashes through a line of enemies with the lance while bullets close in](docs/media/dash.gif)

## Tóm tắt

Game sinh tồn 2D nhìn từ trên xuống, làm bằng Unity 6 và C#. Người chơi sống sót ba phút, chọn thẻ kỹ năng khi lên cấp, rồi hạ boss để qua màn. Có bốn màn, giao diện tiếng Việt và tiếng Anh. Phần [How this was made](#how-this-was-made) ghi rõ chỗ nào có AI hỗ trợ và chỗ nào dùng tài nguyên có sẵn.

## Controls

| Key | Action |
| --- | --- |
| WASD / arrows | Move |
| Space | Dash with the lance |
| R | Awakening, when the mana bar is full |
| E | Talk to the merchant or use the gate in the camp |
| H / Esc | Guide / pause or back |

The gun aims and fires by itself. Mouse aim can be switched on in Settings: hold the left button to fire, F reloads early.

## Open and run

1. Open the folder in Unity Hub with **6000.3.10f1**.
2. Open [CampHub](Assets/_Game/Scenes/CampHub.unity) and press Play.
3. For a Windows build, choose **Tools > Erevale > Build Windows (Portfolio)**. The result is in `Builds/WhisperOfErevale`.
4. For a web build, choose **Tools > Erevale > Build Web (Portfolio)**. It needs the Web module of Unity and a web server to open.

Tests are in **Window > General > Test Runner > PlayMode**.

## Main systems

| System | Start reading at |
| --- | --- |
| Run states, from start to results | [GameManager](Assets/_Game/Scripts/Manager/GameManager.cs) |
| Waves, enemy limits and the boss timer | [EnemySpawner](Assets/_Game/Scripts/Enemy/EnemySpawner.cs) |
| Bosses and their attack patterns | [BossEnemy](Assets/_Game/Scripts/Enemy/BossEnemy.cs), [CampaignBoss](Assets/_Game/Scripts/Enemy/CampaignBoss.cs) |
| Mark, blast and guard | [VongAmCombat](Assets/_Game/Scripts/Combat/VongAmCombat.cs) |
| Cards and skills | [UpgradeOffer](Assets/_Game/Scripts/Upgrade/UpgradeOffer.cs), [ElementalSkills](Assets/_Game/Scripts/Combat/ElementalSkills.cs) |
| Menus with mouse and keyboard focus | [MenuHost](Assets/_Game/Scripts/UI/Menus/MenuHost.cs) |
| Sound and music | [AudioManager](Assets/_Game/Scripts/Manager/AudioManager.cs) |
| Save file and shop | [PlayerProfile](Assets/_Game/Scripts/Core/PlayerProfile.cs) |

Stages, enemies, cards and sounds are data in ScriptableObjects, for example [Campaign](Assets/_Game/Data/Encounter/Campaign.asset). More detail in Vietnamese: [architecture](docs/ARCHITECTURE.md) and [balance](docs/BALANCE.md).

## Worth reading in the code

- **Warnings match the damage.** [CombatTelegraph](Assets/_Game/Scripts/Combat/CombatTelegraph.cs) describes an attack area once, and [GroundWarning](Assets/_Game/Resources/Shaders/GroundWarning.shader) draws that same shape per world pixel, so a warning of any size keeps the pixel size of the ground.
- **Object pooling without repeated searches.** [ObjectPooler](Assets/_Game/Scripts/Utils/ObjectPooler.cs) keeps a moving cursor per pool, so it usually finds a free object at once. When a pool reaches its limit, the caller gets nothing back, and the blast in VongAmCombat still deals its damage without the visual effect.
- **A save that survives a crash.** [PlayerProfile](Assets/_Game/Scripts/Core/PlayerProfile.cs) writes a temporary file, swaps it in and keeps a backup. A broken main file never replaces the last good backup, and each run has an id so its gold is paid once.

## How this was made

This is a learning and portfolio project. Its git history starts in December 2025.

- **AI assistance:** Claude (Anthropic) helped with code, UI, tests, documentation and part of the art. This covers much of the latest work: controls, menus, HUD, cards, audio code and attack warnings. Those commits carry a `Co-Authored-By` line. Earlier commits have no such line, so the history alone does not show where AI was used in them.
- **Sound and music:** shots, reloads, hits, boss sounds and all music were generated with ElevenLabs. The other sounds are edited from CC0 packs. Lists: [ElevenLabs](Assets/_Game/Audio/Eleven/CREDITS.md), [CC0](Assets/_Game/Audio/Game/CREDITS.md).
- **Camp art:** AI-generated images processed into pixel art, as recorded in [provenance.json](Assets/_Game/Art/Camp/ArtistV2/source/provenance.json).
- **Drawn by script:** the pixel font, card icons, damage digits, sparks and HUD frames come from Python scripts in [Tools/PixelFX](Tools/PixelFX).
- **Asset packs:** the player character, slimes, vampires and many tiles and UI pieces were made by other artists. See the credits below.

## Known limits

- The PlayMode tests were not run again after the latest changes.
- Balance is still rough. The early bot measurements in the balance notes describe older versions.

## Credits

- The Female Adventurer (player character)
- Free Slime Mobs and Vampire sprite packs
- Top-Down-Forest and Single Dungeon Crawler by Luis Zuno (@ansimuz)
- Pixel Winter Tileset Lite by Willosuna
- Free Desert Top-Down Tileset by Franco Giachetti, [LudicArts.com](http://ludicarts.com), under [CC BY 3.0](http://creativecommons.org/licenses/by/3.0/) (in the project folder, not used in the game)
- Tiny RPG Dragon Regalia GUI by Gabriel "tiopalada" Lima
- Sprout Lands UI by Cup Nooble
- Lightning effects by Frostwindz and TotallyNotPixels
- Sci-Fi Weapons: Bullet Hell Sound Effects Pack
- Thaleah Pixel Font, Liberation Sans, TextMesh Pro

These packs keep their own licences. Several do not allow the files to be shared on their own, and Sprout Lands is for non-commercial projects only. Sources known so far are in [ASSET_CREDITS](docs/ASSET_CREDITS.md).

For that reason the recoloured character, slime, vampire and biome sprites are not in this repository. A fresh clone uses the older colours, so it looks different from the pictures above.
