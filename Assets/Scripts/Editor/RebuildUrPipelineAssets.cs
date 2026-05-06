#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RiftHunter.EditorTools
{
    /// <summary>
    /// Полное пересоздание URP ассетов через API Unity — исправляет NullRef в CreatePipeline,
    /// когда руками собранный YAML или отсутствующие ResourceReloader-поля ломают рендерер.
    /// </summary>
    public static class RebuildUrPipelineAssets
    {
        private const string RendererAssetPath = "Assets/Settings/RiftHunter_URP_Renderer.asset";
        private const string PipelineAssetPath = "Assets/Settings/RiftHunter_URP.asset";

        [MenuItem("Window/Rift Hunter/Rebuild URP assets (recommended fix)", priority = 0)]
        [MenuItem("Tools/Rift Hunter/Rebuild URP assets (recommended fix)", priority = 0)]
        public static void RebuildFromScratch()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Сначала выйди из Play Mode: нажми Play ещё раз (он должен перестать быть синим).",
                    "OK");
                return;
            }

            AssetDatabase.DeleteAsset(PipelineAssetPath);
            AssetDatabase.DeleteAsset(RendererAssetPath);
            AssetDatabase.DeleteAsset("Assets/Settings/RiftHunter_Renderer.asset");

            UniversalRendererData rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);

            UniversalRenderPipelineAsset pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
            ResourceReloader.ReloadAllNullIn(pipeline, UniversalRenderPipelineAsset.packagePath);

            GraphicsSettings.renderPipelineAsset = pipeline;

            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Rift Hunter",
                "URP пересобран и назначен в Project Settings → Graphics.\nОчисти Console (Clear). Если ошибки шли только в Play Mode — они должны пропасть после выхода из Play.",
                "OK");

            Debug.Log("[Rift Hunter] URP rebuilt: " + PipelineAssetPath);
        }

        [MenuItem("Window/Rift Hunter/Emergency: отключить Custom RP", priority = 1)]
        [MenuItem("Tools/Rift Hunter/Emergency: отключить Custom RP", priority = 1)]
        public static void DisableCustomRp()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Rift Hunter", "Выйди из Play Mode.", "OK");
                return;
            }

            GraphicsSettings.renderPipelineAsset = null;
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Rift Hunter",
                "Custom Render Pipeline отключён (Built-in). Спам ошибок URP должен прекратиться.\nМатериалы URP могут стать розовыми — это временно.",
                "OK");
        }
    }
}
#endif
