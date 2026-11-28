# Project tour: how Eryville works, from the scenes down to each script

Written to get you back in control. Read it top to bottom once; after that use the tables as a map. Everything here was checked against the project files on 2026-11-24 (the code is about 20,000 lines in `Assets/_Project/Scripts`, 160 scripts). For the rules of one system there is also its own page in `docs/` (listed at the end).

**How the parts relate, in one sentence:** *data* lives in assets (ScriptableObjects) that you edit in the Inspector; *managers* (singleton MonoBehaviours) hold the live state and apply rules to it; *views* (MonoBehaviours on things in the world, and the UI) show that state and send the player's clicks back to the managers; a few *pure-logic* classes (no Unity objects) hold the rules so they can be tested without Unity.

---

## 1. The two scenes

Only two scenes exist (`Assets/_Project/Scenes`).

### MainMenuScene
A single **Main Camera**. Nothing else is in the scene on purpose: `TitleBootstrap` (in `Menu/TitleScreen.cs`) makes the **TitleScreen** object by code every time this scene loads. Click anywhere → `SceneTransition.Go("GameScene")` (a fade) loads the game.

### GameScene: the objects and what is on them

| Object | Components (scripts you wrote in **bold**) | What it is |
|---|---|---|
| **GameManager** | **GameManager**, **BuildingPlacer**, **BuildingManager**, **ResourceManager**, **CharacterManager**, **GameClock**, **MapGrid**, **PathService**, **RoadManager**, **RoadPlacer**, **MoodSystem**, **WageSystem**, **GachaSystem** | The brain: one object that holds all the managers. They find each other through static `Instance` properties. |
| (added to the same object **at runtime** by the managers) | **CityView** (by BuildingManager), **HungerSystem** (by CharacterManager), **DayNightCycle** (by GameClock), **MapRegions** (by MapGrid), **ClearingManager** (by MapRegions) | Nothing to set up in the scene: the owner adds them in `Awake`. |
| **InputManager** | **InputManager** | Turns pointer clicks into "something was clicked" or "the ground was clicked". |
| **UIManager** | **UIManager** | Builds and runs all the menus. It is the biggest script (1,340 lines). |
| **Main Camera** | Camera, **CameraController** (+ **TouchCameraControls** added at runtime), AudioListener, URP camera data | Pan, zoom, `FocusOn`. |
| **Global Light 2D** | Light2D | The one world light; **DayNightCycle** colours it through the day. |
| **Grid** | Grid + three tilemaps: **BackgroundTileMap** (the grass, also defines the playable size), **GridlinesTilemap** (the grid shown while a menu is open), **PlacementTilemap** (assigned to `BuildingPlacer`, which uses it to turn the pointer position into a cell) | The ground. One cell = one world unit. |
| **EventSystem** | EventSystem, InputSystemUIInputModule | Lets the UI receive clicks. |
| **UICanvas** | Canvas, CanvasScaler, GraphicRaycaster | Everything on screen. Its authored children: `ResourceText` (old, hidden now), the old bottom buttons `OpenBuildButton`, `OpenHireButton`, `OpenMenuButton` (all hidden now), `MenuPanel` (Save / Load / Quit, now the **Settings** menu), `BuildingMenuPanel` (the Build cards), `HireMenuPanel`, `CharacterPanel` (+ `CharacterInfo`, `AssignButton`, `AssignPanel` list), `DialoguePanel`, `TestButtonforFunctions` (hidden). |

What the game **adds to the canvas by code** (so you will not find these in the Hierarchy until you press Play): the **Book** and its tabs, the **ResourceBar** (Gold / Food / All), the **TopRightButtons** (Settings, Book), the **ResourceDropdown**, the **ToastArea**, the panels `TownPanel`, `RecruitPanel`, `StoryPanel`, `QuestPanel`, `NotificationPanel`, `ConnectionPanel`, `RegionPanel`, `SummaryPanel`, `CheatPanel`, the dialogue box, the reveal pop-up, the Place/Cancel strip, and the character's portrait image.

### How every manager comes to exist: one rule, one file (`Core/GameBootstrap.cs`)

There are exactly three ways, each with a reason. `GameBootstrap.cs` lists them all and is the place to look.

| Way | For what | Why | List / how to find them |
|---|---|---|---|
| **1. In the scene** (GameScene) | Managers that need Inspector data or references to scene objects (the building list, the grid, the camera, the character list) | You can see and edit them | `GameBootstrap.SceneManagers` (16 of them). **Eryville > Check Scene** reports one that is missing or doubled; a test reads `GameScene.unity` itself and checks the same. |
| **2. Started in code, once, kept across scenes** | Services that need nothing from a scene and must outlive scene changes: **StoryManager**, **QuestManager**, **GameSession**, **PerfOverlay** | They work whichever scene you press Play in and cannot be forgotten in a scene | `GameBootstrap.StartServices` (the only `RuntimeInitializeOnLoadMethod` for them). They must **not** also be in the scene (a test checks). |
| **3. Added next to their owner** with `GameBootstrap.Ensure<T>(gameObject)` | Small helpers that only make sense beside one manager: CityView, HungerSystem, DayNightCycle, MapRegions, ClearingManager, ConnectionWatcher, TouchCameraControls, StressTest | They need their owner to exist first | Search the code for `Ensure<`; **Cheats > Tools** shows what was added (`GameBootstrap.Describe`). |

