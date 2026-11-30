using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// The project's own files, read as text: the story scripts in the samples read cleanly, and the server knows every quest that pays letters
public static class ProjectFileTests
{
    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../.."));

    private static string Unescape(string yaml) => Regex.Replace(yaml, @"\\(.)", m => m.Groups[1].Value == "n" ? "\n" : m.Groups[1].Value);

    public static void Run()
    {
        string story = Path.Combine(Root, "Assets/_Project/Resources/Story");
        T.Section("story chapters");
        T.Check(Directory.Exists(story), "found the story folder: " + story);
        foreach (string file in Directory.GetFiles(story, "*.asset"))
        {
            Match m = Regex.Match(File.ReadAllText(file), "(?m)^  script: \"(.*)\"$");
            List<string> problems = new List<string>();
            var beats = StoryScript.Parse(m.Success ? Unescape(m.Groups[1].Value) : "", problems);
            T.Check(m.Success && beats.Count >= 3 && problems.Count == 0, Path.GetFileName(file) + " reads cleanly (" + beats.Count + " lines" + (problems.Count > 0 ? ": " + string.Join("; ", problems) : "") + ")");
        }

        T.Section("GameScene has every manager exactly once");
        var scriptNames = new Dictionary<string, string>();
        foreach (string meta in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Scripts"), "*.cs.meta", SearchOption.AllDirectories))
            scriptNames[Regex.Match(File.ReadAllText(meta), @"guid: ([0-9a-f]{32})").Groups[1].Value] = Path.GetFileName(meta).Replace(".cs.meta", "");
        string sceneText = File.ReadAllText(Path.Combine(Root, "Assets/_Project/Scenes/GameScene.unity"));
        var onScene = new Dictionary<string, int>();
        foreach (Match m in Regex.Matches(sceneText, @"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32})"))
            if (scriptNames.TryGetValue(m.Groups[1].Value, out string scriptName)) onScene[scriptName] = onScene.TryGetValue(scriptName, out int c) ? c + 1 : 1;
        List<string> sceneProblems = GameBootstrap.SceneProblems(type => onScene.TryGetValue(type.Name, out int n) ? n : 0);
        T.Check(sceneProblems.Count == 0, "the scene file has each manager once" + (sceneProblems.Count > 0 ? ": " + string.Join(" | ", sceneProblems) : ""));
        T.Check(!onScene.ContainsKey("StoryManager") && !onScene.ContainsKey("QuestManager") && !onScene.ContainsKey("GameSession"), "the code-started services are not also in the scene (that would make two)");

        T.Section("every building and character has its own picture (or a name box)");
        foreach (var kind in new[] { ("Buildings", "buildingName"), ("Characters", "displayName") })
        {
            var owners = new Dictionary<string, List<string>>();
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/ScriptableObjects/" + kind.Item1), "*.asset"))
            {
                string text = File.ReadAllText(file);
                string who = Regex.Match(text, @"(?m)^  " + kind.Item2 + @": (.+)$").Groups[1].Value.Trim();
                Match sprite = Regex.Match(text, @"(?m)^  sprite: \{fileID: (-?\d+), guid: ([0-9a-f]{32})");
                if (!sprite.Success) continue;
                string key = sprite.Groups[2].Value + ":" + sprite.Groups[1].Value;
                if (!owners.ContainsKey(key)) owners[key] = new List<string>();
                owners[key].Add(who);
            }
            var shared = owners.Where(o => o.Value.Count > 1).Select(o => string.Join(" + ", o.Value)).ToList();
            T.Check(shared.Count == 0, kind.Item1 + " do not borrow each other's pictures" + (shared.Count > 0 ? ": " + string.Join("; ", shared) : ""));
        }
        foreach (string png in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Art/Sprites/Placeholders"), "*.png", SearchOption.AllDirectories))
            T.Check(File.Exists(png + ".meta") && Regex.IsMatch(File.ReadAllText(png + ".meta"), @"(?m)^guid: [0-9a-f]{32}$"), "the name box " + Path.GetFileName(png) + " has its import file");

        T.Section("Stone");
        string stoneAsset = File.ReadAllText(Path.Combine(Root, "Assets/_Project/Resources/Items/Stone.asset"));
        string stoneGuid = Regex.Match(File.ReadAllText(Path.Combine(Root, "Assets/_Project/Resources/Items/Stone.asset.meta")), @"guid: ([0-9a-f]{32})").Groups[1].Value;
        float stoneCapacity = float.Parse(Regex.Match(stoneAsset, @"(?m)^  capacity: (\d+)").Groups[1].Value);
        T.Check(Regex.IsMatch(stoneAsset, @"(?m)^  itemName: Stone$") && Regex.IsMatch(stoneAsset, @"(?m)^  category: 1$") && stoneGuid.Length == 32, "Stone is a Material item with its own id");
        var allGuids = Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Resources/Items"), "*.meta").Select(f => Regex.Match(File.ReadAllText(f), @"guid: ([0-9a-f]{32})").Groups[1].Value).ToList();
        T.Check(allGuids.Count(g => g == stoneGuid) == 1, "no other item shares its id");
        int biggest = 0;
        foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Resources/Regions"), "*.asset"))
        {
            Match y = Regex.Match(File.ReadAllText(file), @"- item: Stone\r?\n    amount: (\d+)");
            if (y.Success) biggest = Math.Max(biggest, int.Parse(y.Groups[1].Value));
        }
        T.Check(biggest > 0 && biggest <= stoneCapacity, $"the most a region gives ({biggest}) fits in the stock limit ({stoneCapacity})");
        string granary = File.ReadAllText(Path.Combine(Root, "Assets/_Project/ScriptableObjects/Buildings/Granary.asset"));
        T.Check(Regex.IsMatch(granary, @"extraCosts:\r?\n  - item: \{fileID: 11400000, guid: " + stoneGuid + @", type: 2\}\r?\n    amount: \d+"), "the Granary costs Stone (its reference points at the Stone asset)");

        T.Section("quests that pay letters are listed on the server");
        string config = File.ReadAllText(Path.Combine(Root, "firebase/functions/src/config.ts"));
        foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Resources/Quests"), "*.asset"))
        {
            string text = File.ReadAllText(file);
            string id = Regex.Match(text, "(?m)^  id: (.+)$").Groups[1].Value.Trim();
            Match letters = Regex.Match(text, @"name: Letters\r?\n    amount: (\d+)");
            bool listed = !letters.Success || Regex.IsMatch(config, "\"" + Regex.Escape(id) + "\"\\s*:\\s*\\{\\s*letters:\\s*" + letters.Groups[1].Value + "\\s*\\}");
            T.Check(id.Length > 0 && listed, Path.GetFileName(file) + (letters.Success ? " pays " + letters.Groups[1].Value + " letters and config.ts lists it" : " pays no letters"));
        }

        T.Section("pullable characters are listed on the server");
        foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/ScriptableObjects/Characters"), "*.asset"))
        {
            string text = File.ReadAllText(file);
            string typeId = Regex.Match(text, @"(?m)^  typeId: (\d+)").Groups[1].Value;
            string name = Regex.Match(text, @"(?m)^  displayName: (.+)$").Groups[1].Value.Trim();
            T.Check(Regex.IsMatch(config, @"typeId: " + typeId + @"\b"), name + " (typeId " + typeId + ") is in the server's pool");
        }
    }
}
