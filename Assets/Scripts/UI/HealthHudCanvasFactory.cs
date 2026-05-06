using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RiftHunter.Player;

namespace RiftHunter.UI
{
    /// <summary>
    /// HUD HP: World Space Canvas — дочерний объект Main Camera. Рисуется вместе с картинкой камеры,
    /// в отличие от Screen Space Overlay (часто не виден в Game view в связке с URP).
    /// Старые объекты Overlay (<see cref="HudRootName"/> / <see cref="HudRootLegacyDotName"/>) удаляются.
    /// </summary>
    public static class HealthHudCanvasFactory
    {
        /// <summary>Старый Overlay HUD — удаляем при каждом EnsureHud.</summary>
        public const string HudRootName = "HealthHud_CanvasOverlayRuntime";

        public const string HudRootLegacyDotName = "HealthHud.CanvasOverlayRuntime";

        /// <summary>Актуальный HUD под камерой.</summary>
        public const string HudCameraChildName = "HealthHud_WorldUi";

        private static Sprite cachedUiWhiteSprite;

        private static Transform FindChildByNameIncludingInactive(Transform parent, string childName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform ch = parent.GetChild(i);
                if (ch.name == childName)
                {
                    return ch;
                }
            }

            return null;
        }

        private static Transform FindBarFillTransform(Transform hudRoot)
        {
            Transform bar = FindChildByNameIncludingInactive(hudRoot, "HealthBarRoot");
            if (bar == null)
            {
                return null;
            }

            return FindChildByNameIncludingInactive(bar, "Fill");
        }

        private static Image GetBarFillImage(GameObject hud)
        {
            Transform tr = FindBarFillTransform(hud.transform);
            return tr != null ? tr.GetComponent<Image>() : null;
        }

        private static Text GetHpLabel(GameObject hud)
        {
            Transform tr = FindChildByNameIncludingInactive(hud.transform, "HpLabel");
            return tr != null ? tr.GetComponent<Text>() : null;
        }

