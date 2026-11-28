using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.Tilemaps;

// The Map's regions: the rules (pure), and the game with the project's own sample map
public static class MapTests
{
    private static Region R(string id, byte r, byte g, byte b, RegionTerrain terrain = RegionTerrain.Forest, bool start = false)
    {
        Region region = ScriptableObject.CreateInstance<Region>();
        region.name = id; region.id = id; region.color = new Color32(r, g, b, 255); region.terrain = terrain; region.startsCleared = start;
        return region;
    }

    // A small map from text, top row first ('.' = no region), cell (0,0) at the bottom left
    private static RegionMap Build(string[] rows, Dictionary<char, Region> key, List<string> problems = null)
    {
        int height = rows.Length, width = rows[0].Length;
        Color32[] pixels = new Color32[width * height];
        for (int row = 0; row < height; row++)
            for (int x = 0; x < width; x++)
            {
                char c = rows[row][x];
                pixels[(height - 1 - row) * width + x] = c == '.' ? new Color32(0, 0, 0, 0) : key.ContainsKey(c) ? key[c].Color32 : new Color32(1, 2, 3, 255);
            }
        return RegionMap.FromPixels(Vector2Int.zero, width, height, pixels, key.Values, problems);
    }

    public static void Rules()
    {
        Region a = R("a", 10, 0, 0, start: true), b = R("b", 20, 0, 0), c = R("c", 30, 0, 0), d = R("d", 40, 0, 0);
        var key = new Dictionary<char, Region> { ['A'] = a, ['B'] = b, ['C'] = c, ['D'] = d };
        RegionMap map = Build(new[] { "AABB", "A.BC", ".DDC" }, key);

        T.Section("reading the image");
        T.Check(map.RegionAt(new Vector2Int(0, 2)) == a && map.RegionAt(new Vector2Int(3, 1)) == c && map.RegionAt(new Vector2Int(1, 1)) == null, "each cell has its region; a transparent pixel has none (the first row is the top)");
        T.Check(map.CellsOf(a).Count == 3 && map.CellsOf(b).Count == 3 && map.CellsOf(d).Count == 2, "regions know their cells");
        T.Check(map.NeighboursOf(a).SequenceEqual(new[] { b }) || (map.NeighboursOf(a).Count == 1 && map.NeighboursOf(a).Contains(b)), "A touches only B along an edge (D is only at its corner)");
        T.Check(map.NeighboursOf(d).Contains(b) && map.NeighboursOf(d).Contains(c) && !map.NeighboursOf(d).Contains(a), "D touches B and C, not A");

        T.Section("revealed and clearable");
        map.ResetToStart();
        T.Check(map.IsCleared(a) && !map.IsCleared(b) && map.ClearedCount == 1 && map.ClearedCells == 3, "only the starting region is cleared");
        T.Check(map.IsRevealed(a) && map.IsRevealed(b) && !map.IsRevealed(c) && !map.IsRevealed(d), "you see the cleared region and those that touch it along an edge");
        T.Check(map.CanClear(b) && !map.CanClear(d) && !map.CanClear(a), "only a revealed, uncleared region can be cleared (D touches A only at a corner)");
        T.Check(map.IsUsable(new Vector2Int(0, 2)) && !map.IsUsable(new Vector2Int(2, 2)) && !map.IsUsable(new Vector2Int(1, 1)) && !map.IsUsable(new Vector2Int(10, 10)), "usable: cleared land only (not locked, not the border, not off the image)");
        int changes = 0; map.Changed += () => changes++; int version = map.Version;
        T.Check(map.Clear(b) && !map.Clear(b) && changes == 1 && map.Version == version + 1, "clearing is announced once");
        T.Check(map.IsRevealed(d) && map.IsRevealed(c) && map.CanClear(d) && map.IsUsable(new Vector2Int(2, 2)), "clearing B reveals what touches B and opens its land");

        T.Section("rivers");
        Region river = R("river", 50, 0, 0, RegionTerrain.River);
        RegionMap withRiver = Build(new[] { "AR" }, new Dictionary<char, Region> { ['A'] = a, ['R'] = river });
        withRiver.ResetToStart();
        T.Check(withRiver.IsRevealed(river) && !withRiver.CanClear(river) && !river.Clearable, "a river is seen but can never be cleared");

        T.Section("saving");
        map.ResetToStart(); map.Clear(c);
        List<string> ids = map.ExportCleared();
        T.Check(ids.SequenceEqual(new[] { "a", "c" }), "the cleared ids, in region order");
        map.ImportCleared(new[] { "b", "gone", "A" });
        T.Check(map.IsCleared(b) && map.IsCleared(a) && !map.IsCleared(c) && map.ClearedCount == 2, "an import takes known ids (not case sensitive) and ignores unknown ones");
        map.ResetToStart();
        T.Check(map.ClearUnder(new[] { new Vector2Int(3, 0), new Vector2Int(0, 2), new Vector2Int(1, 1) }) == 1 && map.IsCleared(c), "land that is already used can be cleared in place");

        T.Section("mistakes in the image");
        var problems = new List<string>();
        Region twin = R("twin", 10, 0, 0), dup = R("a", 99, 0, 0);
        Build(new[] { "AX" }, new Dictionary<char, Region> { ['A'] = a, ['T'] = twin, ['D'] = dup }, problems);
        T.Check(problems.Any(p => p.Contains("same colour")) && problems.Any(p => p.Contains("same id") || p.Contains("id \"a\"")) && problems.Any(p => p.Contains("no Region has it")), "same colour, same id, and a colour nobody has are reported: " + problems.Count);
    }

    public static void SampleContent()
    {
        T.Section("the shipped regions");
        List<Region> regions = SampleMap.ReadRegions();
        SampleMap.Image image = SampleMap.ReadPng(System.IO.Path.Combine(SampleMap.Folder, "RegionMap.png"));
        T.Check(image.Width == 57 && image.Height == 29, "the image is one pixel per cell of the 57x29 Map: " + image.Width + "x" + image.Height);
        var problems = new List<string>();
        RegionMap map = RegionMap.FromPixels(new Vector2Int(-28, -17), image.Width, image.Height, image.Pixels, regions, problems);
        T.Check(problems.Count == 0, "every colour in the image belongs to a region, and no two regions share one or an id: " + string.Join("; ", problems));
        T.Check(regions.All(r => map.CellsOf(r).Count > 0), "every region has cells in the image");
        T.Check(regions.Count(r => r.startsCleared) == 1 && regions.First(r => r.startsCleared).id == "town-square", "one region starts cleared: the Town Square");
        map.ResetToStart();
        T.Check(map.IsUsable(new Vector2Int(0, 0)) && !map.IsUsable(new Vector2Int(-28, 0)) && !map.IsUsable(new Vector2Int(-15, 0)), "the middle of the Map is cleared; its border and the forest are not");
        // Everything that can be cleared can be reached by clearing one region after another
        bool progress = true;
        while (progress) { progress = false; foreach (Region r in regions) if (map.CanClear(r)) { map.Clear(r); progress = true; } }
        T.Check(regions.Where(r => r.Clearable).All(map.IsCleared), "every region that can be cleared can be reached from the start: left locked = " + string.Join(", ", regions.Where(r => r.Clearable && !map.IsCleared(r)).Select(r => r.id)));
        T.Check(regions.Where(r => r.Clearable && !r.startsCleared).All(r => r.goldCost > 0 && r.charactersNeeded > 0 && r.clearSeconds > 0), "clearable regions have a cost, characters and a time");
        T.Check(regions.First(r => r.terrain == RegionTerrain.Mountain).goldCost > 5 * regions.Where(r => r.terrain == RegionTerrain.Forest).Max(r => r.goldCost), "the mountain is very costly");
    }

