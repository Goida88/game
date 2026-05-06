using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RiftHunter.EditorTools
{
    /// <summary>
    /// Восстанавливает ссылки Renderer → Pipeline (пустой Renderer List → чёрный экран / NullRef в CreatePipeline).
    /// </summary>
    public static class RiftHunterUrPipelineRepair
    {
        private const string RendererPathPrimary = "Assets/Settings/RiftHunter_Renderer.asset";
        private const string RendererPathRebuild = "Assets/Settings/RiftHunter_URP_Renderer.asset";
        private const string PipelinePath = "Assets/Settings/RiftHunter_URP.asset";

        [MenuItem("Window/Rift Hunter/Repair URP Pipeline references", priority = 2)]
        [MenuItem("Tools/Rift Hunter/Repair URP Pipeline (black screen / NullRef)", priority = 2)]
        public static void RepairPipelineReferences()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Выйди из Play Mode (нажми Play, чтобы он перестал быть синим), затем запусти Repair снова.",
                    "OK");
                return;
            }

            UniversalRendererData rendererData =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPathPrimary)
                ?? AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPathRebuild);
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);

            if (rendererData == null)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Не найден Renderer Data ни здесь:\n• " + RendererPathPrimary + "\n• " + RendererPathRebuild +
                    "\n\nЗапусти: Window → Rift Hunter → Rebuild URP assets.",
                    "OK");
                return;
            }

            if (pipeline == null)
            {
                EditorUtility.DisplayDialog("Rift Hunter", "Не найден Pipeline:\n" + PipelinePath, "OK");
                return;
            }

            ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);

            SerializedObject pipelineObject = new SerializedObject(pipeline);

            SerializedProperty legacyRenderer = pipelineObject.FindProperty("m_RendererData");
            if (legacyRenderer != null)
            {
                legacyRenderer.objectReferenceValue = rendererData;
            }

            SerializedProperty rendererList = pipelineObject.FindProperty("m_RendererDataList");
            if (rendererList != null && rendererList.isArray)
            {
                rendererList.arraySize = 1;
                rendererList.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
            }

            SerializedProperty defaultIndex = pipelineObject.FindProperty("m_DefaultRendererIndex");
            if (defaultIndex != null)
            {
                defaultIndex.intValue = 0;
            }

            pipelineObject.ApplyModifiedPropertiesWithoutUndo();

            ResourceReloader.ReloadAllNullIn(pipeline, UniversalRenderPipelineAsset.packagePath);

            GraphicsSettings.renderPipelineAsset = pipeline;

            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Rift Hunter",
                "Готово: в RiftHunter_URP в слот «List» снова стоит RiftHunter_Renderer, пайплайн назначен в Graphics.\n\n" +
                "Нажми Clear в Console и проверь Scene/Game — не должно быть чёрного экрана.",
                "OK");

            Debug.Log("[Rift Hunter] URP pipeline references repaired (renderer + Graphics).");
        }
    }
}
