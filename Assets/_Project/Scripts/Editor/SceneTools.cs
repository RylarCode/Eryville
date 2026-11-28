using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Eryville > Check Scene: looks at the open scene and reports a game manager that is missing or there twice (the list is GameBootstrap.SceneManagers).
public static class SceneTools
{
    [MenuItem("Eryville/Check Scene")]
    private static void CheckScene()
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (scene != "GameScene")
        {
            Debug.LogWarning($"Check Scene looks at the game's managers, which live in GameScene; the open scene is \"{scene}\". Open GameScene and run it again.");
            return;
        }

        List<string> problems = GameBootstrap.SceneProblems(type => Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        if (problems.Count == 0)
        {
            Debug.Log($"Scene: all {GameBootstrap.SceneManagers.Length} managers are there exactly once. (The story, quests, save session and the helpers next to the managers start by themselves: see GameBootstrap.)");
            return;
        }
        Debug.LogWarning($"Scene: {problems.Count} things to look at:\n- " + string.Join("\n- ", problems));
    }
}