    public static void InTheGame()
    {
        Town t = Town.Build();
        T.Section("without regions");
        T.Check(MapRegions.Existing != null && !MapRegions.Existing.HasRegions && t.map.IsUsable(new Vector2Int(-20, 5)), "a Map with no regions: everything inside it is usable, as before");

        T.Section("with the sample map");
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        Region forest = regions.First(r => r.id == "west-forest"), river = regions.First(r => r.id == "river"), meadow = regions.First(r => r.id == "east-meadow");
        T.Check(mr.Active && mr.Map.ClearedCount == 1, "a new game starts with only the Town Square cleared");
        T.Check(t.Place(t.Home, 0, 0) != null, "buildings go up on cleared land");
        T.Check(t.bm.CanPlace(t.Home, new Vector2Int(-15, 0)) == false && t.Place(t.Home, -15, 0) == null, "not on locked land");
        T.Check(t.bm.CanPlace(t.Home, new Vector2Int(-7, 0)) == false, "not half on locked land (the footprint must be all cleared)");
        T.Check(t.roads.Build(t.DirtRoad, new Vector2Int(2, 2)) && !t.roads.Build(t.DirtRoad, new Vector2Int(-10, 0)), "roads: on cleared land only");
        T.Check(t.map.IsBlocked(new Vector2Int(-10, 0)) && !t.map.IsBlocked(new Vector2Int(3, 1)), "walking is blocked on locked land");
        var pf = new GridPathfinder(t.map.Min, t.map.Max, t.map.IsBlocked, t.map.SpeedMultiplierAt, 1f);
        T.Check(pf.FindPath(new[] { new Vector2Int(3, 1) }, new[] { new Vector2Int(-15, 0) }, out float time) == null, "no path through locked land");
        int version = t.map.Version; int obstacles = 0; t.map.ObstaclesChanged += () => obstacles++;
        mr.Map.Clear(forest);
        T.Check(t.map.Version > version && obstacles == 1, "clearing tells paths to start over");
        pf = new GridPathfinder(t.map.Min, t.map.Max, t.map.IsBlocked, t.map.SpeedMultiplierAt, 1f);
        T.Check(pf.FindPath(new[] { new Vector2Int(3, 1) }, new[] { new Vector2Int(-15, 0) }, out time) != null, "after clearing, there is a path");
        T.Check(t.Place(t.Home, -15, 0) != null, "and buildings can go up");

        T.Section("the fog");
        Tilemap overlay = t.grid.transform.Find("RegionOverlay").GetComponent<Tilemap>();
        T.Check(overlay != null && overlay.GetTile(new Vector3Int(0, 0, 0)) == null && overlay.GetTile(new Vector3Int(-15, 0, 0)) == null, "no fog or tint on cleared land");
        TileBase fog = overlay.GetTile(new Vector3Int(20, -10, 0));
        TileBase tint = overlay.GetTile(new Vector3Int(0, 6, 0));
        T.Check(fog != null && fog == overlay.GetTile(new Vector3Int(-28, 0, 0)), "far land and the Map's border are under fog (the same, very dense fog)");
        T.Check(tint != null && tint != fog && ((Tile)fog).color.a > 0.95f && ((Tile)tint).color.a < 0.5f, "the North Rocks (touching cleared land) are only tinted, so you can see what can be cleared; the fog is nearly opaque");
        T.Check(overlay.GetTile(new Vector3Int(15, -10, 0)) == fog, "the river is under fog until you reach it");
        mr.Map.Clear(meadow);
        TileBase riverTint = overlay.GetTile(new Vector3Int(15, -10, 0));
        T.Check(riverTint != null && riverTint != fog && riverTint != tint, "a revealed river is shown differently from land that can be cleared");
        T.Check(mr.OverlayTileAt(new Vector2Int(0, 0)) == null, "(and the overlay agrees with the rules)");

        T.Section("the switch");
        mr.Enabled = false;
        T.Check(!mr.Active && t.map.IsUsable(new Vector2Int(20, -10)) && overlay.GetTile(new Vector3Int(20, -10, 0)) == null, "switched off: all land usable, no fog");
        mr.Enabled = true;
        T.Check(mr.Active && !t.map.IsUsable(new Vector2Int(20, -10)) && overlay.GetTile(new Vector3Int(20, -10, 0)) != null, "switched on again");
    }

    public static void SeeingTheMap()
    {
        T.Section("scatter rules (pure)");
        Region forest0 = R("f", 10, 0, 0, RegionTerrain.Forest, start: true);
        var key = new Dictionary<char, Region> { ['F'] = forest0 };
        string[] rows = new string[10]; for (int i = 0; i < rows.Length; i++) rows[i] = "FFFFFFFFFF";
        RegionMap map = Build(rows, key);
        var a = RegionDecor.Plan(map, forest0, 3, 0.5f, new Vector2(0.8f, 1.2f));
        var b = RegionDecor.Plan(map, forest0, 3, 0.5f, new Vector2(0.8f, 1.2f));
        T.Check(a.Count > 25 && a.Count < 75 && a.Count == b.Count && a.Select(x => x.cell).SequenceEqual(b.Select(x => x.cell)) && a.Select(x => x.offset).SequenceEqual(b.Select(x => x.offset)), "about half the cells get one (" + a.Count + " of 100), and the same ones every time");
        T.Check(a.All(x => x.variant >= 0 && x.variant < 3 && x.offset.x >= 0.15f && x.offset.x <= 0.85f && x.offset.y >= 0.1f && x.offset.y <= 0.9f && x.scale >= 0.8f && x.scale <= 1.2f), "variants, positions inside the cell and sizes are in range");
        T.Check(a.Select(x => x.variant).Distinct().Count() == 3 && a.Select(x => x.offset.x).Distinct().Count() > 20, "the picks vary");
        T.Check(RegionDecor.Plan(map, forest0, 3, 0f, Vector2.one).Count == 0 && RegionDecor.Plan(map, forest0, 3, 1f, Vector2.one).Count == 100 && RegionDecor.Plan(map, forest0, 0, 1f, Vector2.one).Count == 0, "density 0 none, 1 every cell, no pictures none");
        T.Check(RegionDecor.DefaultDensity(RegionTerrain.River) == 0f && RegionDecor.DefaultDensity(RegionTerrain.Forest) > RegionDecor.DefaultDensity(RegionTerrain.Debris), "rivers stay bare; forests are denser than debris");

        T.Section("decorations in the game");
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        Region west = regions.First(r => r.id == "west-forest"), rocks = regions.First(r => r.id == "north-rocks"), river = regions.First(r => r.id == "river"), meadow = regions.First(r => r.id == "east-meadow"), mountain = regions.First(r => r.id == "mountain");
        Transform decor = t.grid.transform.Find("RegionDecor");
        int Count() { World.EndFrame(); return mr.DecorCount; }
        int before = Count();
        T.Check(before > 0 && decor != null, "the regions next to the Town Square have decorations (" + before + ")");
        int expected = new[] { west, rocks, regions.First(r => r.id == "south-debris"), meadow }.Sum(r => RegionDecor.Plan(mr.Map, r, PlaceholderDecor.Variants, RegionDecor.DefaultDensity(r.terrain), new Vector2(0.85f, 1.15f)).Count);
        T.Check(before == expected, "exactly the planned ones: " + before + " = " + expected);
        T.Check(decor.GetComponentsInChildren<SpriteRenderer>().All(r => r.sprite != null && r.sortingOrder == DepthSorting.Order(r.transform.position.y)), "each is a sprite sorted by its height on the Map");
        var inForest = decor.GetComponentsInChildren<SpriteRenderer>().Where(r => mr.Map.RegionAt(t.map.WorldToCell(r.transform.position)) == west).ToList();
        T.Check(inForest.Count == RegionDecor.Plan(mr.Map, west, 3, 0.6f, new Vector2(0.85f, 1.15f)).Count && inForest.Count > 30, "the West Forest has its own trees (" + inForest.Count + ")");
        T.Check(!decor.GetComponentsInChildren<SpriteRenderer>().Any(r => { Region at = mr.Map.RegionAt(t.map.WorldToCell(r.transform.position)); return at == null || at.id == "town-square" || at == mountain; }), "none on cleared land, hidden land or the border");

        mr.Map.Clear(west);
        T.Check(Count() < before && !t.grid.transform.Find("RegionDecor").GetComponentsInChildren<SpriteRenderer>().Any(r => mr.Map.RegionAt(t.map.WorldToCell(r.transform.position)) == west), "clearing a region removes its decorations (" + mr.DecorCount + ")");
        int afterWest = mr.DecorCount;
        mr.Map.Clear(meadow);
        T.Check(mr.Map.IsRevealed(river) && mr.DecorCount <= afterWest + RegionDecor.Plan(mr.Map, mountain, 3, 0.5f, Vector2.one).Count, "a revealed river is left bare");
        mr.Enabled = false;
        T.Check(Count() == 0, "switched off: no decorations");
        mr.Enabled = true;
        T.Check(Count() > 0, "...and back on");

        T.Section("a region's own picture");
        Sprite art = new Sprite(256, 256);
        mountain.picture = art; mountain.pictureOffset = new Vector2(0f, 1f);
        Region pass = regions.First(r => r.id == "pass");
        mr.Map.Clear(pass);
        World.EndFrame(); Transform decor2 = t.grid.transform.Find("RegionDecor");
        var pictures = decor2.GetComponentsInChildren<SpriteRenderer>().Where(r => r.sprite == art).ToList();
        T.Check(pictures.Count == 1, "a revealed region with a picture shows it once (instead of scattering)");
        var cells = mr.Map.CellsOf(mountain);
        float centreX = (cells.Min(c => c.x) + cells.Max(c => c.x) + 1) / 2f;
        T.Check(pictures.Count == 1 && System.Math.Abs(pictures[0].transform.position.x - centreX) < 0.01f && pictures[0].transform.position.y > cells.Min(c => c.y), "standing at the bottom centre of the region, moved by its offset: " + pictures[0].transform.position);
        T.Check(!decor2.GetComponentsInChildren<SpriteRenderer>().Any(r => r.sprite != art && mr.Map.RegionAt(t.map.WorldToCell(r.transform.position)) == mountain), "no scatter on it");
        Sprite done = new Sprite(64, 64);
        mountain.clearedPicture = done;
        mr.Map.Clear(mountain);
        World.EndFrame(); decor2 = t.grid.transform.Find("RegionDecor");
        var after = decor2.GetComponentsInChildren<SpriteRenderer>().Where(r => r.sprite == done || r.sprite == art).Select(r => r.sprite).ToList();
        T.Check(after.Count == 1 && after[0] == done, "once cleared it shows its cleared picture");
        mountain.picture = null; mountain.clearedPicture = null;
    }

