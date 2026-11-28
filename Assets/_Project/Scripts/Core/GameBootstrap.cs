using System;
using System.Collections.Generic;
using UnityEngine;

// The ONE place that says how the game's managers come to exist. There are exactly three ways, and each has a rule:
//
//   1. IN THE SCENE (GameScene, on the "GameManager" object and a few others). For managers that need Inspector data or references to scene
//      objects: the list of buildings, the grid, the camera. You can see and edit them. List: SceneManagers below.
//   2. STARTED HERE, IN CODE, once when the game starts, and kept across scenes (DontDestroyOnLoad). For services that need nothing from a
//      scene and must outlive scene changes: the story, the quests, the save session, the performance overlay. List: StartServices below.
//   3. ADDED NEXT TO THEIR OWNER with GameBootstrap.Ensure<T>(gameObject). For small helpers that only make sense beside one manager (the
//      day/night light beside the clock, hunger beside the characters). Every one of them goes through Ensure, so searching for "Ensure<"
//      finds them all, and Describe() shows what exists.
//
// Eryville > Check Scene tells you if a scene manager is missing or doubled. Rules, tests and the full list: docs/PROJECT_TOUR.md.
public static class GameBootstrap
{
    // Managers that must be in GameScene, exactly once each (Check Scene and a test read this list)
    public static readonly Type[] SceneManagers =
    {
        typeof(GameManager), typeof(BuildingPlacer), typeof(BuildingManager), typeof(ResourceManager), typeof(CharacterManager), typeof(GameClock),
        typeof(MapGrid), typeof(PathService), typeof(RoadManager), typeof(RoadPlacer), typeof(MoodSystem), typeof(WageSystem), typeof(GachaSystem),
        typeof(InputManager), typeof(UIManager), typeof(CameraController),
    };

    // What got added next to its owner (name -> the object it was added to), in the order it happened. For Describe and the tests.
    private static readonly List<string> added = new List<string>();
    public static IReadOnlyList<string> Added => added;

    // Gives the host the helper component if it does not have it yet, and returns it. The way to add a helper next to its owner.
    public static T Ensure<T>(GameObject host) where T : Component
    {
        T found = host.GetComponent<T>();
        if (found != null) return found;
        found = host.AddComponent<T>();
        added.Add($"{typeof(T).Name} on {host.name}");
        return found;
    }

    // Starts the services that live for the whole run. Called by Unity once, after the first scene has loaded (whichever scene you press Play in).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartServices()
    {
        StartServicesNow();
    }

    public static void StartServicesNow()
    {
        StoryManager.EnsureExists();   // chapters, story values, the dialogue's source
        QuestManager.EnsureExists();   // quests and their rewards
        GameSession.EnsureExists();    // loading and saving around the app's life, time away
        PerfOverlay.EnsureExists();    // the frame-time counter (editor and Development builds only)
    }

    // The services above, as (name, is it running now)
    public static List<KeyValuePair<string, bool>> Services()
    {
        return new List<KeyValuePair<string, bool>>
        {
            new KeyValuePair<string, bool>("StoryManager", StoryManager.Instance != null),
            new KeyValuePair<string, bool>("QuestManager", QuestManager.Instance != null),
            new KeyValuePair<string, bool>("GameSession", GameSession.Instance != null),
        };
    }

    // What is wrong with a scene's managers: each of SceneManagers must exist exactly once. count(type) says how many of a type the scene has.
    public static List<string> SceneProblems(Func<Type, int> count)
    {
        List<string> problems = new List<string>();
        foreach (Type type in SceneManagers)
        {
            int n = count(type);
            if (n == 0) problems.Add($"{type.Name} is missing from the scene: the game needs exactly one (add it to the GameManager object).");
            else if (n > 1) problems.Add($"{type.Name} is in the scene {n} times: the game needs exactly one, the extra ones stop themselves and can hide mistakes.");
        }
        return problems;
    }

    // One line per thing for the Cheats menu: what the code-started services and the helpers added next to owners are
    public static string Describe()
    {
        List<string> parts = new List<string>();
        foreach (KeyValuePair<string, bool> service in Services()) parts.Add(service.Key + (service.Value ? "" : " (not running)"));
        return "Started in code: " + string.Join(", ", parts) + ". Added next to owners: " + (added.Count == 0 ? "none yet" : string.Join(", ", added));
    }
}
