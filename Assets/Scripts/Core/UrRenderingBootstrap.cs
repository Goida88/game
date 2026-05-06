using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using RiftHunter.Player;
using RiftHunter.UI;

namespace RiftHunter.Core
{
    /// <summary>
    /// Один проход после загрузки сцены: небо/свет/пол/визуал игрока/HUD (порядок фиксированный).
    /// Если Lit ещё недоступен, используется URP Unlit — иначе капсула и пол остаются «как есть».
    /// </summary>
    public static class UrRenderingBootstrap
    {
        private static readonly Color ArenaClear = new Color(0.03f, 0.038f, 0.065f, 1f);
        private static readonly Color FloorBaseReadable = new Color(0.14f, 0.16f, 0.2f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyAfterSceneLoad()
        {
            RemoveLegacyHudObjects();

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.15f, 0.19f, 1f);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = ArenaClear;
                mainCam.useOcclusionCulling = false;
            }

            BoostDirectionalLights();

            Shader lit = ResolveLitShader();
            EnsureFloorUsesUrLit(lit);
            FixBrokenArenaFloorMaterial(lit);
            DressPlayerIfNeeded(lit);
            DisableInvisibleGameplayHudCanvas();
            EnsureCanvasOverlayHealthHud();
            HealthHudBootstrapRetry.KickOff();
        }

        /// <summary>Вызывается ретраером и при необходимости из редактора.</summary>
        public static void TryRebuildCanvasHealthHudIfNeeded()
        {
            HealthHudCanvasFactory.EnsureHud(Object.FindObjectOfType<PlayerHealth>(true));
        }

        /// <summary>Удаляет старые объекты HUD (в т.ч. с missing script после удаления HealthStripGui).</summary>
        private static readonly string[] LegacyHudObjectNames =
        {
            "HealthHud_IMGUI",
            "HealthHud_CameraCanvas",
            "HealthHud_Overlay"
        };