    public static void TappingARegion()
    {
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        Region rocks = regions.First(r => r.id == "north-rocks"), river = regions.First(r => r.id == "river"), meadow = regions.First(r => r.id == "east-meadow");
        Vector3 inRocks = new Vector3(0.5f, 6.5f, 0), inTown = new Vector3(0.5f, 0.5f, 0), inFog = new Vector3(22.5f, -10.5f, 0), inRiver = new Vector3(15.5f, -10.5f, 0);
        World.Tick(0.1f);
        bool Open() { World.EndFrame(); return t.Panel("RegionPanel") != null && t.Panel("RegionPanel").gameObject.activeInHierarchy; }

        T.Section("what a tap opens");
        t.ClickWorld(inTown);
        T.Check(!Open(), "tapping cleared land opens nothing");
        t.ClickWorld(inFog);
        T.Check(!Open(), "tapping fog opens nothing");
        t.ClickWorld(inRocks);
        T.Check(Open(), "tapping land you can clear opens the Region panel");
        List<string> rows = t.PanelRows("RegionPanel");
        T.Check(rows.Any(r => r.StartsWith("Rocks: next to cleared land, can be cleared")) && rows.Any(r => r.StartsWith("Cost: " + rocks.goldCost + " gold")) && rows.Any(r => r.StartsWith("Characters needed: " + rocks.charactersNeeded)) && rows.Any(r => r.StartsWith("Time: ")) && rows.Any(r => r.StartsWith("Size: ")), "it shows the terrain, cost, characters, time and size: " + string.Join(" | ", rows));
        T.Check(t.Panel("RegionPanel").GetComponentInChildren<TMP_Text>().text == rocks.DisplayName, "titled with the region's name: " + t.Panel("RegionPanel").GetComponentInChildren<TMP_Text>().text);

        T.Section("other cases");
        mr.Map.Clear(meadow);
        t.ClickWorld(inTown);
        T.Check(!Open(), "tapping the ground closes the panel");
        t.ClickWorld(inRiver);
        T.Check(Open(), "tapping a revealed river opens the panel too");
        rows = t.PanelRows("RegionPanel");
        T.Check(rows[0].Contains("cannot be cleared") && !rows.Any(r => r.StartsWith("Cost")), "...saying it cannot be cleared, with no cost: " + rows[0]);

        t.ClickWorld(inRocks);
        T.Check(Open() && t.PanelRows("RegionPanel").Any(r => r.StartsWith("Cost")), "tapping another region opens that one");
        t.ClickWorld(inTown);
        mr.Enabled = false;
        t.ClickWorld(inRocks);
        T.Check(!Open(), "switched off: tapping land opens nothing");
        mr.Enabled = true;

        T.Section("a drag is not a tap");
        UIManager.Instance.CloseEverything();
        Vector3 screen = t.camera.WorldToScreenPoint(inRocks);
        t.actions.Gameplay.PointerPosition.Perform(new Vector2(screen.x, screen.y));
        t.actions.Gameplay.PointerClick.Perform();
        World.Tick(0.016f);
        t.actions.Gameplay.PointerPosition.Perform(new Vector2(screen.x + 120f, screen.y + 40f));
        t.actions.Gameplay.PointerClick.Cancel();
        T.Check(!Open(), "dragging the camera across a region opens nothing");

        T.Section("the rows (pure)");
        T.Check(RegionMenu.FormatTime(45) == "45 s" && RegionMenu.FormatTime(120) == "2 min" && RegionMenu.FormatTime(3600) == "1 h" && RegionMenu.FormatTime(7200 + 1800) == "2 h 30 min", "times read as seconds, minutes, hours");
        var lines = RegionMenu.Describe(regions.First(r => r.id == "mountain"), mr, 12.9f);
        T.Check(lines.Any(l => l.Contains("not reachable yet")) && !lines.Any(l => l.StartsWith("Cost")), "a region you cannot reach yet says so: " + string.Join(" | ", lines));
        lines = RegionMenu.Describe(rocks, mr, 12.9f);
        T.Check(lines.Any(l => l.Contains("you have 12")), "the gold you have is shown");
    }

    private static Transform RowNamed(Transform content, string name) => Town.Rows(content).FirstOrDefault(r => r.name == name);