**Rule of thumb for something new:** needs Inspector data or scene references → scene (and add it to `SceneManagers`). A global service with no scene needs → add it to `StartServices`. A helper for one manager → `Ensure<T>` in that manager's `Awake`.

### The objects that exist without being in any scene (way 2, plus two special ones)

| Object | Script | When |
|---|---|---|
| (not an object) | `BackendSelector.Choose` (its own `BeforeSceneLoad` hook, it must run before everything else) | Before the first scene: picks the **local** backend, or **Firebase** if `Resources/FirebaseConfig.json` exists. |
| **StoryManager** (+ **ConnectionWatcher**) | `StoryManager.EnsureExists`, called by `GameBootstrap.StartServices` | After the first scene loads. Survives scenes. |
| **QuestManager** | `QuestManager.EnsureExists` | Same. |
| **GameSession** | `GameSession.EnsureExists` | Same. Loads the save when GameScene starts, autosaves, catches up on time away. |
| **PerfOverlay** (+ **StressTest**) | `PerfOverlay.EnsureExists` | Same, but editor and Development builds only. The frame-time counter and F3 panel. |
| **SceneTransition** | `SceneTransition` | The first time a fade is needed. |
| **TitleScreen** | `TitleBootstrap` | Whenever MainMenuScene loads. |

