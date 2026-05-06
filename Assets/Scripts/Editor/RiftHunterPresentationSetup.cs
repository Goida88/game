using RiftHunter.Player;
using RiftHunter.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RiftHunter.EditorTools
{
    public static class RiftHunterPresentationSetup
    {
        private const string VolumeProfilePath = "Assets/Settings/RiftHunter_VolumeProfile.asset";
        private const string GlobalVolumeName = "Global Volume Rift Hunter";

        private static Sprite _editorUiSprite;

        private static void EnsureUiWhiteSprite(Image image)
        {
            if (image == null || image.sprite != null)
            {
                return;
            }

            if (_editorUiSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                _editorUiSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }

            image.sprite = _editorUiSprite;
        }

        [MenuItem("Window/Rift Hunter/Setup HUD + Post FX", priority = 4)]
        [MenuItem("Tools/Rift Hunter/Setup HUD + Post FX", priority = 4)]
        public static void SetupFromMenu()
        {
            Apply(showDialog: true);
        }

        internal static void Apply(bool showDialog)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Выйди из Play Mode. HUD и постобработку нужно применять в режиме редактирования.",
                    "OK");
                return;
            }

            EnsureSettingsFolder();
            VolumeProfile profile = GetOrCreateVolumeProfile();
            EnsureGlobalVolume(profile);
            EnsureCameraPostProcessing();
            EnsureHudAndWireHealth();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            Debug.Log("Rift Hunter: добавлены Bloom/Vignette, цветокор и HUD.");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Готово. Убедись, что в Edit → Project Settings → Graphics назначен URP asset. Сохрани сцену (Ctrl+S).",
                    "OK");
            }
        }

        private static void EnsureSettingsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }
        }

        private static VolumeProfile GetOrCreateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            ConfigureProfile(profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ConfigureProfile(VolumeProfile profile)
        {
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(false);
            }

            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.92f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.72f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(0.75f, 0.92f, 1f);

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(false);
            }

            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0f, 0.02f, 0.06f, 1f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.32f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.42f;

            if (!profile.TryGet(out ColorAdjustments colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(false);
            }

            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.12f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 8f;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.93f, 0.96f, 1f, 1f);
        }

        private static void EnsureGlobalVolume(VolumeProfile profile)
        {
            Volume volume = null;
            foreach (Volume candidate in Object.FindObjectsOfType<Volume>())
            {
                if (candidate.gameObject.name == GlobalVolumeName)
                {
                    volume = candidate;
                    break;
                }
            }

            GameObject go = volume != null ? volume.gameObject : new GameObject(GlobalVolumeName);

            volume = go.GetComponent<Volume>();
            if (volume == null)
            {
                volume = go.AddComponent<Volume>();
            }

            volume.isGlobal = true;
            volume.priority = 1;
            volume.profile = profile;
            volume.weight = 1f;
        }

        private static void EnsureCameraPostProcessing()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                foreach (Camera candidate in Object.FindObjectsOfType<Camera>())
                {
                    if (candidate.CompareTag("MainCamera"))
                    {
                        cam = candidate;
                        break;
                    }
                }
            }

            if (cam == null)
            {
                Debug.LogWarning("Rift Hunter: Main Camera не найден — постобработка не включена.");
                return;
            }

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            if (data == null)
            {
                Debug.LogWarning("Rift Hunter: на камере нет UniversalAdditionalCameraData — проверь активный URP.");
                return;
            }

            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.antialiasingQuality = AntialiasingQuality.High;
        }

        private static void EnsureHudAndWireHealth()
        {
            Canvas canvas = null;
            foreach (Canvas candidate in Object.FindObjectsOfType<Canvas>())
            {
                if (candidate.gameObject.name == "GameplayHUD")
                {
                    canvas = candidate;
                    break;
                }
            }

            if (canvas == null)
            {
                GameObject canvasGo = new GameObject("GameplayHUD");
                canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 400;

                CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                canvasGo.AddComponent<GraphicRaycaster>();
            }

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            Transform rootTransform = canvas.transform.Find("HUD_Root");
            GameObject hudRootGo;
            Image fillImage = null;

            if (rootTransform == null)
            {
                hudRootGo = new GameObject("HUD_Root");
                hudRootGo.transform.SetParent(canvas.transform, false);
                RectTransform rootRt = hudRootGo.AddComponent<RectTransform>();
                rootRt.anchorMin = new Vector2(0f, 1f);
                rootRt.anchorMax = new Vector2(0f, 1f);
                rootRt.pivot = new Vector2(0f, 1f);
                rootRt.anchoredPosition = new Vector2(28f, -28f);
                rootRt.sizeDelta = new Vector2(300f, 28f);

                GameObject bgGo = new GameObject("HealthBg");
                bgGo.transform.SetParent(hudRootGo.transform, false);
                Image bgImg = bgGo.AddComponent<Image>();
                EnsureUiWhiteSprite(bgImg);
                bgImg.color = new Color(0f, 0f, 0f, 0.72f);
                StretchFull(bgGo.GetComponent<RectTransform>());

                GameObject fillGo = new GameObject("HealthFill");
                fillGo.transform.SetParent(hudRootGo.transform, false);
                fillImage = fillGo.AddComponent<Image>();
                EnsureUiWhiteSprite(fillImage);
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = 0;
                fillImage.color = new Color(0.15f, 0.98f, 1f, 0.95f);
                StretchFull(fillGo.GetComponent<RectTransform>());
                fillImage.fillAmount = 1f;

                GameObject hintGo = new GameObject("Hint");
                hintGo.transform.SetParent(hudRootGo.transform, false);
                Text hint = hintGo.AddComponent<Text>();
                hint.font = RuntimeUiFonts.DefaultUIFont();

                hint.fontSize = 14;
                hint.color = new Color(0.75f, 0.85f, 0.95f, 0.85f);
                hint.text = "WASD — движение  |  ЛКМ — выстрел  |  E у разлома — фокус";
                RectTransform hintRt = hintGo.GetComponent<RectTransform>();
                hintRt.anchorMin = new Vector2(0f, 1f);
                hintRt.anchorMax = new Vector2(0f, 1f);
                hintRt.pivot = new Vector2(0f, 1f);
                hintRt.anchoredPosition = new Vector2(0f, -40f);
                hintRt.sizeDelta = new Vector2(720f, 40f);
            }
            else
            {
                hudRootGo = rootTransform.gameObject;
                Transform fillTransform = hudRootGo.transform.Find("HealthFill");
                if (fillTransform != null)
                {
                    fillImage = fillTransform.GetComponent<Image>();
                    EnsureUiWhiteSprite(fillImage);
                }
            }

            HealthBar bar = hudRootGo.GetComponent<HealthBar>();
            if (bar == null)
            {
                bar = hudRootGo.AddComponent<HealthBar>();
            }

            GameObject player = GameObject.Find("Player");
            PlayerHealth playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;

            SerializedObject serializedBar = new SerializedObject(bar);
            serializedBar.FindProperty("playerHealth").objectReferenceValue = playerHealth;
            serializedBar.FindProperty("fillImage").objectReferenceValue = fillImage;
            serializedBar.ApplyModifiedProperties();

            if (playerHealth != null && fillImage != null)
            {
                bar.Bind(playerHealth, fillImage, null);
            }
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);
        }
    }
}