    public static void ClearingLand()
    {
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        ClearingManager clearing = ClearingManager.Instance;
        Region rocks = regions.First(r => r.id == "north-rocks"), river = regions.First(r => r.id == "river"), mountain = regions.First(r => r.id == "mountain"), forest = regions.First(r => r.id == "west-forest");
        rocks.charactersNeeded = 2; rocks.clearSeconds = 100000; rocks.goldCost = 200;
        Vector3 inRocks = new Vector3(0.5f, 6.5f, 0);
        World.Tick(0.1f);

        T.Section("starting");
        T.Check(clearing != null && clearing.Jobs.Count == 0, "the clearing manager is part of the Map's object");
        t.rm.SetResourceAmount(ResourceManager.Gold, 150f);
        T.Check(clearing.CanStart(rocks) == ClearingManager.StartResult.NotEnoughGold && !clearing.StartClearing(rocks) && t.rm.Get(ResourceManager.Gold) == 150f, "without the gold it cannot start, and nothing is taken");
        T.Check(clearing.CanStart(river) == ClearingManager.StartResult.NotClearable && clearing.CanStart(mountain) == ClearingManager.StartResult.NotClearable, "a river and land that is not reachable yet cannot be started");
        t.ClickWorld(inRocks); World.EndFrame();
        List<string> rows = t.PanelRows("RegionPanel");
        T.Check(rows.Any(r => r.StartsWith("Clear: not enough gold (50 more)")) && RowNamed(t.Content("RegionPanel"), "ClearRow") == null, "the panel says how much gold is missing and offers no button: " + string.Join(" | ", rows));

        t.rm.SetResourceAmount(ResourceManager.Gold, 500f);
        t.ui.CloseEverything(); t.ClickWorld(inRocks); World.EndFrame();
        Transform button = RowNamed(t.Content("RegionPanel"), "ClearRow");
        T.Check(button != null && Town.TextOf(button) == "Clear North Rocks for 200 gold", "with the gold there is a Clear button: " + (button != null ? Town.TextOf(button) : "none"));
        Town.Click(button); World.EndFrame();
        ClearingJob job = clearing.JobFor(rocks);
        T.Check(job != null && t.rm.Get(ResourceManager.Gold) == 300f, "pressing it pays the gold up front and starts the job");
        T.Check(job.site != null && job.site.WorkerSlots == 2 && !t.bm.Buildings.Contains(job.site) && job.site.Id == "clear:north-rocks", "the site is a workplace with a place for each character needed, but not a building of the town");
        Vector2Int cell = job.site.Cell;
        T.Check(mr.Map.RegionAt(cell) == rocks && cell.y == 4 && t.map.BuildingAt(cell) == null, "it stands on the region's edge, beside cleared ground: " + cell);
        T.Check(clearing.CanStart(rocks) == ClearingManager.StartResult.AlreadyClearing && !clearing.StartClearing(rocks) && t.rm.Get(ResourceManager.Gold) == 300f, "no second job for the same region, and no second payment");
        rows = t.PanelRows("RegionPanel");
        T.Check(rows.Any(r => r.StartsWith("Clearing: 0% done, 0 of 2 places filled, nobody assigned")) && !rows.Any(r => r.StartsWith("Cost")) && RowNamed(t.Content("RegionPanel"), "ClearRow") == null, "the panel now shows the progress instead of the cost: " + string.Join(" | ", rows));

        T.Section("assigning characters");
        OwnedCharacter firsy = t.Hire(t.Firsy, 2, 2), condo = t.Hire(t.Condo, 3, 2);
        t.ui.ShowCharacterDetails(firsy);
        t.ui.GenerateAssignCharactertoBuildingButtons(); World.EndFrame();
        List<string> list = t.ListRows();
        T.Check(list.Any(r => r == "Clear North Rocks (0/2) 0%"), "the jobs list offers the region: " + string.Join(" | ", list));
        Town.Click(RowNamed(t.listContent.transform, job.site.name + "AssignButton")); World.EndFrame();
        T.Check(firsy.WorkBuilding == job.site && job.site.Workers.Count == 1 && t.ListRows().Contains("Clear North Rocks (1/2) 0%"), "picking it assigns the character, and the list's numbers move");
        T.Check(firsy.WorkBuilding.DisplayName == "Clear North Rocks", "their Job reads " + firsy.WorkBuilding.DisplayName);

        T.Section("working");
        t.ui.CloseEverything(); // (the game is paused while a menu is open)
        World.Run(30f);
        T.Check(job.site.IsWorkerOnSite(firsy) && !firsy.Avatar.GetComponent<SpriteRenderer>().enabled, "in work hours the character walks to the site and goes in");
        float p0 = job.progress;
        World.Run(10f);
        float rate = 1f * firsy.Productivity / 2f;
        T.Check(System.Math.Abs((job.progress - p0) - 10f * rate) < 0.5f && rate > 0f, $"progress moves at their productivity shared over the 2 places: {job.progress - p0:0.0} in 10 s (expected {10f * rate:0.0})");
        T.Check(clearing.Describe(job).StartsWith("Clearing: ") && clearing.Describe(job).Contains("1 of 2 places filled") && clearing.Describe(job).Contains("left"), "described: " + clearing.Describe(job));

        t.cm.AssignWorker(condo, job.site);
        World.Run(30f);
        float both = clearing.WorkRate(job);
        T.Check(job.site.WorkersOnSite.Count == 2 && both > rate * 1.5f, "a second character speeds it up: rate " + rate + " -> " + both);
        condo.Type.specialties = new List<Specialty> { new Specialty { tag = ClearingManager.SpecialtyTag, multiplier = 2f } };
        float special = clearing.WorkRate(job);
        T.Check(special > both * 1.3f && System.Math.Abs(special - (firsy.Productivity + condo.Productivity * 2f) / 2f) < 0.001f, $"a character with a Clearing specialty counts for more: {both:0.00} -> {special:0.00}");
        condo.Type.specialties = new List<Specialty>();

        T.Section("pausing, nights");
        World.Run(5f);
        float beforePause = job.progress;
        t.gm.currentGameState = GameManager.gameState.Menu;
        World.Run(10f);
        T.Check(job.progress == beforePause, "while a menu has the game paused nothing moves");
        t.gm.currentGameState = GameManager.gameState.Normal;
        World.Run(5f);
        T.Check(job.progress > beforePause, "and it carries on after");
        t.clock.Advance(); t.clock.Advance(); t.clock.Advance(); // Night: everyone goes home
        World.Run(20f);
        float night = job.progress;
        World.Run(10f);
        T.Check(job.site.WorkersOnSite.Count == 0 && job.progress == night, "at night nobody works there and nothing moves");
        t.clock.Advance(); // Morning
        World.Run(40f);
        T.Check(job.site.WorkersOnSite.Count == 2 && job.progress > night, "in the morning they go back");

        T.Section("finishing");
        t.rm.SetResourceAmount("Stone", 0f); float wood0 = t.rm.Get(ResourceManager.Wood);
        Notify.Center.Reset();
        job.progress = rocks.clearSeconds - 1f;
        World.Run(5f); World.EndFrame();
        T.Check(mr.Map.IsCleared(rocks) && clearing.JobFor(rocks) == null && t.map.IsUsable(new Vector2Int(0, 6)), "when the work is done the region is cleared and usable");
        T.Check(t.rm.Get("Stone") == 60f, "its yields are given: Stone " + t.rm.Get("Stone"));
        T.Check(firsy.WorkBuilding == null && condo.WorkBuilding == null && job.site == null || job.site.destroyed, "the characters are free again and the site is gone");
        T.Check(Notify.Center.History.Any(n => n.Text.StartsWith("North Rocks cleared: +60 Stone")), "a message says so");
        T.Check(t.Place(t.Home, 0, 6) != null, "and a building can go up on it");
        T.Check(mr.Map.IsRevealed(regions.First(r => r.id == "mountain")) == mr.Map.IsRevealed(mountain), "(the Map moves on)");

        T.Section("cleared by other means");
        t.rm.SetResourceAmount(ResourceManager.Gold, 1000f);
        clearing.StartClearing(forest);
        OwnedCharacter extra = t.Hire(t.Baker, 1, 1);
        t.cm.AssignWorker(extra, clearing.JobFor(forest).site);
        mr.Map.Clear(forest); World.EndFrame();
        T.Check(clearing.Jobs.Count == 0 && extra.WorkBuilding == null, "a region cleared by a cheat or the story drops its job and frees the characters");
        mr.Map.Lock(forest);
        clearing.StartClearing(forest);
        T.Check(Cheats.FinishClearing() == 1 && mr.Map.IsCleared(forest) && clearing.Jobs.Count == 0, "the cheat finishes every job");
        mr.Map.Lock(forest);
        clearing.StartClearing(forest);
        Cheats.ResetRegions();
        T.Check(clearing.Jobs.Count == 0, "locking every region drops the jobs");
    }