        private static void RemoveLegacyHudObjects()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                PurgeLegacyHudRecursive(root.transform);
            }
        }

        private static void PurgeLegacyHudRecursive(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform child = t.GetChild(i);
                PurgeLegacyHudRecursive(child);
            }

            foreach (string legacyName in LegacyHudObjectNames)
            {
                if (t.gameObject.name == legacyName)
                {
                    if (Application.isPlaying)
                    {
                        Object.Destroy(t.gameObject);
                    }
                    else
                    {
                        Object.DestroyImmediate(t.gameObject);
                    }

                    return;
                }
            }
        }

        /// <summary>
        /// Пустой Canvas «GameplayHUD» из сцены часто остаётся без видимых элементов — отключаем.
        /// Полоска HP: <see cref="HealthHudCanvasFactory"/> (World Space под Main Camera).
        /// </summary>
        private static void DisableInvisibleGameplayHudCanvas()
        {
            GameObject hudGo = GameObject.Find("GameplayHUD");
            if (hudGo == null)
            {
                return;
            }

            Canvas canvas = hudGo.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.enabled = false;
            }
        }

        private static void EnsureCanvasOverlayHealthHud()
        {
            HealthHudCanvasFactory.EnsureHud(Object.FindObjectOfType<PlayerHealth>(true));
        }

        private static Shader ResolveLitShader()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                return lit;
            }

            return Shader.Find("Universal Render Pipeline/Unlit");
        }

        private static void BoostDirectionalLights()
        {
            Light[] lights = Object.FindObjectsOfType<Light>();
            foreach (Light light in lights)
            {
                if (light.type != LightType.Directional)
                {
                    continue;
                }

                light.intensity = Mathf.Max(light.intensity, 2.35f);
                light.shadows = LightShadows.Soft;
            }
        }

        private static void EnsureFloorUsesUrLit(Shader shader)
        {
            GameObject floorGo = GameObject.Find("ArenaFloor");
            Renderer rend = floorGo != null ? floorGo.GetComponent<Renderer>() : null;
            if (rend == null || shader == null)
            {
                return;
            }

            Material shared = rend.sharedMaterial;
            if (shared != null && shared.name.IndexOf("ArenaFloor_NeonGrid", System.StringComparison.Ordinal) >= 0)
            {
                return;
            }

            Material[] mats = rend.materials;
            bool dirty = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null)
                {
                    continue;
                }

                string sn = m.shader != null ? m.shader.name : string.Empty;
                if (sn.StartsWith("RiftHunter/ArenaFloor"))
                {
                    continue;
                }

                if (sn.StartsWith("Hidden/InternalErrorShader") ||
                    sn.StartsWith("Universal Render Pipeline/Fallback") ||
                    sn == "Standard" ||
                    sn == "Legacy Shaders/Diffuse")
                {
                    m.shader = shader;
                    dirty = true;
                }

                bool urpLit = m.shader != null && m.shader.name.Contains("Universal Render Pipeline/Lit");
                bool urpUnlit = m.shader != null && m.shader.name.Contains("Universal Render Pipeline/Unlit");
                if (urpLit || urpUnlit)
                {
                    if (m.HasProperty("_BaseColor"))
                    {
                        m.SetColor("_BaseColor", FloorBaseReadable);
                    }

                    if (m.HasProperty("_Color"))
                    {
                        m.SetColor("_Color", FloorBaseReadable);
                    }

                    if (urpLit)
                    {
                        m.EnableKeyword("_EMISSION");
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.SetColor("_EmissionColor", FloorBaseReadable * 0.35f);
                        }
                    }

                    dirty = true;
                }
            }

            if (dirty)
            {
                rend.materials = mats;
            }
        }

        /// <summary>
        /// Розовый пол: missing/error shader, Built-in шейдер при активном URP, битые инстансы материала.
        /// Смотрим <see cref="Renderer.materials"/> (то, что реально рисуется), не только shared.
        /// </summary>
        private static void FixBrokenArenaFloorMaterial(Shader shader)
        {
            if (shader == null)
            {
                return;
            }

            GameObject floorGo = GameObject.Find("ArenaFloor");
            Renderer rend = floorGo != null ? floorGo.GetComponent<Renderer>() : null;
            if (rend == null)
            {
                return;
            }

            Material[] slots = rend.materials;
            bool needReplace = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (FloorMaterialLooksBroken(slots[i]))
                {
                    needReplace = true;
                    break;
                }
            }

            if (!needReplace)
            {
                return;
            }

            Material repl = NewFloorReplacementMaterial(shader);
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = repl;
            }

            rend.materials = slots;
        }

        private static Material NewFloorReplacementMaterial(Shader shader)
        {
            Material repl = new Material(shader);
            if (repl.HasProperty("_BaseColor"))
            {
                repl.SetColor("_BaseColor", FloorBaseReadable);
            }

            if (repl.HasProperty("_Color"))
            {
                repl.SetColor("_Color", FloorBaseReadable);
            }

            if (repl.HasProperty("_EmissionColor"))
            {
                repl.EnableKeyword("_EMISSION");
                repl.SetColor("_EmissionColor", FloorBaseReadable * 0.35f);
            }

            return repl;
        }

        private static bool FloorMaterialLooksBroken(Material m)
        {
            if (m == null || m.shader == null)
            {
                return true;
            }

            string sn = m.shader.name;
            if (string.IsNullOrEmpty(sn))
            {
                return true;
            }

            if (sn.IndexOf("InternalErrorShader", System.StringComparison.Ordinal) >= 0 ||
                sn.IndexOf("Fallback", System.StringComparison.Ordinal) >= 0)
            {
                return true;
            }

            if (sn.StartsWith("Hidden/", System.StringComparison.Ordinal))
            {
                return true;
            }

            if (m.name.IndexOf("Missing", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // Без Universal Render Pipeline при активном SRP типичный источник розового пола — Built-in семейство
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                bool urpFamily = sn.IndexOf("Universal Render Pipeline", System.StringComparison.Ordinal) >= 0;
                bool customOk = sn.StartsWith("RiftHunter/", System.StringComparison.Ordinal);
                if (urpFamily || customOk)
                {
                    return false;
                }

                return sn == "Standard"
                    || sn.StartsWith("Legacy Shaders/", System.StringComparison.Ordinal)
                    || sn.StartsWith("Legacy/", System.StringComparison.Ordinal)
                    || sn.StartsWith("Particles/", System.StringComparison.Ordinal)
                    || sn.StartsWith("Skybox/", System.StringComparison.Ordinal)
                    || sn.StartsWith("Mobile/", System.StringComparison.Ordinal);
            }

            return false;
        }

        private static void DressPlayerIfNeeded(Shader shader)
        {
            GameObject player = GameObject.Find("Player");
            if (player == null || shader == null)
            {
                return;
            }

            if (player.transform.Find("HunterVisual") != null)
            {
                return;
            }

            Renderer rootRend = player.GetComponent<Renderer>();
            if (rootRend != null)
            {
                rootRend.enabled = false;
            }

            Material body = NewSurface(shader, new Color(0.12f, 0.15f, 0.22f), Color.black, false);
            Material visor = NewSurface(shader, new Color(0.15f, 0.98f, 1f), new Color(0.15f, 0.98f, 1f), true);
            Material accent = NewSurface(shader, new Color(0.08f, 0.92f, 1f), new Color(0.08f, 0.92f, 1f), true);

            GameObject visualRoot = new GameObject("HunterVisual");
            visualRoot.transform.SetParent(player.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            CreateDressPart("Body", PrimitiveType.Capsule, visualRoot.transform, Vector3.zero, new Vector3(0.75f, 0.85f, 0.75f), body);
            CreateDressPart("Core", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, 0.25f, 0.22f), new Vector3(0.38f, 0.38f, 0.38f), accent);
            CreateDressPart("Visor", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.65f, 0.42f), new Vector3(0.52f, 0.12f, 0.08f), visor);
            CreateDressPart("LeftShoulder", PrimitiveType.Sphere, visualRoot.transform, new Vector3(-0.45f, 0.3f, 0f), new Vector3(0.25f, 0.25f, 0.25f), body);
            CreateDressPart("RightShoulder", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0.45f, 0.3f, 0f), new Vector3(0.25f, 0.25f, 0.25f), body);
        }

        private static Material NewSurface(Shader shader, Color baseColor, Color emission, bool glow)
        {
            Material m = new Material(shader);
            if (m.HasProperty("_BaseColor"))
            {
                m.SetColor("_BaseColor", baseColor);
            }

            if (m.HasProperty("_Color"))
            {
                m.SetColor("_Color", baseColor);
            }

            bool litShader = shader != null && shader.name.Contains("Lit");
            if (glow && litShader && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission * 2.5f);
            }
            else if (glow && !litShader && m.HasProperty("_EmissionColor"))
            {
                m.SetColor("_EmissionColor", emission * 1.8f);
            }

            return m;
        }

        private static void CreateDressPart(string objectName, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = objectName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;

            Collider col = part.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            Renderer r = part.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = material;
            }
        }
    }
}
