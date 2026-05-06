using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RiftHunter.EditorTools
{
    /// <summary>
    /// Удаляет «Missing (Mono Script)» из активной сцены (например после удаления HealthStripGui.cs).
    /// </summary>
    public static class RiftHunterCleanupMissingScripts
    {
        [MenuItem("Window/Rift Hunter/Remove Missing Scripts In Open Scenes", priority = 98)]
        [MenuItem("Tools/Rift Hunter/Remove Missing Scripts In Open Scenes", priority = 98)]
        private static void RemoveMissingInOpenScenes()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Rift Hunter", "Выйди из Play Mode и повтори.", "OK");
                return;
            }

            int total = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    total += RemoveRecursive(root);
                }

                EditorSceneManager.MarkSceneDirty(scene);
            }
            Debug.Log($"[Rift Hunter] Removed missing script slots: {total}. Сохрани сцену (Ctrl+S).");
            EditorUtility.DisplayDialog(
                "Rift Hunter",
                $"Удалено слотов missing script: {total}\nСохрани сцену Ctrl+S.",
                "OK");
        }

        private static int RemoveRecursive(GameObject go)
        {
            int removed = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (removed > 0)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            }

            Transform transform = go.transform;
            for (int i = 0; i < transform.childCount; i++)
            {
                removed += RemoveRecursive(transform.GetChild(i).gameObject);
            }

            return removed;
        }
    }
}