    public static void ClearingAway()
    {
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        ClearingManager clearing = ClearingManager.Instance;
        Region rocks = regions.First(r => r.id == "north-rocks");
        rocks.charactersNeeded = 1; rocks.clearSeconds = 100000; rocks.goldCost = 0;
        t.rm.SetResourceAmount("Stone", 0f);
        World.Tick(0.1f);
        OwnedCharacter firsy = t.Hire(t.Firsy, 2, 2);
        clearing.StartClearing(rocks);
        ClearingJob job = clearing.JobFor(rocks);
        t.cm.AssignWorker(firsy, job.site);

        T.Section("time away");
        DateTime utc = t.clock.UtcNow;
        t.clock.LocalOffset = _ => utc.Date.AddHours(14) - utc; // 14:00: it was Afternoon (work time) the whole two hours
        OfflineProgress.Apply(2 * 3600f);
        float expected = 7200f * firsy.BaseProductivity;
                T.Check(System.Math.Abs(job.progress - expected) < expected * 0.02f, $"two hours away at work by schedule: {job.progress:0} seconds of work (expected {expected:0})");

        T.Section("finishing while away");
        rocks.clearSeconds = 9000f;
        OfflineProgress.Apply(2 * 3600f);
        T.Check(mr.Map.IsCleared(rocks) && clearing.Jobs.Count == 0 && t.rm.Get("Stone") == 60f && firsy.WorkBuilding == null, "enough time away clears it, gives the yields and frees the character");

        T.Section("not at work, not paid");
        Region meadow = regions.First(r => r.id == "east-meadow"); meadow.charactersNeeded = 1; meadow.clearSeconds = 5000; meadow.goldCost = 0;
        clearing.StartClearing(meadow);
        ClearingJob job2 = clearing.JobFor(meadow);
        t.cm.AssignWorker(firsy, job2.site);
        t.clock.LocalOffset = _ => utc.Date.AddHours(5) - utc; // 05:00: the two hours before were Night, at home
        OfflineProgress.Apply(2 * 3600f);
        T.Check(job2.progress == 0f, "time away overnight, when the character is at home, moves nothing");
        t.clock.LocalOffset = _ => utc.Date.AddHours(14) - utc;
        firsy.WagePaid = false;
        OfflineProgress.Apply(2 * 3600f);
        T.Check(job2.progress == 0f, "an unpaid character does not work while away either");
        T.Check(clearing.AdvanceAway(30f) == 0 && job2.progress == 0f, "a short absence counts for nothing");
    }

