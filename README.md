# Flag Wars: Empire

**[Play it in your browser](https://flagwarsempire.pages.dev/)** (free, also on phones: turn your phone sideways)

**[Download the game for Windows](../../releases/latest)** (free)

![Fighting a war](pictures/war.jpg)

A single-player world map war game with three ways to play:

- **You Against the Bots**: go back to a historic year (1683, 1812, 1914, 1939, 1941, 1945 or 1962), lead any country, earn money, build, make allies and fight live wars.
- **World Map Editor**: change the real world, or an old one, and watch live wars between any countries.
- **Quick War Game**: lead one country of today, turn by turn, until you rule half the world.

You hear bombs, guns, cannons, rockets and ships in every war you look at, with war music while you fight and calm music in peace. Two buttons at the bottom left turn the sounds and the music off.

## Play it

1. Open the [download page](../../releases/latest) and click the `.zip` file under **Assets**.
2. Right-click the downloaded file and choose **Extract All**.
3. Open the new folder and double-click **Flag Wars Empire.exe**.

Windows may say "Windows protected your PC", because this is a new game without a paid certificate. If you downloaded it from this page and want to run it, click **More info**, then **Run anyway**.

The Windows game doesn't update by itself. When there is a newer version, its start screen shows a **New version** button that opens the website. To know that, the game reads one small file with the newest version number from the website when it starts. Your saved game stays when you use a newer version.

## For people who want to change the game

- Unity project: `My project (1)` (Unity 6000.6.12f1, Universal 2D)
- Game code: `My project (1)/Assets/Wars/`
- Map data: `My project (1)/Assets/Resources/Maps/countries.json`

## Open it

1. Open Unity Hub, go to **Projects** and open **My project (1)**. If it isn't in the list, click **Add > Add project from disk** and pick the `My project (1)` folder.
2. In Unity, open `Assets/Scenes/SampleScene`.
3. In the top menu, click **Wars > Set Up World Map Scene**. This adds a "War Game" object to the scene.
4. Press **Ctrl+S** to save the scene, then press **Play**.

To set it up by hand instead: create an empty GameObject and add the **War Game Setup** component. It adds the map, the rules, the HUD and the map camera when you press Play.

## The map file

Country borders come from Natural Earth's `ne_110m_admin_0_countries.geojson` (public domain, naturalearthdata.com), saved as `Assets/Resources/Maps/countries.json`. The game uses 175 countries: Antarctica and the French Southern and Antarctic Lands are left out. Any GeoJSON file of country polygons will work. If the file is missing, the game shows a message telling you where to put it.

Countries that touch share a land border. Countries close to each other across the water (such as the UK and France, or Spain and Morocco) can attack each other over the sea. No line is drawn for this; pick your country and the enemies you can reach turn red.

## You Against the Bots

1. Press Play, choose **You Against the Bots**, then a year, then **Easy**, **Normal** or **Hard**. Click the country you want to lead and press **Start**.
2. Time goes on by itself: one month takes 4 seconds. Pause it, or make it 2x or 4x as fast, with the bar at the bottom.
3. **Build**: banks earn money every month (each new one costs more), military bases give you a bigger and stronger army, hospitals make people happy. Click a place in your own country to put them. Whoever takes that land gets the building.
4. **Money**: choose low, normal or high taxes. Soldiers cost money, and cost more in a war. If you owe too much, you go bankrupt: your banks close and half your army goes home. Easy saves you twice, Normal once, Hard never.
5. **People**: high taxes, long wars, debt and keeping far too much money make them angry. Angry people work less. If they stay furious for months, they throw you out and the game is over.
6. Click another country to declare war, make an alliance, send a gift or ask for peace. Allies help each other in a war, but an ally who doesn't care much for you can betray you. Gifts keep allies loyal.
7. When you are losing a war badly, your enemies offer you peace: they keep the land they took, and you keep the rest. On Easy this happens often, on Normal only now and then, on Hard never.
8. You win when you hold the part of the world shown at the top right (weak countries need less new land than strong ones). Then you can play on.

Wars that really happened start on time (unless you lead the country that started them, then you decide). The game is saved when you go to the menu or close it, and the year screen lets you go on with it.

The old borders are made from today's provinces, so they are close to the real ones but not exact. People, money and army sizes are rough numbers for the game. Very small places (a few islands, or very few people) never take part in politics.

Everything about the years is written down in `Scripts/History/History.cs`: who owned which land, flags, armies, allies and wars. To add a year, copy one of them and change it.

## Map editor

When you press Play, choose **World Map Editor**. The **Year** button changes the whole map to an old year (Undo brings your map back). In the editor, click a country to:

- change its name, colour, people and economy
- give it a flag: a striped one you design, a picture of your own, or any real country flag
- take land from other countries, join another country, cut land in two, start a new country, or place the capital

Every country is filled with its flag, with a big slanted name. The white bar at the bottom has Menu, Undo, Redo, Select, Take land, Paint, Settings, Maps and Help. Click a country for its card: the pencil edits it, the flag changes its flag, the lightning starts a war. Edits you didn't save are kept as "Autosave" when you leave. The editor does not change the war game's map.

### Live wars

1. Click a country, then the lightning button. Choose **1 vs 1**, **Alliance war** (neighbours join), **Random rival** or **Grand war** (you pick every country).
2. Before or during the war, click a fighting country to change its troops, reserves, strength, strategy or team.
3. Press **Start**. The border moves by itself, with missiles and ships. The speed button goes up to 8x.
4. When it ends, keep the new borders or put the old ones back. Undo also works for a whole war.

Army sizes are worked out from each country's people and economy. They are game numbers, not real army sizes.

The editor's land is 241 countries and territories in 4,594 provinces. "Take land" moves one province at a time.

## Pictures, sounds and map data

| File in `Assets/Resources` | From | Use |
| --- | --- | --- |
| `Earth/earth.jpg` | NASA Earth Observatory, Blue Marble: Next Generation (July 2004) | Free to use. Please credit "NASA Earth Observatory" |
| `Flags/*.png` | flagcdn.com (Flagpedia) | Public domain |
| `Maps/provinces.bytes` | Natural Earth 1:10m states and provinces, converted by `Tools/make_provinces.py` | Public domain |
| `Maps/rivers.bytes` | Natural Earth 1:10m rivers and lake centerlines, converted by `Tools/make_rivers.py` | Public domain |
| `Sounds/*.ogg` | Made for this game by `Tools/make_sounds.py` (all sounds and both songs) | Part of this game |

The game also works without the photo: it paints its own Earth when it starts.

## How to play the quick war game

1. Click a country, then click **Lead ... to war**. That country is your capital.
2. On your turn, click one of your countries to select it. Its neighbours light up: enemies turn red, your own turn lighter.
3. Click a red neighbour to attack with every troop but one. **Ctrl + click** attacks with half your troops. Hover over a target to see your chance to win.
4. **Shift + click** one of your own neighbours to move troops there.
5. Each country can act once per turn. Press **End turn** (or Enter) and every computer nation takes its turn.
6. **Auto turn** lets your generals play the turn for you: they attack where the odds are good, keep your capital guarded and move spare troops to the front.

Controls: right-mouse drag or WASD moves the map, the scroll wheel zooms, Esc deselects.

### How you win or lose

- Own half the world's countries (88 of 175) to win. If a computer nation gets there first, you lose.
- Your capital has a gold troop label. If it falls, your whole nation surrenders and you lose, so don't leave it with one troop: every nation moves after you. For your first 3 turns no computer nation attacks you (**Peace Turns** in the settings).
- Capture a rival's capital (also gold, once that nation owns 2 or more countries) and all its countries surrender to you, with half their troops.

## Rules

- Each country starts with 2 troops plus 2 for every troop it raises per turn.
- Each country raises troops every turn: bigger populations raise more, and trillion-dollar economies get +1, for 1 to 6 troops a turn. Every capital raises 1 more.
- Battles: both sides roll luck between 75% and 125%. Defenders get +20%, and attacks along a sea lane get -15%. The loser is wiped out (a defender keeps at least 1), and the winner loses troops depending on how close the fight was.
- Computer nations attack when the odds beat their own caution level, keep some troops home, guard their capital once they own more than one country, go for enemy capitals, finish off weak nations and march spare troops to the front.

## Settings

Select **War Game** in the Hierarchy to change the rules in the Inspector: the share of the world needed to win, capital surrender on or off, a fixed random seed, how brave and careful the computer nations are, how long their turns take to play out, and your colour. Changes take effect when a game starts (press Play, or **Play again** after a game).

## Balance

The default settings were picked by simulating whole wars on the real map, with every nation played by the computer (30 wars per setting):

| Setting | Wars that ended | Turns to a winner (median, range) |
| --- | --- | --- |
| Defaults (half the world, capital surrender) | 30 of 30 | 36 (10 to 91) |
| Without capital surrender | 30 of 30 | 74 (38 to 146) |
| Win at 60% | 30 of 30 | 50 (15 to 126) |

Pressing Auto turn every turn usually finishes in the top ten but almost never wins (1 win in 50 test games), so you need to play better than your generals to rule the world.

## Where things are

| File | What it does |
| --- | --- |
| `Scripts/Map/WorldMapBuilder.cs` | Loads the war map and builds country shapes |
| `Scripts/Map/MapGraph.cs` | Finds land borders and sea lanes between countries |
| `Scripts/Map/CountryView.cs` | Draws one country (fill, border, click area) |
| `Scripts/Map/GeoJsonLoader.cs`, `MiniJson.cs`, `Triangulator.cs` | Read the map file and turn outlines (with holes, like Lesotho inside South Africa) into meshes |
| `Scripts/Game/WarState.cs` | The rules: turns, attacks, moves, capitals, winning and losing |
| `Scripts/Game/WarSettings.cs` | The settings shown in the Inspector |
| `Scripts/Game/WarGame.cs` | Runs the game in the scene: clicks, turn order, map colours |
| `Scripts/Game/BattleResolver.cs` | Battle maths |
| `Scripts/Game/AIController.cs` | What the computer nations (and Auto turn) do |
| `Scripts/Game/Country.cs` | Country and Nation data |
| `Scripts/Map/EarthBackdrop.cs` | The realistic sea, ground picture and space |
| `Scripts/UI/Icons.cs` | Draws the button icons |
| `Scripts/Map/FlagLibrary.cs` | Finds or draws flag pictures |
| `Scripts/Editing/EditableMap.cs` | The map editor's world and every edit, undo, saving |
| `Scripts/Editing/RegionSplitter.cs` | Cuts land in two |
| `Scripts/Editing/MapEditor.cs`, `MapEditorHud.cs` | The editor's clicks and tools, and its panels |
| `Scripts/Editing/MapEditorView.cs`, `MapLabels.cs` | Draw the editor's land, borders, globe, names and flags |
| `Scripts/Editing/LandGrid.cs` | The editor's land as 4096 x 2048 small squares |
| `Scripts/Editing/LiveWar.cs`, `WarScreen.cs` | Live wars: the fighting, and its buttons and windows |
| `Scripts/Editing/MapNames.cs` | The big country names |
| `Scripts/Editing/MapRivers.cs` | The blue rivers |
| `Scripts/Editing/WarDrawing.cs` | Draws the troops, missiles and ships of a live war |
| `Scripts/History/History.cs`, `Era.cs` | The historic years, and how their land is written down |
| `Scripts/History/Campaign.cs` | The rules of You Against the Bots: money, buildings, people, allies, wars, and what bots do |
| `Scripts/History/CampaignScreen.cs` | Its screens and buttons |
| `Scripts/History/FlagPainter.cs` | Paints old flags from a line of text |
| `Resources/Shaders/WarsMapGrid.shader` | Draws flags, borders and land |
| `Scripts/UI/MainMenu.cs`, `Ui.cs` | Start screen, and shared styles |
| `Scripts/UI/WarHud.cs` | On-screen interface |
| `Scripts/UI/WarSound.cs` | Plays the sounds and the music, and draws the two buttons for them |
| `Scripts/Core/MapCamera.cs` | Pan and zoom |
| `Scripts/Core/GameInput.cs` | Keyboard and mouse input |
| `Scripts/Core/WarGameSetup.cs` | Adds everything the game needs when you press Play |
| `Scripts/Core/NewVersion.cs` | The Windows game asks the website if there is a newer version |
| `Editor/WarsSceneMenu.cs` | The **Wars** menu in Unity |
| `Assets/Resources/Shaders/WarsMapUnlit.shader` | Draws the map's colours |

## Ideas for next steps

- Real-time battles when two armies meet
- Unit types (infantry, tanks, ships, planes)
- More years
