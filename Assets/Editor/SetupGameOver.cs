using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Put this file in Assets/Editor. Open Main Scene, then click Tools > Setup Game Over.
public static class SetupGameOver
{
    [MenuItem("Tools/Setup Game Over")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Stop Play mode first."); return; }

        // 1. GameManager and its slots
        GameManager gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm == null) gm = new GameObject("GameManager").AddComponent<GameManager>();

        gm.player = Object.FindFirstObjectByType<PlayerMovement>();
        gm.startPanel = Find("Start Panel");
        gm.gameOverPanel = Find("GameOver Panel");
        gm.scoreValueText = Text("Score Value");
        gm.bestScoreValueText = Text("Best Score Value");
        EditorUtility.SetDirty(gm);

        // 2. Turn off the fox test settings
        FoxChase fox = Object.FindFirstObjectByType<FoxChase>();
        if (fox != null)
        {
            fox.testKey = false;
            fox.startChasing = false;
            EditorUtility.SetDirty(fox);
        }

        // 3. Buttons
        Connect("Play Button", gm, gm.StartGame, false);
        Connect("Try again", gm, gm.Restart, false);
        Connect("Exit Button", gm, gm.QuitGame, false);
        Connect("Restart button", gm, gm.Restart, true);   // true = remove old actions

        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        EditorSceneManager.SaveScene(gm.gameObject.scene);
        Debug.Log("Setup Game Over finished. Check above for any warnings.");
    }

    // finds an object by name, even if it is hidden
    static GameObject Find(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.Trim() == name) return t.gameObject;

        Debug.LogWarning("Not found: " + name);
        return null;
    }

    static TMP_Text Text(string name)
    {
        GameObject g = Find(name);
        return g != null ? g.GetComponentInChildren<TMP_Text>(true) : null;
    }

    static void Connect(string name, GameManager gm, UnityAction action, bool clearOld)
    {
        GameObject g = Find(name);
        if (g == null) return;

        Button b = g.GetComponentInParent<Button>(true);
        if (b == null) b = g.GetComponentInChildren<Button>(true);
        if (b == null) b = g.AddComponent<Button>();

        // avoid adding the same action twice
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            if (clearOld || b.onClick.GetPersistentTarget(i) == gm)
                UnityEventTools.RemovePersistentListener(b.onClick, i);

        UnityEventTools.AddPersistentListener(b.onClick, action);
        EditorUtility.SetDirty(b);
    }
}