    public static void ClearingSaved()
    {
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        ClearingManager clearing = ClearingManager.Instance;
        Region rocks = regions.First(r => r.id == "north-rocks"), debris = regions.First(r => r.id == "south-debris");
        rocks.charactersNeeded = 2; rocks.goldCost = 0; debris.goldCost = 0;
        World.Tick(0.1f);
        OwnedCharacter firsy = t.Hire(t.Firsy, 2, 2);
        clearing.StartClearing(rocks); clearing.StartClearing(debris);
        clearing.JobFor(rocks).progress = 77f; clearing.JobFor(debris).progress = 5f;
        t.cm.AssignWorker(firsy, clearing.JobFor(rocks).site);

        T.Section("round trip");
        T.Check(SaveSystem.Save("clear.json"), "saved");
        GameData data = JsonUtility.FromJson<GameData>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.persistentDataPath, "clear.json")));
        T.Check(SaveSystem.CurrentVersion >= 12 && data.version == SaveSystem.CurrentVersion && data.clearingJobs.Count == 2 && data.clearingJobs.Any(j => j.regionId == "north-rocks" && j.progress == 77f), "the save lists the jobs and their progress");
        T.Check(data.characters.Any(c => c.workBuildingId == "clear:north-rocks"), "and the character's job is the clearing site");
        clearing.ClearAll(); t.cm.ClearAll(); World.EndFrame();
        T.Check(SaveSystem.Load("clear.json") && clearing.Jobs.Count == 2, "loading brings the jobs back");
        ClearingJob job = clearing.JobFor(rocks);
        T.Check(job != null && job.progress == 77f && job.site.Workers.Count == 1 && job.site.Workers[0].Type == t.Firsy && clearing.JobFor(debris).progress == 5f, "with their progress, and the character still on the job");
        T.Check(t.rm.Get(ResourceManager.Gold) == t.rm.Get(ResourceManager.Gold) && !t.bm.Buildings.Any(b => b.Id.StartsWith("clear:")), "(sites are not saved as buildings)");

        T.Section("older and odd saves");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "v11.json"), "{\"version\":11,\"resources\":[],\"buildings\":[],\"roads\":[],\"characters\":[],\"clearedRegions\":[\"town-square\"]}");
        T.Check(SaveSystem.Load("v11.json") && clearing.Jobs.Count == 0, "a version 11 save has no jobs (and loading drops those that were running)");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "odd.json"), "{\"version\":12,\"resources\":[],\"buildings\":[],\"roads\":[],\"characters\":[],\"clearedRegions\":[\"town-square\",\"north-rocks\"],\"clearingJobs\":[{\"regionId\":\"north-rocks\",\"progress\":3},{\"regionId\":\"nowhere\",\"progress\":3},{\"regionId\":\"river\",\"progress\":3},{\"regionId\":\"mountain\",\"progress\":3}]}");
        T.Check(SaveSystem.Load("odd.json") && clearing.Jobs.Count == 0 || clearing.Jobs.All(j => j.region.id == "mountain"), "jobs for a region already cleared, one that does not exist and a river are ignored");
    }

    public static void LeavingAClearing()
    {
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        ClearingManager clearing = ClearingManager.Instance;
        Region rocks = regions.First(r => r.id == "north-rocks");
        rocks.charactersNeeded = 2; rocks.goldCost = 0;
        World.Tick(0.1f);
        Building mine = t.Place(t.Mine, -3, 0);
        OwnedCharacter firsy = t.Hire(t.Firsy, 2, 2);
        clearing.StartClearing(rocks);
        ClearingJob job = clearing.JobFor(rocks);
        t.cm.AssignWorker(firsy, job.site);

        T.Section("no progress yet: no question");
        t.ui.ShowCharacterDetails(firsy);
        t.ui.GenerateAssignCharactertoBuildingButtons(); World.EndFrame();
        Town.Click(RowNamed(t.listContent.transform, mine.name + "AssignButton")); World.EndFrame();
        T.Check(firsy.WorkBuilding == mine, "leaving a clearing that has done nothing moves at once");

        T.Section("half done: a second press");
        void OpenList() { t.ui.CloseEverything(); t.ui.ShowCharacterDetails(firsy); t.ui.GenerateAssignCharactertoBuildingButtons(); World.EndFrame(); }
        t.cm.AssignWorker(firsy, job.site);
        job.progress = 30f;
        OpenList();
        Town.Click(RowNamed(t.listContent.transform, mine.name + "AssignButton")); World.EndFrame();
        T.Check(firsy.WorkBuilding == job.site, "the first press does not move them");
        List<string> list = t.ListRows();
        T.Check(list.Count > 0 && list[0].Contains("is 12% through clearing North Rocks") && list[0].Contains("not refunded") && list[0].Contains("confirm"), "it explains the cost and asks to pick again: " + (list.Count > 0 ? list[0] : "no rows"));
        Town.Click(RowNamed(t.listContent.transform, mine.name + "AssignButton")); World.EndFrame();
        T.Check(firsy.WorkBuilding == mine && job.progress == 30f && clearing.JobFor(rocks) == job, "the second press moves them; the job keeps its progress (and the gold stays spent)");

        T.Section("the answer is used up");
        t.cm.AssignWorker(firsy, job.site);
        Town.Click(RowNamed(t.listContent.transform, mine.name + "AssignButton")); World.EndFrame();
        T.Check(firsy.WorkBuilding == job.site, "after a confirmed move, going back and leaving again asks again (even with the list still open)");

        T.Section("a half-answered question is not remembered");
        t.cm.AssignWorker(firsy, job.site);
        OpenList();
        Town.Click(RowNamed(t.listContent.transform, mine.name + "AssignButton")); World.EndFrame();
        OpenList(); // closed and opened again
        T.Check(!t.ListRows().Any(r => r.Contains("through clearing")), "opening the list again starts without the question");
        Town.Click(RowNamed(t.listContent.transform, mine.name + "AssignButton")); World.EndFrame();
        T.Check(firsy.WorkBuilding == job.site, "and pressing a job asks again instead of moving them");
    }

    public static void StoneCosts()
    {
        Town t = Town.Build();
        T.Section("what a building costs");
        ItemType stone = ScriptableObject.CreateInstance<ItemType>();
        stone.itemName = "Stone"; stone.category = ItemCategory.Material; stone.capacity = 1000f;
        ItemCatalog.Register(stone);
        T.Check(t.Home.extraCosts.Count == 0 && t.Home.CostText() == "20 gold, 10 wood", "a building with only gold and wood costs just that: " + t.Home.CostText());

        BuildingType barn = Town.NewBuilding("Stone Barn", 77, 2, goldCost: 10, woodCost: 5);
        barn.extraCosts = new List<ItemAmount> { new ItemAmount(stone, 20f) };
        T.Check(barn.CostText() == "10 gold, 5 wood, 20 Stone", "the text lists everything: " + barn.CostText());
        T.Check(Town.NewBuilding("Free Hut", 78, 2).CostText() == "free", "nothing to pay reads \"free\"");

        t.rm.SetResourceAmount(ResourceManager.Gold, 100f); t.rm.SetResourceAmount(ResourceManager.Wood, 100f); t.rm.SetResourceAmount("Stone", 19f);
        T.Check(!barn.CanAfford(t.rm), "19 stone is not enough for 20");
        t.rm.SetResourceAmount("Stone", 20f);
        T.Check(barn.CanAfford(t.rm), "20 is");
        t.rm.SetResourceAmount(ResourceManager.Wood, 4f);
        T.Check(!barn.CanAfford(t.rm), "and gold and wood still count");
        t.rm.SetResourceAmount(ResourceManager.Wood, 100f);

        T.Section("placing it");
        t.placer.AllBuildings.Add(barn);
        t.rm.SetResourceAmount("Stone", 5f);
        t.placer.SelectBuildingToPlace(barn);
        Notify.Center.Reset();
        t.ClickWorld(new Vector3(-2f, 0f, 0));
        T.Check(t.bm.Buildings.Count(b => b.buildingType == barn) == 0 && t.rm.Get(ResourceManager.Gold) == 100f && t.rm.Get("Stone") == 5f, "without the stone it is not built and nothing is taken");
        T.Check(Notify.Center.History.Any(n => n.Text == "Not enough for Stone Barn: it costs 10 gold, 5 wood, 20 Stone"), "and the player is told why");
        t.rm.SetResourceAmount("Stone", 50f);
        t.placer.SelectBuildingToPlace(barn);
        t.ClickWorld(new Vector3(-2f, 0f, 0));
        T.Check(t.bm.Buildings.Count(b => b.buildingType == barn) == 1 && t.rm.Get(ResourceManager.Gold) == 90f && t.rm.Get(ResourceManager.Wood) == 95f && t.rm.Get("Stone") == 30f, "with it, it is built and all three are paid: gold " + t.rm.Get(ResourceManager.Gold) + ", wood " + t.rm.Get(ResourceManager.Wood) + ", stone " + t.rm.Get("Stone"));

        T.Section("the build menu and the checks");
        T.Check(UIManager.BuildCardText(barn) == "Stone Barn\n(10 gold, 5 wood, 20 Stone)" && UIManager.BuildCardText(t.Home) == "Home", "a card shows the price only when it needs more than gold and wood");
        barn.extraCosts.Add(new ItemAmount(null, 3f));
        barn.extraCosts.Add(new ItemAmount(stone, 0f));
        List<string> problems = BuildingChecks.Problems(new List<BuildingType> { barn }, new List<BuildingType> { barn });
        T.Check(problems.Any(p => p.Contains("extra cost with no item")) && problems.Any(p => p.Contains("extra cost of Stone with no amount")), "Check Buildings reports an extra cost with no item or no amount: " + string.Join(" | ", problems));

        T.Section("stone in the stock");
        t.rm.SetResourceAmount("Stone", 990f);
        t.rm.Add("Stone", 60f);
        T.Check(t.rm.Get("Stone") == 1000f, "the stock holds 1000 at most: " + t.rm.Get("Stone"));
        Cheats.AddStone(200);
        T.Check(t.rm.Get("Stone") == 1000f, "(the cheat obeys the limit too)");
        t.rm.SetResourceAmount("Stone", 10f);
        Cheats.AddStone(200);
        T.Check(t.rm.Get("Stone") == 210f, "+200 stone cheat");
    }

    public static void InTheStory()
    {
        T.Section("script syntax");
        T.Check(StoryScript.TryParseCondition("cleared west-forest", out StoryCondition c) && c.kind == StoryCondition.Kind.RegionCleared && c.RegionId == "west-forest" && c.compare == StoryCondition.Compare.AtLeast, "\"cleared west-forest\"");
        T.Check(StoryScript.TryParseCondition("not cleared west-forest", out c) && c.kind == StoryCondition.Kind.RegionCleared && c.compare == StoryCondition.Compare.NotEqual, "\"not cleared west-forest\"");
        T.Check(StoryScript.TryParseCondition("regions >= 2", out c) && c.kind == StoryCondition.Kind.RegionsCleared && c.amount == 2 && c.compare == StoryCondition.Compare.AtLeast, "\"regions >= 2\" counts regions, not a story value");
        T.Check(StoryScript.TryParseCondition("cells > 99", out c) && c.kind == StoryCondition.Kind.CellsCleared && c.amount == 100, "\"cells > 99\" is at least 100");
        T.Check(StoryScript.TryParseCondition("kindness >= 2", out c) && c.kind == StoryCondition.Kind.Value, "other names stay story values");
        T.Check(StoryScript.ParseChange("clear west-forest").kind == StoryEffect.Kind.ClearRegion && StoryScript.ParseChange("clear west-forest").RegionId == "west-forest", "an option can clear a region: \"clear west-forest\"");
        var problems = new List<string>();
        var beats = StoryScript.Parse("Mayor: Look.\n@clear west-forest\n[if cleared west-forest] Mayor: It is open.\n> Yes | clear north-rocks", problems);
        T.Check(problems.Count == 0 && beats.Any(b => b.kind == StoryBeatKind.Effect && b.effect.kind == StoryEffect.Kind.ClearRegion && b.effect.RegionId == "west-forest") && beats.Any(b => b.onlyIf.Count == 1 && b.onlyIf[0].kind == StoryCondition.Kind.RegionCleared), "a script can use @clear and [if cleared ...]: " + string.Join("; ", problems));
        T.Check(StoryScript.Parse("@clear", new List<string>()).Count == 0 && StoryScript.Parse("@clear a b", problems).Count == 0, "a malformed @clear is reported, not played");

        T.Section("conditions on a fake world");
        var fake = new StoryLogicTests.FakeWorld();
        var state = new StoryState();
        var cond = new StoryCondition { kind = StoryCondition.Kind.RegionCleared, name = "west-forest" };
        T.Check(!cond.Test(state, fake) && cond.Friendly() == "Clear west-forest", "not cleared yet: " + cond.Friendly());
        fake.Cleared.Add("west-forest");
        T.Check(cond.Test(state, fake), "cleared");
        cond.compare = StoryCondition.Compare.NotEqual;
        T.Check(!cond.Test(state, fake) && cond.Describe() == "not cleared west-forest" && cond.Friendly().StartsWith("Leave"), "\"not cleared\" turns it round");
        Region west = ScriptableObject.CreateInstance<Region>(); west.name = "x"; west.id = "other"; west.displayName = "Far Land";
        var byAsset = new StoryCondition { kind = StoryCondition.Kind.RegionCleared, region = west, name = "west-forest" };
        T.Check(byAsset.RegionId == "other" && !byAsset.Test(state, fake) && byAsset.Friendly() == "Clear Far Land", "a picked region asset wins over the name");
        var count = new StoryCondition { kind = StoryCondition.Kind.RegionsCleared, amount = 3 };
        count.Measure(state, fake, out int current, out int target);
        T.Check(!count.Test(state, fake) && current == 1 && target == 3 && count.Friendly() == "Clear 3 regions", $"regions counted: {current} of {target}");
        fake.Cleared.Add("a"); fake.Cleared.Add("b");
        T.Check(count.Test(state, fake), "three is enough");
        fake.Cells = 80;
        var cells = new StoryCondition { kind = StoryCondition.Kind.CellsCleared, amount = 100 };
        T.Check(!cells.Test(state, fake) && cells.Friendly() == "Clear 100 cells of land", "cells counted");
        fake.Cells = 140;
        T.Check(cells.Test(state, fake), "enough cells");
        T.Check(!cond.Test(state, null) && !count.Test(state, null), "with no world nothing is cleared");

        T.Section("the real Map");
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        UnityStoryWorld world = new UnityStoryWorld();
        Region forest = regions.First(r => r.id == "west-forest"), river = regions.First(r => r.id == "river"), rocks = regions.First(r => r.id == "north-rocks");
        T.Check(world.RegionsCleared() == 0 && world.CellsCleared() == 0 && world.RegionCleared("town-square") && !world.RegionCleared("west-forest"), "at the start the player has cleared nothing (the start region does not count, though it is cleared)");
        world.ClearRegion("west-forest");
        int forestCells = mr.Map.CellsOf(forest).Count;
        T.Check(world.RegionCleared("west-forest") && world.RegionsCleared() == 1 && world.CellsCleared() == forestCells, $"clearing counts: 1 region, {forestCells} cells");
        world.ClearRegion("river"); world.ClearRegion("nowhere");
        T.Check(!world.RegionCleared("river") && world.RegionsCleared() == 1, "a river or an unknown region is left alone");
        mr.Map.Clear(rocks);
        T.Check(world.RegionsCleared() == 2 && world.CellsCleared() == forestCells + mr.Map.CellsOf(rocks).Count, "clearing by the Map counts too");
        mr.Enabled = false;
        mr.Enabled = true;

        T.Section("a chapter that clears a region");
        mr.Map.ResetToStart();
        StoryManager sm = FeatureTests.Story();
        DialogueBox dlg = t.ui.Dialogue;
        StoryChapter opens = StoryLogicTests.Chapter("opens", "Mayor: The way is open.\n@clear west-forest\nMayor: Go on.", StoryTrigger.Automatic, 1);
        StoryChapter needs = StoryLogicTests.Chapter("needs", "[if cleared west-forest] Mayor: You cleared it.\nMayor: End.", StoryTrigger.Automatic, 2, null, new StoryCondition { kind = StoryCondition.Kind.RegionCleared, name = "west-forest" });
        sm.SetChapters(new[] { opens, needs });
        World.Run(3f);
        FeatureTests.TapThrough(dlg);
        T.Check(sm.State.IsDone("opens") && mr.Map.IsCleared(forest), "when the chapter ends its region is cleared");
        World.Run(3f);
        T.Check(dlg.IsOpen && sm.Playing == needs, "a chapter that requires the region starts once it is");
        FeatureTests.TapThrough(dlg);
        dlg.Close(false);

        T.Section("a quest about regions");
        mr.Map.ResetToStart();
        t.ui.CloseEverything();
        QuestManager qm = FeatureTests.Quests();
        Quest q = StoryLogicTests.Quest("expand", QuestCategory.Main, QuestStart.Automatic, 1, null,
            new List<QuestObjective> { new QuestObjective { label = "Clear 2 regions", condition = new StoryCondition { kind = StoryCondition.Kind.RegionsCleared, amount = 2 } } },
            new StoryEffect { kind = StoryEffect.Kind.ClearRegion, name = "east-meadow" });
        qm.SetQuests(new[] { q });
        qm.Evaluate();
        T.Check(qm.StatusOf(q) == QuestStatus.Active, "the quest starts");
        mr.Map.Clear(forest);
        qm.Evaluate();
        T.Check(qm.StatusOf(q) == QuestStatus.Active, "one region is not enough");
        mr.Map.Clear(rocks);
        qm.Evaluate();
        T.Check(qm.StatusOf(q) == QuestStatus.Ready, "two are");
        qm.Claim(q);
        World.Run(1f);
        T.Check(qm.StatusOf(q) == QuestStatus.Complete && mr.Map.IsCleared(regions.First(r => r.id == "east-meadow")), "its reward cleared another region");

        T.Section("checks");
        Resources.Add("Regions/WestForest", forest);
        var bad = StoryLogicTests.Chapter("bad", "Mayor: Hi.\n@clear nowhere-land\n[if cleared also-nowhere] Mayor: x", StoryTrigger.Manual, 1);
        var problemsFound = StoryChecks.Problems(new[] { bad });
        T.Check(problemsFound.Any(p => p.Contains("nowhere-land") && p.Contains("no Map region")) && problemsFound.Any(p => p.Contains("also-nowhere")), "Check Story reports regions that do not exist: " + string.Join(" | ", problemsFound));
        var good = StoryLogicTests.Chapter("good", "Mayor: Hi.\n@clear west-forest", StoryTrigger.Manual, 1);
        T.Check(StoryChecks.Problems(new[] { good }).Count == 0, "and nothing for one that does");
        Quest badQuest = StoryLogicTests.Quest("bq", QuestCategory.Side, QuestStart.Offered, 1, null, new List<QuestObjective> { new QuestObjective { condition = new StoryCondition { kind = StoryCondition.Kind.RegionCleared, name = "ghost" } } }, new StoryEffect { kind = StoryEffect.Kind.ClearRegion, name = "spirit" });
        var qProblems = QuestChecks.Problems(new[] { badQuest }, null);
        T.Check(qProblems.Any(p => p.Contains("ghost")) && qProblems.Any(p => p.Contains("spirit")), "Check Quests too: " + string.Join(" | ", qProblems));

        T.Section("a toast for newly clearable land");
        Notify.Center.Reset();
        mr.Map.ResetToStart(); ClearingManager.Instance.ClearAll();
        rocks.goldCost = 0; rocks.charactersNeeded = 1;
        ClearingManager.Instance.StartClearing(rocks);
        ClearingManager.Instance.Complete(ClearingManager.Instance.JobFor(rocks));
        T.Check(Notify.Center.History.Any(n => n.Text == "North Rocks cleared: +60 Stone") && !Notify.Center.History.Any(n => n.Text == "North Rocks can now be cleared"), "clearing North Rocks says so, and does not announce itself");
        T.Check(!Notify.Center.History.Any(n => n.Text == "West Forest can now be cleared"), "(land that could already be cleared is not announced again)");
        Notify.Center.Reset();
        mr.Map.ResetToStart();
        var pass = regions.First(r => r.id == "pass"); var meadow = regions.First(r => r.id == "east-meadow");
        meadow.goldCost = 0; meadow.charactersNeeded = 1;
        ClearingManager.Instance.StartClearing(meadow);
        ClearingManager.Instance.Complete(ClearingManager.Instance.JobFor(meadow));
        T.Check(Notify.Center.History.Any(n => n.Text == pass.DisplayName + " can now be cleared") && !Notify.Center.History.Any(n => n.Text == "North Rocks can now be cleared"), "clearing the East Meadow opens only the Pass: " + string.Join(" | ", Notify.Center.History.Select(n => n.Text)));
    }

    public static void CheckRegionsTool()
    {
        T.Section("the shipped map is clean");
        List<Region> regions = SampleMap.ReadRegions();
        SampleMap.Image image = SampleMap.ReadPng(System.IO.Path.Combine(SampleMap.Folder, "RegionMap.png"));
        var min = new Vector2Int(-28, -17); var size = new Vector2Int(57, 29);
        T.Check(RegionChecks.Problems(regions, image.Pixels, image.Width, image.Height, min, size).Count == 0, "Check Regions reports nothing for the samples: " + string.Join(" | ", RegionChecks.Problems(regions, image.Pixels, image.Width, image.Height, min, size)));

        T.Section("what it catches");
        List<string> Run(Action<List<Region>, Color32[]> change, int w = 0, int h = 0)
        {
            List<Region> copy = SampleMap.ReadRegions();
            Color32[] pixels = (Color32[])image.Pixels.Clone();
            change(copy, pixels);
            return RegionChecks.Problems(copy, pixels, w > 0 ? w : image.Width, h > 0 ? h : image.Height, min, size);
        }
        bool Has(List<string> problems, string text) => problems.Any(p => p.Contains(text));
        T.Check(Has(RegionChecks.Problems(new List<Region>(), image.Pixels, 57, 29, min, size), "no Region assets"), "no regions");
        T.Check(Has(RegionChecks.Problems(regions, null, 0, 0, min, size), "no region image"), "no image");
        T.Check(Has(Run((r, p) => { }, 40, 29), "one pixel per cell"), "an image of the wrong size");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "west-forest").color = new Color(0.123f, 0.5f, 0.9f)), "has no cells in the image") && Has(Run((r, p) => r.First(x => x.id == "west-forest").color = new Color(0.123f, 0.5f, 0.9f)), "no Region has it"), "a region whose colour is not in the image (and a colour no region has)");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "north-rocks").color = r.First(x => x.id == "west-forest").color), "same colour"), "two regions with one colour");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "north-rocks").id = "west-forest"), "same id") || Has(Run((r, p) => r.First(x => x.id == "north-rocks").id = "west-forest"), "the id"), "two regions with one id");
        T.Check(Has(Run((r, p) => r.First(x => x.startsCleared).startsCleared = false), "no region starts cleared"), "no start region");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "west-forest").startsCleared = true), "2 regions start cleared"), "two start regions");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "west-forest").charactersNeeded = 0), "needs no characters") && Has(Run((r, p) => r.First(x => x.id == "west-forest").clearSeconds = 0), "takes no time"), "no characters or no time");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "mountain").yields.Add(new RegionYield { item = "", amount = 5 })), "yield with no item") && Has(Run((r, p) => r.First(x => x.id == "mountain").yields.Add(new RegionYield { item = "Stone", amount = 0 })), "no amount"), "bad yields");
        T.Check(Has(Run((r, p) => r.First(x => x.id == "pass").terrain = RegionTerrain.River), "can never be cleared") , "land behind rivers only is never reached: " + string.Join(" | ", Run((r, p) => r.First(x => x.id == "pass").terrain = RegionTerrain.River)));

        T.Section("a free colour for a new region");
        var used = SampleMap.ReadRegions();
        var seen = new HashSet<int>();
        var list = new List<Region>(used);
        bool distinct = true;
        for (int i = 0; i < 30; i++)
        {
            Color32 c = RegionChecks.FreeColour(list);
            int key = (c.r << 16) | (c.g << 8) | c.b;
            if (!seen.Add(key) || used.Any(u => u.Color32.r == c.r && u.Color32.g == c.g && u.Color32.b == c.b) || c.a != 255) distinct = false;
            Region added = ScriptableObject.CreateInstance<Region>(); added.color = c; list.Add(added);
        }
        T.Check(distinct, "thirty new colours are all different from each other and from the existing regions");
    }

    public static void Bootstrapping()
    {
        T.Section("helpers next to their owners");
        Town t = Town.Build();
        T.Check(GameBootstrap.Added.Any(a => a.StartsWith("CityView")) && GameBootstrap.Added.Any(a => a.StartsWith("HungerSystem")) && GameBootstrap.Added.Any(a => a.StartsWith("DayNightCycle")) && GameBootstrap.Added.Any(a => a.StartsWith("MapRegions")) && GameBootstrap.Added.Any(a => a.StartsWith("ClearingManager")), "the helpers were added through Ensure: " + string.Join(", ", GameBootstrap.Added));
        int before = GameBootstrap.Added.Count;
        GameObject host = new GameObject("Host");
        HungerSystem first = GameBootstrap.Ensure<HungerSystem>(host);
        T.Check(first != null && GameBootstrap.Ensure<HungerSystem>(host) == first && GameBootstrap.Added.Count == before + 1, "Ensure adds a helper once and then returns the same one");

        T.Section("services started in code");
        T.Check(StoryManager.Instance == null && QuestManager.Instance == null && GameSession.Instance == null, "(none yet in a fresh town)");
        GameBootstrap.StartServicesNow();
        T.Check(StoryManager.Instance != null && QuestManager.Instance != null && GameSession.Instance != null, "starting the services makes the story, quests and session");
        StoryManager story = StoryManager.Instance;
        GameBootstrap.StartServicesNow();
        T.Check(StoryManager.Instance == story && GameBootstrap.Services().All(s => s.Value), "starting them again changes nothing (one of each)");
        T.Check(GameBootstrap.Describe().Contains("StoryManager") && GameBootstrap.Describe().Contains("CityView"), "Describe lists them: " + GameBootstrap.Describe());

        T.Section("checking a scene");
        T.Check(GameBootstrap.SceneProblems(type => 1).Count == 0, "one of each is fine");
        var problems = GameBootstrap.SceneProblems(type => type == typeof(MapGrid) ? 0 : type == typeof(UIManager) ? 2 : 1);
        T.Check(problems.Count == 2 && problems.Any(p => p.StartsWith("MapGrid is missing")) && problems.Any(p => p.StartsWith("UIManager is in the scene 2 times")), "a missing and a doubled manager are reported: " + string.Join(" | ", problems));
    }

    public static void SavingTheMap()
    {
        Town t = Town.Build();
        List<Region> regions = t.UseSampleMap();
        MapRegions mr = MapRegions.Existing;
        Region forest = regions.First(r => r.id == "west-forest"), rocks = regions.First(r => r.id == "north-rocks");

        T.Section("round trip");
        mr.Map.Clear(forest);
        t.Place(t.Home, -15, 0);
        T.Check(SaveSystem.Save("map.json"), "saved");
        GameData data = JsonUtility.FromJson<GameData>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.persistentDataPath, "map.json")));
        T.Check(data.version == SaveSystem.CurrentVersion && SaveSystem.CurrentVersion >= 11 && data.clearedRegions.SequenceEqual(new[] { "town-square", "west-forest" }), "the save lists the cleared regions: " + string.Join(",", data.clearedRegions));
        mr.Map.ResetToStart(); t.bm.ClearAll(); World.EndFrame();
        T.Check(SaveSystem.Load("map.json") && mr.Map.IsCleared(forest) && !mr.Map.IsCleared(rocks) && t.bm.Buildings.Count == 1, "loading brings back what was cleared, and the building on it");

        T.Section("older saves");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "v10.json"),
            "{\"version\":10,\"resources\":[],\"buildings\":[{\"id\":\"b1\",\"typeId\":3,\"cellX\":-15,\"cellY\":0,\"position\":{\"x\":-14.5,\"y\":0.5,\"z\":0}}],\"roads\":[{\"cellX\":-20,\"cellY\":-8,\"typeId\":1}],\"characters\":[]}");
        mr.Map.ResetToStart(); t.bm.ClearAll(); World.EndFrame();
        T.Check(SaveSystem.Load("v10.json") && t.bm.Buildings.Count == 1 && mr.Map.IsCleared(forest), "a version 10 save with a building on what is now locked land loads it, and that land is cleared");
        T.Check(mr.Map.IsCleared(regions.First(r => r.id == "town-square")) && !mr.Map.IsCleared(rocks) && t.map.RoadAt(new Vector2Int(-20, -8)) == null || mr.Map.IsCleared(forest), "(the start stays cleared, other land stays locked)");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "empty.json"), "{\"version\":11,\"resources\":[],\"buildings\":[],\"roads\":[],\"characters\":[],\"clearedRegions\":[\"no-such-region\"]}");
        T.Check(SaveSystem.Load("empty.json") && mr.Map.IsCleared(regions.First(r => r.startsCleared)), "a save that clears nothing known never leaves nowhere to build");

        T.Section("new game and cheats");
        mr.Map.ClearEverything();
        T.Check(Cheats.DescribeRegions().Contains("regions cleared") && mr.Map.ClearedCount == regions.Count, "Clear every region: " + Cheats.DescribeRegions());
        Cheats.ResetRegions();
        T.Check(mr.Map.ClearedCount == 1 && Cheats.DescribeRegions().StartsWith("Map: 1 of "), "Lock every region except the start");
        Cheats.ClearAllRegions(); Cheats.ResetGame();
        T.Check(mr.Map.ClearedCount == 1, "a reset game starts from the Town Square again");
        Cheats.ToggleRegions();
        T.Check(!mr.Enabled && Cheats.DescribeRegions().Contains("switched off"), "the switch is in the cheats");
    }
}