### Prefabs (`Assets/_Project/Prefabs`)
| Prefab | Scripts on it | Used for |
|---|---|---|
| **Resource Generator Building** | Building, **ResourceProducer**, SpriteRenderer, BoxCollider2D | Gold Mine, Lumberyard, Farm, Granary (and the other buildings that are not homes, the Tavern or the Town Hall) |
| **Home Building** | Building, **Housing** | Homes |
| **City Hall** | Building, **CityHall** | The Town Hall (clicking it runs `CityHall.OnBuildingClicked`) |
| **Tavern** | Building, **Tavern** | Where recruitment happens; pulled characters appear in front of it |
| **Road** | Building | A leftover; roads are tiles now |
| **RandomVillager** | **Character**, **CharacterMovement**, Rigidbody2D, SpriteRenderer | The **one shared body** for every character (each character's size comes from `CharacterType.bodyScale`) |
| **ButtonPrefab** | Image, Button, TextMeshProUGUI | The look every runtime-built menu copies for its buttons and text |
| **PlacementIndicator** | SpriteRenderer | The green/red ghost shown while placing |

---

## 2. Data vs live objects (the idea that explains almost everything)

For each kind of thing there is a **template** (a ScriptableObject asset you edit in the Inspector, shared by every copy) and a **live instance** (made while playing, holds the changing state).

| Template (asset, never changes while playing) | Live instance (runtime) | Made by |
|---|---|---|
| **BuildingType** (`ScriptableObjects/Buildings/*.asset`) | **Building** (a GameObject from the type's **prefab**) | `BuildingManager.Build` |
| **CharacterType** (`ScriptableObjects/Characters/...`) | **OwnedCharacter** (a plain C# record: the player owns this one) → optionally **Character** (the body in the world) | `CharacterManager.Hire` / the gacha |
| **Recipe** + **ItemType** (`Recipes/`, `Resources/Items/`) | The numbers in **ResourceManager** (the stock) and the building's chosen recipe | `ResourceManager`, `ProductionNetwork` |
| **RoadType** | A cell entry on the **MapGrid** | `RoadManager.Build` |
| **Region** + the region PNG (`Resources/Regions`) | **RegionMap** state (which are cleared), **ClearingJob** while being cleared | `MapRegions`, `ClearingManager` |
| **StoryChapter** / **Quest** (`Resources/Story`, `Resources/Quests`) | **StoryState** (finished chapters, values) / **QuestLog** (status per quest) | `StoryManager`, `QuestManager` |
| **GachaPool**, **FoodSettings**, **LoyaltySettings**, **LightingProfile** | Read-only settings the systems look at | |

**Why it is built this way:** to add a building you copy an asset and change numbers, not code. Edits to an asset change every building of that type at once. Saves never contain templates: they store *the type's id number* (`typeId`) plus the live state (cell, workers, stock, progress). That is why `typeId` must be unique and never change.

**Where the lists are wired** (assets must be on these lists or the game does not know them):
- `BuildingPlacer.AllBuildings` (scene, GameManager object): every building type that can be built, shown as Build cards, and looked up when loading a save.
- `CharacterManager.AllCharacters` (scene): every character type (Hire cards, loading saves).
- `GachaSystem.pool` → the `TavernPool` asset: who can be pulled (and `firebase/functions/src/config.ts` must match when using Firebase).
- `RoadManager.roadTypes` (scene), the `Resources/...` folders (found automatically: Items, Story, Quests, Regions, FoodSettings, LoyaltySettings).

Both Eryville wizards (section 5) put new assets on these lists for you.

### How a template drives the scripts: a Gold Mine, end to end
1. `GoldMine.asset` (BuildingType): name, `typeId`, sprite, costs, size 3x3, `workerSlots 3`, `recipes` (or `goldGenerationPerSec`), and the **prefab** *Resource Generator Building*.
2. Player picks the card → `BuildingPlacer.SelectBuildingToPlace(type)` shows the ghost; a click → `ConfirmPlacement` → checks `type.CanAfford`, `BuildingManager.CanPlace` → `BuildingManager.Build(type, cell, position)`.
3. `Build` instantiates the **prefab**, calls `Building.Initialize(type, cell)` (sets the picture and size from the type, starts the animator if the type has an animation set, tells the prefab's other components via `IBuildingComponent`), registers the cells on the **MapGrid**, and fires `BuildingAdded`.
4. The prefab's **ResourceProducer** reads `type.Recipes` and each second `ResourceManager.ProduceFor` asks every producer for a `ProductionLine`; `ProductionNetwork.Step` works out what is really made from what is in stock; workers on site speed it up (their `Productivity`, specialty and hunger).
5. Saving writes `{typeId, cell, id, recipeIndex}`; loading finds the type by `typeId` on `AllBuildings` and rebuilds through the same `Build`.

### How a CharacterType becomes a person
1. `01.asset` (CharacterType *Firsy*): pictures (`sprite`, `portrait`, `face`), `animations` (a CharacterAnimationSet), speed, productivity, wage, `rarity`, `defaultSchedule`, mood profile, specialties, awareness levels, favourite food, `bodyScale`, and the shared **prefab** (RandomVillager).
2. Hiring or pulling makes an **OwnedCharacter** (`new OwnedCharacter(type)`): id, name, level, loyalty, mood, satiety, awareness, wage state, `WorkBuilding`, `HomeBuilding`. This exists with or without a body.
3. `CharacterManager.SpawnAvatar` instantiates the prefab, scales it by `bodyScale`, and `Character.Bind(owned)` ties the body to the record. `Character` then follows the **schedule**: each time of day it decides Home / Work / Rest, asks **PathService** for a route to the building, **CharacterMovement** walks it, and on arrival the character goes "inside" (hidden) and the building's counters (`WorkersOnSite`, `RestingInside`) change.

---

## 3. What runs when (a play session)

1. **Before the first scene:** `BackendSelector.Choose` sets `Backend.Current`.
2. **MainMenuScene** → `TitleBootstrap` makes the title → click → `SceneTransition` fades and loads GameScene.
3. **GameScene Awake**: managers set their `Instance`s and add their helper components (way 3: `GameBootstrap.Ensure`). `MapGrid` works out the playable size from the background tilemap. `MapRegions` loads `Resources/Regions` (the PNG and Region assets).
4. **GameScene Start**: `UIManager.Start` builds everything on the canvas, creates `BookUi`; `UILayout` lays out for landscape or portrait.
5. **After the first scene loads**: `GameBootstrap.StartServices` starts `StoryManager`, `QuestManager`, `GameSession`, `PerfOverlay` (they are created once and kept). `GameSession` loads the save (`SaveSystem.Load`), which rebuilds buildings, roads, characters, regions, story and quests, then runs **OfflineProgress** (what happened while closed).
6. **Every frame**: `InputManager.Update` (clicks), `UIManager.Update` (panel refreshes, book animation), `Character.Update`/`CharacterMovement`, `ClearingManager.Update` (clearing progress), `StoryManager.Update`/`QuestManager.Update` (checks), `GameClock` (time of day), `DayNightCycle` (light).
7. **Every second**: `ResourceManager`'s loop calls `ProduceFor(1)`; `MoodSystem` and `HungerSystem` tick. `ConnectionWatcher` checks twice a second.
8. **Every new time of day** (`GameClock` raises its `TimeOfDayChanged` event): `CharacterManager` hears it and tells every character to re-apply its schedule; `WageSystem` hears it too and, on Morning, runs `RunPayroll` (pay wages, then the daily loyalty rules).
9. **Autosave** by `GameSession` (real-time clock only), on pause and quit.

---

## 4. How each system works

### Characters (`Gameplay/Characters`)
- **CharacterType** = template. **OwnedCharacter** = record (loyalty, mood, hunger, job, home). **Character** = body.
- **Schedule:** `CharacterType.defaultSchedule` maps each time of day to a slot: Home, Work, Rest1, Rest2. `Character.ApplySchedule(time)` picks the building (`ResolvePlace`) and `GoTo`s it. No wage paid → they stay home instead of working.
- **Moving:** `PathService.Request` finds a route from where they are (or from inside their current building) to the destination's *entrance* (a free cell touching its walls). `CharacterMovement.FollowPath` walks it. Roads make cells faster (`MapGrid.SpeedMultiplierAt`); the pathfinder weighs routes by time, so people prefer roads.
- **Inside a building:** on arrival the body is hidden; the building counts them (`Building.WorkerArrived`, `RestingArrived`). Only workers *on site* make production run.
- **Speed/productivity:** `OwnedCharacter.MoveSpeed` = base × loyalty effect × mood effect × buffs × named modifiers. `Productivity` = base × buffs × hunger factor. `SpecialtyMultiplier(recipe or tag)` = multiplier if the type is good at that recipe tag (or "Clearing").
- **Mood** (`MoodSystem`): rules (interfaces `IMoodRule`) add up per second from the type's `MoodProfile`. **Loyalty** (`LoyaltyRules`): once a day at payday (rules for being paid, mood, having a home), numbers in `Resources/LoyaltySettings`.
- **Awareness:** duplicates from the gacha raise `AwarenessLevel`, each level adds buffs defined on the type.
- **Dining:** `HungerSystem` (below) sends hungry characters to a dining place (`Character.StartDining` → `Activity.Eating` → `HungerSystem.CompleteMeal`).

### Buildings (`Gameplay/City`)
- **BuildingType** template → **Building** live. `BuildingManager` is the single owner of "which buildings exist" (`Build`, `Move`, `Remove`, `FindNearest`, `CanPlace`). The cells they occupy live on **MapGrid**.
- **Art:** `BuildingArtStyle.FitFootprint` (picture stretched over the cells, top-down) or `ThreeQuarter` (keeps its shape and rises above the cells; `BuildingLayout` does the maths). **CityView** switches 3/4 ↔ flat (`Building.ApplyView`). `BuildingAnimator` plays the closed/open animations from a `BuildingAnimationSet`.
- **Components on the prefab** react to the building: `ResourceProducer` (production), `Housing`, `Tavern`, `CityHall`.
- **Placing:** `BuildingPlacer` (IPlacementMode) draws the ghost, validates, confirms (`RequireConfirm` on phones: finger aims, Place button builds), charges, and supports moving (`StartMoving`).
- **Workers/residents:** `Building.TryAssignWorker/RemoveWorker`, `TryAssignResident/RemoveResident` keep the building's lists and the character's `WorkBuilding`/`HomeBuilding` in sync (only these methods change them).

### The Map, roads and walking (`MapGrid`, `Roads`, `Navigation`)
- **MapGrid** is the single truth about every cell: playable bounds, building cells, road cells, and "usable" (cleared). `IsUsable(cell)` (cleared land) and `IsBlocked(cell)` (a building or not usable) are asked by placing, roads and walking so they cannot disagree.
- **RoadManager/RoadPlacer/RoadType:** paint or erase road cells (press and drag, or touch strokes); roads are drawn on a tilemap made at runtime.
- **GridPathfinder** is plain A* (4 directions) that only asks "blocked?" and "how fast?". **PathService** wraps it: queues requests (a few per frame), caches routes until the map changes, and knows about entrances.

### Production and items (`Gameplay/Production`, `ResourceManager`)
- **ItemType** (Gold, Wood, Letters are always there; the rest are assets in `Resources/Items`). **Recipe** = inputs → outputs per cycle with tags. **ProductionNetwork.Step** is a pure function: given every producing building's line and the stock it decides what actually gets made and used in a slice of time (shortages and full storage included). It runs one second at a time while playing and one minute at a time for **OfflineProgress**, so both agree.
- **ResourceManager** holds the stock, capacity (`ItemType.capacity` + `storageBonus` of buildings) and `Add/Get/changeResourceAmount`.

### Food and hunger (`Gameplay/Food`)
- **HungerRules** (pure): satiety drains over time, meal windows, favourites, variety, productivity factor. **HungerSystem** runs it each second for everyone; **FoodSettings** (asset) holds all the numbers. **OfflineProgress** runs the same rules for time away.

### Time, wages, light (`Core`)
- **GameClock** has two modes: *InGame* (30 s per phase, pauses with menus) or *RealTime* (follows the backend clock; Morning 06–12, Afternoon 12–18, Evening 18–24, Night 00–06). **WageSystem** pays at Morning. **DayNightCycle** + **LightingProfile** colour the world (dawn 6–8, day, dusk 18–20, night).
- `GameManager.SimulationPaused` is true while a menu is open (in the in-game clock): production, hunger, clearing, mood all check it.

### Recruitment / gacha (`Gameplay/Gacha`)
- **GachaSystem.Pull** asks the **backend** (`Backend.Current.Pull`): the local backend rolls here with **GachaRoller** (odds and pity from the **GachaPool** asset); the Firebase backend rolls on the server. The result either hires the character (appears at the Tavern) or, if `maxOwned` is reached or it is a duplicate, raises awareness. Letters (the currency) are owned by the server when online.

### Backend, saving and time away (`Backend`, `Core/SaveSystem`)
- **IGameBackend** is "the server": saves, time, pulls, quests' letters. **LocalBackend** = files on the device and rolls in-game; **FirebaseBackend** = HTTP calls to the Cloud Functions in `firebase/functions`. The game only talks to the interface, so both work the same.
- **SaveSystem** turns the managers' state into `GameData` (JSON) and back. It checks the file first and only then clears the world. `CurrentVersion` is the save format number; older saves still load with defaults.
- **GameSession** drives saving/loading around the app lifecycle. **OfflineProgress.Apply(seconds)** walks the time away in slices: production, hunger, and (via `ClearingManager.AdvanceAway`) land clearing, using each character's schedule.

### Story, quests and Connection (`Story`, `Quests`, `Connection`)
- **StoryChapter** assets contain a **script** (plain text: lines, choices, `@commands`, `[if]` conditions) and "Requires". **StoryManager** finds due chapters and hands them to **DialogueBox** via **StoryPlayer** (works on a copy, commits at the end). **StoryState** = finished chapters + values.
- **StoryCondition / StoryEffect** are shared by chapters and quests ("has a building", "loyalty ≥ 10", "region cleared"; "give item", "start quest", "clear region"). **IStoryWorld** is how they ask about the town (**UnityStoryWorld** answers from the real managers).
- **Quest** assets: objectives (conditions), rewards (effects). **QuestManager** starts, tracks, readies and pays them; letters are paid by the server (`claimQuest`) when online.
- **Connection** is not a system of its own: for a story character it is the list of Talk chapters and quests that belong to them, shown on the character's Connection page, plus the buffs they earn.

### Notifications (`Notifications`)
- Anything calls `Notify.Show(text, kind, icon, onTap, key, cooldown)`. **NotificationCenter** (pure rules) stacks, merges repeats and keeps history; **ToastView** shows banners; **NotificationMenu** shows history; **NotifyActions** make "tap to look at it".

### Map regions and clearing (`Gameplay/Map`)
- The layout is one small PNG (one pixel = one cell, one colour per region) plus a **Region** asset per colour. **RegionMap** (pure) holds the rules; **MapRegions** loads it, draws fog and tint, and answers `IsUsable`. Tap a region → **RegionMenu** → Clear → **ClearingManager** starts a **ClearingJob** whose invisible "site" building is a workplace characters can be assigned to. Progress comes from their productivity; `Complete` clears the region and pays yields. Decorations: **RegionDecor/RegionDecorSet**.

### Input and camera (`Input`)
- **InputManager** reads click/position from the generated input actions and decides: UI hit → ignore; something with `IClickable` hit → `OnClicked`; else it is a ground click (`OnPointerClick`, used by placement, UIManager). **CameraController** handles drag/WASD/zoom (and ignores the wheel over UI). **TouchGestures** + **TouchCameraControls** do the same for fingers.

### The UI (`UI`)
- **UIManager** owns the menus and decides what is open (`TogglePanel`, `openPanel`), character/building details, the assign list, placing collapse, world taps (regions). **MenuPanels** builds all runtime menu pieces so they match. **UILayout** adapts the scene's layout for portrait. **BookUi** is the main chrome (resources, Settings, Book, tabs, slide animation) and **places** the existing panels as pages. Each menu class (`TownMenu`, `RecruitMenu`, `QuestMenu`, `StoryMenu`, `NotificationMenu`, `ConnectionMenu`, `RegionMenu`, `SummaryMenu`, `CheatMenu`) builds one panel and refreshes it only when its text changes.

---

## 5. The Unity editor additions (the **Eryville** menu)

All in `Scripts/Editor`; they only run in the editor. They exist so that *adding content is a form, not a hunt through five places.*

| Menu item | What it does | Why it exists |
|---|---|---|
| **Eryville > New Character...** (`NewCharacterWizard`) | A window: name, rarity, "copy settings from" (a template character), animation sprite sheet, small sprite, portrait, face icon, and two ticks ("hireable in this scene", "add to gacha pools"). **Create** makes the CharacterType (copy of the template, new `typeId`), a **CharacterAnimationSet filled from the sheet by frame names** (`walk_down_0`...), a **body scale** that makes the new picture as tall as the template's, shares the template's prefab, and adds the character to `CharacterManager.AllCharacters` and to every gacha pool. | Before this you needed: a prefab per character, a unique id, entries in two lists, and animation frames dragged by hand. |
| **Eryville > New Building...** (`NewBuildingWizard`) | Same idea for buildings: type, animation set from a sheet (frames `closed_0`, `open_0`, `opening_0`...), a prefab that is a copy of the template's (so it has the same behaviour scripts), a free `typeId`, and its entry in `BuildingPlacer.AllBuildings`. | Same reason. |
| **Eryville > Check Scene** | Open GameScene and run it: reports a game manager that is missing or in the scene twice (the list is `GameBootstrap.SceneManagers`). | An easy mistake when editing the scene by hand. |
| **Eryville > Check Characters / Check Buildings** | Lists mistakes (duplicate ids, missing prefab, missing sprite, wrong art style, not on the lists...). | Silent mistakes (a duplicate id corrupts saves) are caught before playing. |
| **Eryville > New Story Chapter / Check Story** | Makes a chapter asset in `Resources/Story` (finds it automatically); the check parses every script and reports mistakes. | |
| **Eryville > New Quest / Check Quests** | Quest asset in `Resources/Quests`; the check also compares quests that pay letters with `firebase/functions/src/config.ts`. | The server must know about letter-paying quests. |
| **Eryville > New Region / Check Regions** | A Region asset with a free colour; the check compares the PNG with the assets and tests reachability. | |
| **Eryville > Play From Title Screen** (toggle) | Pressing Play always starts at the title, like the real game. | |
| Inspector: **Fill from sprite sheet** box on *Character Animations* and *Building Animations* assets | Re-fills an animation set from a sliced sheet. | |
| Automatic: `RegionImageImporter` | Sets the region PNG's import settings (readable, uncompressed, point filter) every time it is imported. | A new drawing "just works". |
| **Create > Scriptable Objects > ...** | The `[CreateAssetMenu]` entries: BuildingType, Character, Recipe, Item, Quest, Story Chapter, Region, Region Decor Set, Road, Gacha Pool, Lighting Profile, Building/Character Animations. | |

Plain-language rule of thumb: **a new character or building = use the wizard, then tune numbers in the Inspector, then run the matching Check.** For a pullable character also add it to `firebase/functions/src/config.ts` (the wizard tells you).

---

## 6. Script by script

*Only the functions that matter are listed (the ones other code or you would call, and when they run). "Edit this" says what is safe to change yourself.*

### Core (`Scripts/Core`)
| Script | What it is | Key functions / when |
|---|---|---|
| **GameBootstrap** | The one file that says how managers come to exist (section 1). | `StartServices` (Unity calls it once after the first scene loads), `Ensure<T>(host)` (add a helper next to its owner), `SceneProblems(count)` (the check behind Check Scene), `Describe()` (the Cheats > Tools line). Edit the lists `SceneManagers` / `StartServicesNow` when you add a manager. |
| **GameManager** | Holds `currentGameState` (Normal/Menu...), `worldState`, `SimulationPaused`. Wired to the scene's Save/Load buttons. | `SaveGame/LoadGame` (menu buttons), `LoadMainMenu`, `QuitGame`, `AdvanceTimeOfDay`. |
| **GameClock** | The time of day. | `SetMode(InGame/RealTime)`, `Advance` (next phase), `SetTime`. Raises the `TimeOfDayChanged` event. Edit: `secondsPerPhase` in the Inspector. |
| **TimeOfDay / WorldState** | Enums (values are stored in assets: only add at the end). | |
| **WageSystem** | Pays wages each Morning, then runs the daily loyalty rules. | `RunPayroll` (called on Morning, and by a cheat). |
| **ResourceManager** | The town's stock + capacity + production loop. | `Get/Add/changeResourceAmount`, `Capacity`, `ProduceFor(seconds)` (every second). |
| **SaveSystem / SaveData** | Writes and reads the whole game. | `Save`, `Load`, `HasSave`, `Delete`; `CurrentVersion`. Edit `SaveData` only with a version bump. |
| **DayNightCycle / LightingProfile / NightLight** | The light colour from the hour; `NightLight` fades a lamp at night. | `Apply` each frame. Edit: make a LightingProfile asset. |
| **Resource** | Small data class (name, amount) in the stock. | |

### Gameplay / Characters
| Script | What it is | Key functions / when |
|---|---|---|
| **CharacterType** | Template (see section 2). | Edit in the Inspector. |
| **OwnedCharacter** | Live record of an owned character. | `SpecialtyMultiplier`, `BuffMultiplier(stat)`, `SetSpeedModifier`, `RefreshBuffs`. `SetWorkBuilding/SetHomeBuilding` are internal (called only by Building). |
| **Character** | The body. | `Bind(owned)` (when spawned), `ApplySchedule(time)` (each time of day and when job/home changes), `OnClicked` (opens details), `StartDining/CancelDining`, `ShowEating`. |
| **CharacterManager** | The roster. | `Hire`, `Dismiss`, `Restore`/`ClearAll` (loading), `SpawnAvatar/DespawnAvatar`, `AssignWorker/AssignResident`, `OnTimeOfDayChanged` (the handler for the clock's event), `FindHomeless`. |
| **CharacterMovement** | Walks waypoints. | `FollowPath(waypoints)`, `Stop`, `FaceToward`; raises `Arrived`. |
| **CharacterSchedule** | Runtime lookup of the type's schedule rows. | `TryGetSlot`, `TrySlotDuring`. |
| **CharacterAnimator / AnimationPlayer / CharacterAnimationSet / AnimationNaming / Facing** | Picks the walking/standing pictures per direction and mood; the set is an asset filled from frame names. | `AnimationNaming.Fill`, `CharacterAnimator.PlayOnce(AnimKey.EnterBuilding...)`. |
| **CharacterSilhouette** | Faint outline when a building hides a character. | |
| **MoodSystem** | Moves everyone's mood each second from rules. | `AddRule` (add your own `IMoodRule`). |
| **LoyaltyRules / LoyaltySettings** | Daily loyalty change from rules; numbers in `Resources/LoyaltySettings`. | `ApplyPayday` (called by WageSystem), `Add(rule)`. |
| **CharacterChecks** | The pure part of Check Characters. | |

### Gameplay / City (buildings)
| Script | What it is | Key functions / when |
|---|---|---|
| **BuildingType** | Template. | `CanAfford`, `Pay`, `CostText`, `Recipes`. |
| **Building** | Live building. | `Initialize(type, cell)` (when built), `TryAssignWorker/RemoveWorker`, `TryAssignResident`, `WorkerArrived/Left`, `RestingArrived/Left`, `ApplyView(blend)`, `OnClicked` (raises `Selected` → details), dining seats (`ReserveSeat`, `DinerArrived`). |
| **BuildingManager** | Owns the list. | `Build`, `Move`, `Remove`, `CanPlace`, `FindNearest`, `ClearAll` (loading), `GetFootprint(anchor, size)` (which cells a building covers). |
| **BuildingPlacer** | Placing and moving. | `SelectBuildingToPlace`, `ConfirmPlacement`, `CancelPlacing`, `StartMoving`. Reads clicks through `InputManager`. |
| **MapGrid** | Cells: bounds, buildings, roads, usable/blocked. | `IsUsable`, `IsBlocked`, `InBounds`, `WorldToCell`, `CellCenterToWorld`, `PlaceBuilding/RemoveBuilding`, `SetRoad`, `SpeedMultiplierAt`. `Version` goes up on every change (invalidates cached routes). |
| **ResourceProducer** | Production on a building prefab. | `PrepareLine()` (each second), `OutputPerSec`, `StatusText`. |
| **Housing / Tavern / CityHall** | Small prefab behaviours. | `Housing.OnBuildingInitialized`, `Tavern` (marker; `GachaSystem.FindTavern`), `CityHall.OnBuildingClicked`. |
| **BuildingArt** (`BuildingLayout`, `DepthSorting`, `BuildingOpenState`) | Pure maths for picture placement, draw order, open/closed rule. | `DepthSorting.Order(y)`. |
| **BuildingAnimator / BuildingAnimationSet / CityView** | Open/closed animation; the flat/3/4 switch. | `CityView.Toggle`. |
| **BuildingChecks** | The pure part of Check Buildings. | |

### Gameplay / Roads, Navigation, Production, Food, Gacha, Map
| Script | What it is | Key functions / when |
|---|---|---|
| **RoadType, RoadManager, RoadPlacer** | Road template; build/remove roads; paint roads by dragging. | `RoadManager.Build/Remove`, `RoadPlacer.StartPainting/StartErasing/Cancel`, `BeginTouchStroke`. |
| **GridPathfinder** | A* on the grid. | `FindPath(starts, goals)`. Pure. |
| **PathService** | Route requests for characters. | `Request(from, fromBuilding, toBuilding, callback)`. Result has `Why` text when no route exists. |
| **ItemType, ItemCatalog, Recipe** | Items and what buildings make. | `ItemCatalog.Get(name)`, `Recipe.PerSecond`. |
| **ProductionNetwork** | Shares stock between producers. | `Step(lines, stock, seconds)`. Pure. |
| **HungerRules, HungerSystem, FoodSettings, EatBubble** | Hunger and meals. | `HungerSystem.Tick(1s)`, `CompleteMeal`; rules are pure. Edit `Resources/FoodSettings`. |
| **GachaPool, GachaRoller, GachaSystem, Tavern, Rarity, SelfAwareness** | Recruitment. | `GachaSystem.Pull(count)`, `BuyLetter`, `CanPull`; `GachaRoller.Pick` (pure dice); `AwarenessLevel/BuffStat` in `SelfAwareness.cs`. Edit the `TavernPool` asset for odds/pity. |
| **Region, RegionMap, MapRegions, RegionDecor, RegionDecorSet, RegionChecks, ClearingManager** | The Map's regions and clearing. | `MapRegions.IsUsable`, `RegionAtWorld`, `OverlayTileAt`; `ClearingManager.StartClearing`, `WorkRate`, `Complete`, `AdvanceAway`, `Restore/Export`. |

### Story, Quests, Connection
| Script | What it is | Key functions / when |
|---|---|---|
| **StoryChapter, StoryScript, StoryPlayer, StoryManager, StoryState** | Chapters, the text format, playing, tracking. | `StoryScript.Parse` (when a chapter loads), `StoryManager.NextAutomatic` (Update), `Play`, `Export/Restore` (save). |
| **StoryCondition, StoryEffect, UnityStoryWorld, StoryChecks** | Conditions/effects shared with quests; the bridge to the real game. | `StoryCondition.Test`, `StoryEffect.Apply`. **To add a new kind**: add to the enum, `Test`, `Describe`, and `UnityStoryWorld`. |
| **Quest, QuestObjective, QuestLog, QuestStatus, QuestManager, QuestChecks** | Quests. | `QuestManager.Evaluate` (each frame), `Accept`, `Claim`, `StartById`, `Export/Restore`. |
| **Connection, ConnectionBuffs, ConnectionWatcher** | A character's chapters/quests and the buffs they earn; announces when something becomes playable. | `Connection.ItemsFor(type)`, `ConnectionBuffs.Multiplier(type, stat)`. |

### Notifications, Input, Menu, Backend, Diagnostics
| Script | What it is | Key functions / when |
|---|---|---|
| **Notify, Notification, NotificationCenter, NotifyActions** | Messages. | `Notify.Show(...)` from anywhere. |
| **InputManager, CameraController, TouchGestures, TouchCameraControls, UiHit, IClickable, IPlacementMode** | Clicks, camera, touch. | `CameraController.FocusOn(world)`, `UiHit.IsOver(screenPos)`. Make anything clickable with `IClickable.OnClicked`. |
| **TitleScreen, TitleBootstrap, SceneTransition** | The front page and scene fades. | `SceneTransition.Go(sceneName)`. |
| **Backend, IGameBackend, LocalBackend, BackendSelector, BackendMessages, Firebase/*** | The server layer. | Game code calls `Backend.Current.Pull/SaveBlob/LoadBlob/ClaimQuest/BuyLetter`. |
| **GameSession, OfflineProgress, RealTimeCalendar, TimeSources** | App lifecycle saving; time away; real-time clock maths. | `OfflineProgress.Apply(seconds)`. |
| **Cheats, StressTest, StressBenchmark, PerfOverlay, FrameStatsWindow** | Testing tools (editor / Development builds). | Cheats menu rows call `Cheats.*`. |

### UI
| Script | What it is | Key functions / when |
|---|---|---|
| **UIManager** | Menus, panels, details, assign list, placing, world taps. | `TogglePanel(panel)` (open/close one menu at a time), `ShowCharacterDetails/ShowBuildingDetails` (when something is clicked), `OpenBookTab`, `CloseBook`, `OpenRegion`, `GenerateAssignCharactertoBuildingButtons` (Assign button), `UpdateResourceUI`. |
| **BookUi** | Resource bar, Settings/Book buttons, the Book and its tabs, slide animation, places the pages. | `Relayout()` (when the screen shape changes), `Tick(dt)` each frame, `ToggleBook/ToggleSettings/ToggleDropdown`. |
| **UILayout** | Portrait/landscape adaptation; details layout. | `Tick()` (each frame, returns true when the shape changed), `Apply()`. |
| **MenuPanels** | Builds panels, headers, scroll lists, rows, cards. | Used by every menu class. Change the look of menus here. |
| **TownMenu/TownList, RecruitMenu, QuestMenu, StoryMenu, NotificationMenu, ConnectionMenu, RegionMenu, SummaryMenu, CheatMenu** | One panel each. | `Show()` when opened, `Refresh()` about once a second (rebuilds only if the text changed). |
| **DialogueBox, RevealPopup, ToastView/ToastItem, PlacementBar** | Story dialogue, "who did you recruit" screen, banners, Place/Cancel strip. | |

### Editor
See section 5.

---

## 7. What you can read or change yourself

| You want to... | Do this |
|---|---|
| Change a number of a building/character/recipe | Inspector on its asset (`ScriptableObjects/`). Nothing else. |
| Add a building or character | **Eryville > New Building... / New Character...**, then tune, then **Check**. |
| Change how fast hunger works, meal times | `Resources/FoodSettings`. |
| Change loyalty rules' numbers | `Resources/LoyaltySettings`. |
| Change gacha odds | `ScriptableObjects/Gacha/TavernPool` (and `firebase/functions/src/config.ts` online). |
| Write story / quests | **New Story Chapter / New Quest** (see `docs/STORY.md`, `QUESTS.md`). |
| Change the map | Edit `Resources/Regions/RegionMap.png` + Region assets (`docs/MAP.md`). |
| Change the look of all menus | `UI/MenuPanels.cs` (colours, sizes) and the `ButtonPrefab`. |
| Change the main screen layout | `UI/BookUi.cs` (`Relayout`, `Apply`). |
| Add a new thing the story can check | `StoryCondition` (enum, `Test`, `Describe`) + `UnityStoryWorld`. |
| Add a reason mood/loyalty changes | Implement `IMoodRule` / `ILoyaltyRule` and `Add` it. |
| See whether a change broke anything | `tools/headless/run.sh` (compile + 500 simulation checks), `tools/headless/render.sh` (pictures of the UI). |

**Adding a manager:** decide which of the three ways it is (section 1), put it in `GameBootstrap`'s list, and run **Eryville > Check Scene** (way 1) or press Play and read **Cheats > Tools** (ways 2 and 3).

**Where things are most likely to bite:** `typeId`s (unique, never change), the `AllBuildings`/`AllCharacters` lists, the save version, `config.ts` matching the game, enums stored in assets (only add at the end).

## 8. The other docs

`docs/ARCHITECTURE.md` (short map), `NEW_CHARACTER.md`, `NEW_BUILDING.md`, `PRODUCTION.md`, `FOOD.md`, `DAY_NIGHT.md`, `STORY.md`, `QUESTS.md`, `CONNECTION.md`, `NOTIFICATIONS.md`, `MAP.md`, `ART_GUIDE.md`, `NAMING.md` (every player-facing name), `DEPLOYMENT.md` + `FIREBASE_SETUP.md` (server), `TO_TEST.md` (what to look at in Unity), `TITLE_SCREEN.md`.
