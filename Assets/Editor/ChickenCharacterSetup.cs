using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public class ChickenCharacterSetup : AssetPostprocessor
{
    private const string GlbAssetPath = "Assets/Models/Chicken/chickensoft_mascot.glb";
    private const string MainScenePath = "Assets/Scenes/Main Scene.unity";
    private const string ControllerAssetPath = "Assets/Models/Chicken/ChickenAnimatorController.controller";
    private const string ModelChildName = "ChickenModel";

    static ChickenCharacterSetup()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        foreach (string path in importedAssets)
        {
            if (path == GlbAssetPath)
            {
                EditorApplication.delayCall += TryAutoSetup;
                break;
            }
        }
    }

    static void TryAutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
            return;

        GameObject chickenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlbAssetPath);
        if (chickenPrefab == null)
            return; // glTFast is still installing or importing the GLB

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded)
            return;

        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
        if (player == null)
            return;

        // Already set up — do not overwrite user tweaks
        if (player.transform.Find(ModelChildName) != null)
            return;

        SetupPlayerInScene(player, chickenPrefab, activeScene, replaceExisting: false);
    }

    [MenuItem("Chicken Run/Setup Chicken Character")]
    public static void SetupChickenCharacterMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Chicken Run", "Please exit Play Mode before running setup.", "OK");
            return;
        }

        GameObject chickenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlbAssetPath);
        if (chickenPrefab == null)
        {
            EditorUtility.DisplayDialog(
                "Chicken Model Not Ready",
                $"Could not load {GlbAssetPath} as a 3D prefab yet.\n\n" +
                "Make sure the glTFast package (com.unity.cloud.gltfast) has finished installing in Package Manager, then try again.",
                "OK"
            );
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null && System.IO.File.Exists(MainScenePath))
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                activeScene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                player = Object.FindFirstObjectByType<PlayerMovement>();
            }
        }

        if (player == null)
        {
            EditorUtility.DisplayDialog(
                "Player Not Found",
                "Could not find a GameObject with PlayerMovement in the active scene.",
                "OK"
            );
            return;
        }

        SetupPlayerInScene(player, chickenPrefab, activeScene, replaceExisting: true);
    }

    static void SetupPlayerInScene(PlayerMovement player, GameObject chickenPrefab, Scene scene, bool replaceExisting)
    {
        Transform existing = player.transform.Find(ModelChildName);
        if (existing != null)
        {
            if (!replaceExisting)
                return;

            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        // Hide placeholder capsule mesh while keeping CapsuleCollider and PlayerMovement intact
        MeshRenderer capsuleRenderer = player.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null)
        {
            Undo.RecordObject(capsuleRenderer, "Disable placeholder capsule MeshRenderer");
            capsuleRenderer.enabled = false;
        }

        // Instantiate chicken GLB prefab as child of Player
        GameObject chickenInstance = (GameObject)PrefabUtility.InstantiatePrefab(chickenPrefab, player.transform);
        if (chickenInstance == null)
        {
            Debug.LogError($"[ChickenCharacterSetup] Failed to instantiate prefab at {GlbAssetPath}");
            return;
        }

        Undo.RegisterCreatedObjectUndo(chickenInstance, "Instantiate ChickenModel");
        chickenInstance.name = ModelChildName;

        // Place chicken feet flush with ground (Y = 0) while matching Player's scale
        float scaleY = Mathf.Max(0.001f, player.transform.lossyScale.y);
        float feetOffsetY = -player.transform.position.y / scaleY;
        chickenInstance.transform.localPosition = new Vector3(0f, feetOffsetY, 0f);
        chickenInstance.transform.localRotation = Quaternion.identity;
        chickenInstance.transform.localScale = Vector3.one;

        // Prevent SkinnedMeshRenderer culling artifacts during jumps
        foreach (SkinnedMeshRenderer smr in chickenInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(smr);
        }

        // Wire up animations from the GLB (supports both glTFast Legacy Animation and Mecanim)
        WireAnimations(chickenInstance);

        // Attach and wire ChickenAnimator on Player
        ChickenAnimator chickenAnimator = player.GetComponent<ChickenAnimator>();
        if (chickenAnimator == null)
            chickenAnimator = Undo.AddComponent<ChickenAnimator>(player.gameObject);

        chickenAnimator.modelRoot = chickenInstance.transform;
        EditorUtility.SetDirty(chickenAnimator);
        EditorUtility.SetDirty(player.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path))
        {
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[ChickenCharacterSetup] Chicken character imported and attached to Player! Press Play to test.");
    }

    static void WireAnimations(GameObject chickenInstance)
    {
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(GlbAssetPath);
        List<AnimationClip> legacyClips = new List<AnimationClip>();
        List<AnimationClip> mecanimClips = new List<AnimationClip>();

        foreach (Object obj in subAssets)
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                if (clip.legacy)
                    legacyClips.Add(clip);
                else
                    mecanimClips.Add(clip);
            }
        }

        if (legacyClips.Count > 0)
        {
            Animation anim = chickenInstance.GetComponentInChildren<Animation>(true);
            if (anim == null)
                anim = chickenInstance.AddComponent<Animation>();

            AnimationClip runClip = null;
            foreach (AnimationClip clip in legacyClips)
            {
                if (anim.GetClip(clip.name) == null)
                    anim.AddClip(clip, clip.name);

                if (clip.name == "run")
                    runClip = clip;
            }

            if (runClip != null)
                anim.clip = runClip;

            anim.playAutomatically = true;
            EditorUtility.SetDirty(anim);
            PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
        }
        else if (mecanimClips.Count > 0)
        {
            Animator animator = chickenInstance.GetComponentInChildren<Animator>(true);
            if (animator == null)
                animator = chickenInstance.AddComponent<Animator>();

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerAssetPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerAssetPath);
            }

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;
            AnimatorState defaultState = null;

            foreach (AnimationClip clip in mecanimClips)
            {
                AnimatorState existingState = FindState(rootSm, clip.name);
                if (existingState == null)
                {
                    existingState = rootSm.AddState(clip.name);
                    existingState.motion = clip;
                }

                if (clip.name == "run")
                    defaultState = existingState;
            }

            if (defaultState != null)
                rootSm.defaultState = defaultState;

            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(animator);
            AssetDatabase.SaveAssets();
        }
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state != null && child.state.name == name)
                return child.state;
        }
        return null;
    }
}
