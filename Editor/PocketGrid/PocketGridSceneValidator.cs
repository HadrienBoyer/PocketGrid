#if UNITY_EDITOR
using System.IO;
using System.Linq;
using PocketGrid.Data;
using PocketGrid.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Automatic scene verifier & self-healer for PocketGrid scenes.
    /// Ensures every GameManager (2D, 3D, Puzzle, Custom) always has:
    /// 1) Shared Runtime State populated (PlayerData, Coins, Health, Keys, ActiveHotspots)
    /// 2) Valid PocketGrid.Runtime components attached (AudioPoolPlayer, FeedbackPoolPlayer,
    ///    PocketGridFeedbackPresenter, PocketGridHud) with zero Missing MonoScript entries.
    /// Runs automatically on scene open, before Play Mode, and via Tools > PocketGrid > Verify & Repair Current Scene.
    /// </summary>
    [InitializeOnLoad]
    public static class PocketGridSceneValidator
    {
        static PocketGridSceneValidator()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Tools/PocketGrid/Verify & Repair Current Scene", false, 38)]
        public static void VerifyActiveSceneFromMenu()
        {
            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid())
            {
                EditorUtility.DisplayDialog("PocketGrid Validator", "No active scene is currently open.", "OK");
                return;
            }

            int fixes = VerifyAndRepairScene(active, saveIfModified: false);
            if (fixes > 0)
            {
                EditorUtility.DisplayDialog(
                    "PocketGrid Scene Repaired",
                    $"Verified '{active.name}' and repaired {fixes} issue(s) (Shared Runtime State / PocketGrid.Runtime components).\n\nDon't forget to Save Scene (Ctrl+S / Cmd+S)!",
                    "Awesome!");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "PocketGrid Scene Healthy",
                    $"Scene '{active.name}' is 100% healthy! Shared Runtime State (Coins, Health, Keys) and all PocketGrid.Runtime components are properly attached.",
                    "OK");
            }
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            VerifyAndRepairScene(scene, saveIfModified: false);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.IsValid())
                    VerifyAndRepairScene(active, saveIfModified: false);
            }
        }

        /// <summary>
        /// Verifies every GameManager in the given scene, removes any broken Missing Script entries,
        /// ensures all PocketGrid.Runtime components (PocketGridHud, PocketGridFeedbackPresenter,
        /// AudioPoolPlayer, FeedbackPoolPlayer) are present & wired, and populates Shared Runtime State.
        /// </summary>
        public static int VerifyAndRepairScene(Scene scene, bool saveIfModified = false)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;

            int fixCount = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameManager[] managers = roots[r].GetComponentsInChildren<GameManager>(true);
                for (int m = 0; m < managers.Length; m++)
                {
                    fixCount += VerifyAndRepairGameManager(managers[m]);
                }
            }

            if (fixCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (saveIfModified && !string.IsNullOrEmpty(scene.path))
                {
                    EditorSceneManager.SaveScene(scene);
                }
                Debug.Log($"[PocketGrid] Auto-verified scene '{scene.name}': repaired {fixCount} reference/component item(s) on GameManager.");
            }

            return fixCount;
        }

        public static int VerifyAndRepairGameManager(GameManager gm)
        {
            if (gm == null) return 0;
            int fixes = 0;
            GameObject gmGo = gm.gameObject;

            // 1. Remove any broken Missing (Mono Script) components (e.g. stale PocketGridHud GUID)
            int missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gmGo);
            if (missingCount > 0)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(gmGo);
                fixes += missingCount;
                Debug.LogWarning($"[PocketGrid] Removed {missingCount} Missing MonoScript component(s) from '{gmGo.name}' and re-attaching valid PocketGrid.Runtime scripts.");
            }

            // 2. Ensure Shared Runtime State (PlayerData, Coins, Health, Keys) are populated
            if (EnsureSharedRuntimeState(gm))
            {
                fixes++;
            }

            // 3. Ensure AudioPoolPlayer is attached & wired
            var audioPool = gmGo.GetComponent<AudioPoolPlayer>();
            if (audioPool == null)
            {
                audioPool = gmGo.AddComponent<AudioPoolPlayer>();
                fixes++;
            }
            if (gm.AudioChannel != null)
            {
                audioPool.SetChannel(gm.AudioChannel);
                EditorUtility.SetDirty(audioPool);
            }

            // 4. Ensure FeedbackPoolPlayer is attached & wired
            var feedbackPool = gmGo.GetComponent<FeedbackPoolPlayer>();
            if (feedbackPool == null)
            {
                feedbackPool = gmGo.AddComponent<FeedbackPoolPlayer>();
                fixes++;
            }
            if (gm.FeedbackChannel != null || gm.AudioChannel != null)
            {
                feedbackPool.SetChannels(gm.FeedbackChannel, gm.AudioChannel);
                EditorUtility.SetDirty(feedbackPool);
            }

            // 5. Ensure PocketGridFeedbackPresenter (PocketGrid.Runtime) is attached & wired
            var presenter = gmGo.GetComponent<PocketGridFeedbackPresenter>();
            if (presenter == null)
            {
                presenter = gmGo.AddComponent<PocketGridFeedbackPresenter>();
                fixes++;
            }
            if (gm.FeedbackChannel != null)
            {
                presenter.SetChannel(gm.FeedbackChannel);
                EditorUtility.SetDirty(presenter);
            }

            // 6. Ensure PocketGridHud (PocketGrid.Runtime) is attached & wired
            var hud = gmGo.GetComponent<PocketGridHud>();
            if (hud == null)
            {
                hud = gmGo.AddComponent<PocketGridHud>();
                fixes++;
            }

            bool isPuzzle = gm.Database != null && gm.Database.cartridgeMode == CartridgeMode.Puzzle2D;
            hud.ConfigureReferences(
                gm,
                gm.CoinsVariable,
                gm.HealthVariable,
                gm.KeysVariable,
                gm.EventChannel,
                isPuzzle);
            EditorUtility.SetDirty(hud);

            if (fixes > 0)
            {
                EditorUtility.SetDirty(gm);
                EditorUtility.SetDirty(gmGo);
            }

            return fixes;
        }

        private static bool EnsureSharedRuntimeState(GameManager gm)
        {
            bool changed = gm.SyncSharedRuntimeState();

            var so = new SerializedObject(gm);
            var playerDataProp = so.FindProperty("playerData");
            var coinsProp = so.FindProperty("coins");
            var healthProp = so.FindProperty("health");
            var keysProp = so.FindProperty("keys");

            PlayerData pd = playerDataProp?.objectReferenceValue as PlayerData;
            string searchFolder = null;
            if (pd != null)
            {
                searchFolder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(pd))?.Replace("\\", "/");
            }
            else if (gm.Database != null)
            {
                searchFolder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(gm.Database))?.Replace("\\", "/");
            }

            // If PlayerData exists, fill any missing fields on PlayerData itself first
            if (pd != null)
            {
                bool pdChanged = false;
                if (pd.coins == null)
                {
                    pd.coins = FindVariable<IntVariable>(searchFolder, "Coin");
                    if (pd.coins != null) pdChanged = true;
                }
                if (pd.health == null)
                {
                    pd.health = FindVariable<IntVariable>(searchFolder, "HP", "Health");
                    if (pd.health != null) pdChanged = true;
                }
                if (pd.keys == null)
                {
                    pd.keys = FindVariable<StringSetVariable>(searchFolder, "Key");
                    if (pd.keys != null) pdChanged = true;
                }
                if (pdChanged)
                {
                    EditorUtility.SetDirty(pd);
                    changed = true;
                }
            }

            // Populate GameManager's Shared Runtime State serialized slots directly
            if (coinsProp != null && coinsProp.objectReferenceValue == null)
            {
                IntVariable c = pd != null && pd.coins != null ? pd.coins : FindVariable<IntVariable>(searchFolder, "Coin");
                if (c != null) { coinsProp.objectReferenceValue = c; changed = true; }
            }
            if (healthProp != null && healthProp.objectReferenceValue == null)
            {
                IntVariable h = pd != null && pd.health != null ? pd.health : FindVariable<IntVariable>(searchFolder, "HP", "Health");
                if (h != null) { healthProp.objectReferenceValue = h; changed = true; }
            }
            if (keysProp != null && keysProp.objectReferenceValue == null)
            {
                StringSetVariable k = pd != null && pd.keys != null ? pd.keys : FindVariable<StringSetVariable>(searchFolder, "Key");
                if (k != null) { keysProp.objectReferenceValue = k; changed = true; }
            }

            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return changed;
        }

        private static T FindVariable<T>(string preferredFolder, params string[] nameHints) where T : ScriptableObject
        {
            string[] folders = !string.IsNullOrEmpty(preferredFolder) && AssetDatabase.IsValidFolder(preferredFolder)
                ? new[] { preferredFolder }
                : null;

            string[] guids = folders != null
                ? AssetDatabase.FindAssets($"t:{typeof(T).Name}", folders)
                : AssetDatabase.FindAssets($"t:{typeof(T).Name}");

            if (guids.Length == 0 && folders != null)
                guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");

            var assets = guids
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null)
                .ToList();

            foreach (string hint in nameHints)
            {
                var match = assets.FirstOrDefault(a => a.name.IndexOf(hint, System.StringComparison.OrdinalIgnoreCase) >= 0);
                if (match != null) return match;
            }

            return assets.FirstOrDefault();
        }
    }
}
#endif
