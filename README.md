# Flag Wars: Empire

**[Play it in your browser](https://flagwarsempire.pages.dev/)** (free, also on phones: turn your phone sideways)

**[Download the game for Windows](../../releases/latest)** (free)

![Fighting a war](pictures/war.jpg)

A single-player world map war game with four ways to play:

- **You Against the Bots**: go back to a historic year (1683, 1812, 1914, 1939, 1941, 1945 or 1962) or stay in the world of today, lead any country, earn money, build, make allies and fight live wars.
- **Face the Legends**: lead the biggest rival of Khalid ibn al-Walid, Genghis Khan, Alexander the Great or Napoleon, and try to survive. This is very hard!
- **From Zero**: find a real land that nobody wants, start with ten people and almost nothing, and build a country. Can it become an empire?
- **World Map Editor**: change the real world, or an old one, and watch live wars between any countries.

The map has real mountains, lakes, sea floor, snow in winter and city lights at night. Mountains, winter and big cities slow armies down, and each way of fighting is strong on some land and weak on other land: guerrilla in mountains and forests, fast attack on flat land and in deserts (but not in Face the Legends). The game speaks English and Arabic: press the language button on the start screen.

You hear bombs, guns, cannons, rockets and ships in every war you look at (swords, arrows and catapults in the years before guns), with war music while you fight and calm music in peace. Two buttons at the bottom left turn the sounds and the music off.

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

To set it up by hand instead: create an empty GameObject and add the **War Game Setup** component. It adds the map, the start screen, the sounds and the map camera when you press Play.

## The map file

Country borders come from Natural Earth's `ne_110m_admin_0_countries.geojson` (public domain, naturalearthdata.com), saved as `Assets/Resources/Maps/countries.json`. The map behind the start screen uses 175 countries: Antarctica and the French Southern and Antarctic Lands are left out. Any GeoJSON file of country polygons will work. If the file is missing, the game shows a message telling you where to put it.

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

## The movie of your war

Press **Movie** in the bar at the bottom (or **Watch the movie of your war** when a game is over) to see how the map changed, month by month. **Wide** or **Tall** chooses the shape, for YouTube or for TikTok. You can drag and zoom the map. **Save video** makes a video with music: on Windows you find it in **Videos > Flag Wars**, and on the website a button saves or shares it.

## Face the Legends

| Legend | Year | You lead |
| --- | --- | --- |
| Khalid ibn al-Walid | 633 | Byzantine Rome or Sasanian Persia |
| Genghis Khan | 1219 | The Khwarazmian Empire or the Jin Dynasty |
| Alexander the Great | 334 BC | Achaemenid Persia or the Nanda Empire |
| Napoleon | 1812 | Russia or Britain |

1. Choose a legend, then one of the two rivals.
2. The legend never stops and never makes peace. With the legend in command, the army fights as if it were much bigger, and friends of the legend march along.
3. You win when you survive until the date at the top right, or when you take the place with the star on the map (Paris, for example) and hold it for 3 months. You lose when only a fifth of your land is left. For Russia only the land west of the Volga counts, and for Britain only the home islands.
4. Time goes slowly, and there is no 2x or 4x. On the way, short messages tell what really happened. This mode has its own saved game, next to the one of You Against the Bots.

The four worlds are in `Scripts/History/LegendWorlds.cs`, and the legends with their story and their strength are in `Scripts/History/Legend.cs`. To add a legend, copy one of them and change it.

## From Zero

| Empty land | Good | Bad |
| --- | --- | --- |
| Bir Tawil (between Egypt and Sudan) | Sand, stone and oil | Little water, hard to farm |
| Gornja Siga (on the Danube) | Good farms, clean water, wood | Very little room, neighbours on every side |
| Marie Byrd Land (Antarctica) | Much land and riches under the ice | Almost nothing grows |

1. Pick a land, then give your country a name and a flag. It is the world of 2026, and there is no 2x or 4x.
2. Give your ten people jobs, build houses, a farm and wells, and dig for iron, coal, oil and gold. Make the land green, or build a wonder.
3. Mix two things to invent something new, from glass to tanks and spaceships. A wrong mix can explode. You can design your own tank.
4. Every 3 to 7 months you must choose something. Your people and the world remember it.
5. On the map you can ask a country to recognise you, trade, make an alliance, send a spy or declare war. The real allies of a country defend it.
6. When you rule other people, respect them and their faith. Otherwise somebody starts a fitnah, a rebellion that spreads from city to city. Stop it by talking, by being fair, by finding who started it or by fighting. If you lose it, your empire is gone. Nobody can break Makkah or Madinah, and who rules that land must care for the pilgrims.
7. You win when 100 countries recognise you and the United Nations say yes, when your people are the richest, or when you hold 5% of the world's land. Then you can play on.

The lands are in `Scripts/Homeland/FreeLand.cs`, the inventions in `Inventions.cs` and the choices in `HomelandChoices.cs`. To add one, copy one of them and change it.

## Map editor

When you press Play, choose **World Map Editor**. The **Year** button changes the whole map to an old year (Undo brings your map back). In the editor, click a country to:

- change its name, colour, people and economy
- give it a flag: a striped one you design, a picture of your own, or any real country flag
- take land from other countries, join another country, cut land in two, start a new country, or place the capital

Every country is filled with its flag, with a big slanted name. The white bar at the bottom has Menu, Undo, Redo, Select, Take land, Paint, Settings, Maps and Help. Click a country for its card: the pencil edits it, the flag changes its flag, the lightning starts a war. Edits you didn't save are kept as "Autosave" when you leave.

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
| `Earth/earth.jpg`, `Earth/sharp.jpg` | NASA Earth Observatory, Blue Marble: Next Generation with topography and bathymetry (July 2004) | Free to use. Please credit "NASA Earth Observatory" |
| `Earth/info.jpg`, `Earth/infosharp.jpg` | Mountain shadows and heights made from NASA Earth Observatory / GEBCO maps, city lights from NASA Earth Observatory's Black Marble 2016, all put together by `Tools/make_earth.py` | Free to use. Please credit "NASA Earth Observatory" and "GEBCO" |
| `Earth/lakes.png` | Natural Earth 1:10m lakes, converted by `Tools/make_earth.py` | Public domain |
| `Flags/*.png` | flagcdn.com (Flagpedia) | Public domain |
| `Maps/provinces.bytes` | Natural Earth 1:10m states and provinces, converted by `Tools/make_provinces.py` | Public domain |
| `Maps/rivers.bytes` | Natural Earth 1:10m rivers and lake centerlines, converted by `Tools/make_rivers.py` | Public domain |
| `Fonts/Cairo-*.ttf` | Cairo, the Arabic letters | SIL Open Font License, see `Fonts/Cairo-LICENSE.txt` |
| `Sounds/*.ogg` | Made for this game by `Tools/make_sounds.py` (all sounds and both songs) | Part of this game |

The game also works without the photo: it paints its own Earth when it starts.

## Where things are

| File | What it does |
| --- | --- |
| `Scripts/Map/WorldMapBuilder.cs` | Builds the world behind the start screen |
| `Scripts/Map/CountryView.cs` | Draws one country of it (fill, border) |
| `Scripts/Map/GeoJsonLoader.cs`, `MiniJson.cs`, `Triangulator.cs` | Read the map file and turn outlines (with holes, like Lesotho inside South Africa) into meshes |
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
| `Scripts/History/Legend.cs`, `LegendWorlds.cs` | The conquerors of Face the Legends, and their old worlds |
| `Scripts/History/Campaign.cs` | The rules of You Against the Bots and Face the Legends: money, buildings, people, allies, wars, and what bots and legends do |
| `Scripts/History/CampaignScreen.cs` | Its screens and buttons |
| `Scripts/Homeland/Homeland.cs`, `HomelandWorld.cs`, `HomelandChoices.cs` | The rules of From Zero: people, jobs, buildings, digging, inventing, the world, the fitnah and the choices |
| `Scripts/Homeland/HomelandScreen.cs`, `VillageView.cs`, `VillageArt.cs` | Its screens, and the village with its painted pictures |
| `Scripts/History/Chronicle.cs` | Remembers how the map looked in every month |
| `Scripts/History/MovieScreen.cs` | The movie of your war |
| `Scripts/History/MovieSaver.cs`, `Plugins/WebGL/MovieSaver.jslib` | Save the movie as a video on Windows and in a browser |
| `Scripts/History/FlagPainter.cs` | Paints old flags from a line of text |
| `Resources/Shaders/WarsMapGrid.shader` | Draws flags, borders and land |
| `Scripts/UI/MainMenu.cs`, `Ui.cs` | Start screen, and shared styles |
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
- More legends (Cyrus, Hannibal, Caesar, Saladin, Timur ...) and more years