        private static Camera ResolveMainCamera()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                return cam;
            }

            return Object.FindObjectOfType<Camera>();
        }

        private static GameObject FindCameraHudOrNull()
        {
            Camera cam = ResolveMainCamera();
            if (cam == null)
            {
                return null;
            }

            Transform t = FindChildByNameIncludingInactive(cam.transform, HudCameraChildName);
            return t != null ? t.gameObject : null;
        }

        private static void DestroyLegacyOverlayRoots(HashSet<int> handles)
        {
            foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!go.scene.IsValid() || !handles.Contains(go.scene.handle))
                {
                    continue;
                }

                if (go.name == HudRootName || go.name == HudRootLegacyDotName)
                {
                    Object.Destroy(go);
                }
            }
        }

        private static HashSet<int> GetLoadedSceneHandles()
        {
            var loadedHandles = new HashSet<int>();
            int sceneCount = SceneManager.sceneCount;
            for (int i = 0; i < sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    loadedHandles.Add(scene.handle);
                }
            }

            Scene dontDestroy = SceneManager.GetSceneByName("DontDestroyOnLoad");
            if (dontDestroy.IsValid() && dontDestroy.isLoaded)
            {
                loadedHandles.Add(dontDestroy.handle);
            }

            return loadedHandles;
        }

        private static bool IsHudStructureComplete(GameObject hud)
        {
            Canvas canvas = hud.GetComponent<Canvas>();
            Image fillImage = GetBarFillImage(hud);
            HealthHudOverlaySync sync = hud.GetComponent<HealthHudOverlaySync>();

            return canvas != null &&
                   canvas.renderMode == RenderMode.WorldSpace &&
                   canvas.worldCamera != null &&
                   fillImage != null &&
                   sync != null;
        }

        private static void ApplyCameraHudLayout(GameObject hud, Camera cam)
        {
            hud.name = HudCameraChildName;
            hud.transform.SetParent(cam.transform, false);
            hud.transform.localRotation = Quaternion.identity;

            RectTransform rt = hud.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(520f, 140f);
            rt.localScale = Vector3.one * 0.00145f;
            rt.localPosition = new Vector3(-0.48f, 0.36f, 1.1f);

            Canvas canvas = hud.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = cam;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 32767;
            }
        }

        private static void RefreshCameraHud(GameObject hud, PlayerHealth playerHealth, Camera cam)
        {
            ApplyCameraHudLayout(hud, cam);
            hud.SetActive(true);

            Canvas canvas = hud.GetComponent<Canvas>();
            canvas.enabled = true;

            foreach (Transform t in hud.GetComponentsInChildren<Transform>(true))
            {
                if (!t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(true);
                }
            }

            EnableHudGraphics(hud);

            HealthHudOverlaySync sync = hud.GetComponent<HealthHudOverlaySync>();
            sync.Setup(playerHealth, GetBarFillImage(hud), GetHpLabel(hud));
        }

        private static void EnableHudGraphics(GameObject hud)
        {
            Graphic[] graphics = hud.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].enabled = true;
            }
        }

        public static bool IsHudReady()
        {
            Camera cam = ResolveMainCamera();
            GameObject root = FindCameraHudOrNull();
            PlayerHealth ph = Object.FindObjectOfType<PlayerHealth>(true);
            if (root == null || cam == null || ph == null)
            {
                return false;
            }

            RefreshCameraHud(root, ph, cam);

            if (!root.activeInHierarchy)
            {
                return false;
            }

            Canvas canvas = root.GetComponent<Canvas>();
            Image fill = GetBarFillImage(root);

            return canvas != null &&
                   canvas.enabled &&
                   canvas.renderMode == RenderMode.WorldSpace &&
                   fill != null &&
                   root.GetComponent<HealthHudOverlaySync>() != null;
        }

        public static void EnsureHud(PlayerHealth playerHealth)
        {
            if (playerHealth == null)
            {
                return;
            }

            ClearLegacyQuadHudUnderCameras();

            HashSet<int> handles = GetLoadedSceneHandles();
            DestroyLegacyOverlayRoots(handles);

            Camera cam = ResolveMainCamera();
            if (cam == null)
            {
                Debug.LogError("HealthHudCanvasFactory: не найдена камера (Main Camera / Camera).");
                return;
            }

            GameObject existing = FindCameraHudOrNull();
            if (existing != null && IsHudStructureComplete(existing))
            {
                RefreshCameraHud(existing, playerHealth, cam);
                return;
            }

            if (existing != null)
            {
                Object.Destroy(existing);
            }

            BuildFreshHud(playerHealth, cam);
        }

        /// <summary>С активного игрока: починить или пересоздать HUD (LateUpdate).</summary>
        public static void RepairHudFromActivePlayer(PlayerHealth playerHealth)
        {
            if (playerHealth == null)
            {
                return;
            }

            Camera cam = ResolveMainCamera();
            GameObject hud = FindCameraHudOrNull();
            if (hud != null && IsHudStructureComplete(hud) && cam != null)
            {
                RefreshCameraHud(hud, playerHealth, cam);
                return;
            }

            EnsureHud(playerHealth);
        }

        private static void BuildFreshHud(PlayerHealth playerHealth, Camera cam)
        {
            Sprite white = GetUiWhiteSprite();

            GameObject canvasGo = new GameObject(HudCameraChildName);
            canvasGo.transform.SetParent(cam.transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            ApplyCameraHudLayout(canvasGo, cam);

            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject barRoot = new GameObject("HealthBarRoot");
            RectTransform barRt = barRoot.AddComponent<RectTransform>();
            barRt.SetParent(canvasGo.transform, false);
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(48f, -48f);
            barRt.sizeDelta = new Vector2(460f, 48f);

            GameObject bgGo = new GameObject("Background");
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.SetParent(barRt, false);
            StretchFull(bgRt);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = white;
            bgImg.color = new Color(0.06f, 0.07f, 0.1f, 0.94f);

            GameObject fillGo = new GameObject("Fill");
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.SetParent(barRt, false);
            StretchFull(fillRt);
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = white;
            fillImg.color = new Color(0.12f, 0.98f, 1f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;

            GameObject textGo = new GameObject("HpLabel");
            RectTransform textRt = textGo.AddComponent<RectTransform>();
            textRt.SetParent(canvasGo.transform, false);
            textRt.anchorMin = new Vector2(0f, 1f);
            textRt.anchorMax = new Vector2(0f, 1f);
            textRt.pivot = new Vector2(0f, 1f);
            textRt.anchoredPosition = new Vector2(48f, -108f);
            textRt.sizeDelta = new Vector2(520f, 44f);

            Text uiText = textGo.AddComponent<Text>();
            uiText.font = RuntimeUiFonts.DefaultUIFont();
            uiText.fontSize = 26;
            uiText.fontStyle = FontStyle.Bold;
            uiText.color = Color.white;
            uiText.text = $"HP {Mathf.CeilToInt(playerHealth.CurrentHealth)} / {Mathf.CeilToInt(playerHealth.MaxHealth)}";
            uiText.horizontalOverflow = HorizontalWrapMode.Overflow;
            uiText.verticalOverflow = VerticalWrapMode.Overflow;

            HealthHudOverlaySync hudSync = canvasGo.AddComponent<HealthHudOverlaySync>();
            hudSync.Setup(playerHealth, fillImg, uiText);

            canvasGo.SetActive(true);
            canvas.enabled = true;

            if (!IsHudStructureComplete(canvasGo))
            {
                Debug.LogError("HealthHudCanvasFactory: сборка World HUD не удалась (UGUI / шрифт).");
                Object.Destroy(canvasGo);
            }
        }

        private static void ClearLegacyQuadHudUnderCameras()
        {
            foreach (Camera c in Object.FindObjectsOfType<Camera>())
            {
                Transform old = c.transform.Find("HealthHud_World");
                if (old != null)
                {
                    Object.Destroy(old.gameObject);
                }
            }
        }

        private static Sprite GetUiWhiteSprite()
        {
            if (cachedUiWhiteSprite != null)
            {
                return cachedUiWhiteSprite;
            }

            Texture2D tex = Texture2D.whiteTexture;
            cachedUiWhiteSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);

            return cachedUiWhiteSprite;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }
    }
}
