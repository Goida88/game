using System.IO;
using RiftHunter.CameraTools;
using RiftHunter.Core;
using RiftHunter.Player;
using RiftHunter.Rifts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RiftHunter.EditorTools
{
    public static class RiftHunterScenePolisher
    {
        private const string MaterialsFolder = "Assets/Art/Materials";

        [MenuItem("Window/Rift Hunter/Polish Current Scene", priority = 3)]
        [MenuItem("Tools/Rift Hunter/Polish Current Scene", priority = 3)]
        public static void PolishCurrentScene()
        {
            PolishInternal(showSuccessDialog: true);
        }

        private static void PolishInternal(bool showSuccessDialog)
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Выйди из Play Mode. Оформление сцены нельзя применять во время воспроизведения.",
                    "OK");
                return;
            }

            EnsureFolders();

            Material floorMaterial = GetOrCreateMaterial("ArenaFloor_Dark", new Color(0.025f, 0.03f, 0.045f), Color.black, 0f);
            Material wallMaterial = GetOrCreateMaterial("ArenaWall_Obsidian", new Color(0.035f, 0.04f, 0.065f), new Color(0.05f, 0.2f, 0.45f), 0.9f);
            Material cyanGlow = GetOrCreateMaterial("Neon_Cyan", new Color(0.05f, 0.9f, 1f), new Color(0.05f, 0.9f, 1f), 2.8f);
            Material magentaGlow = GetOrCreateMaterial("Neon_Magenta", new Color(1f, 0.05f, 0.9f), new Color(1f, 0.05f, 0.9f), 2.8f);
            Material redGlow = GetOrCreateMaterial("Neon_Red", new Color(1f, 0.08f, 0.04f), new Color(1f, 0.08f, 0.04f), 2.8f);
            Material playerBody = GetOrCreateMaterial("Hunter_Body", new Color(0.08f, 0.11f, 0.16f), new Color(0.03f, 0.12f, 0.22f), 0.7f);
            Material visorMaterial = GetOrCreateMaterial("Hunter_Visor", new Color(0.1f, 0.95f, 1f), new Color(0.1f, 0.95f, 1f), 3f);

            StyleArena(floorMaterial, wallMaterial);
            StylePlayer(playerBody, visorMaterial, cyanGlow);
            StyleRifts(cyanGlow, magentaGlow, redGlow);
            StyleLightingAndCamera();
            WireSceneReferences();
            RiftHunterPresentationSetup.Apply(showDialog: false);

            Scene activeScene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("Rift Hunter scene polished and saved. Press Play to test.");

            if (showSuccessDialog)
            {
                EditorUtility.DisplayDialog(
                    "Rift Hunter",
                    "Готово. Сцена сохранена автоматически. Можно нажать Play.",
                    "OK");
            }
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art"))
            {
                AssetDatabase.CreateFolder("Assets", "Art");
            }

            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/Art", "Materials");
            }
        }

        private static Material GetOrCreateMaterial(string name, Color baseColor, Color emissionColor, float emissionPower)
        {
            string path = Path.Combine(MaterialsFolder, name + ".mat").Replace("\\", "/");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
                string shaderName = material.shader != null ? material.shader.name : string.Empty;
                if (litShader != null && material.shader != null &&
                    material.shader != litShader &&
                    material.shader.name.IndexOf("Universal Render Pipeline") < 0 &&
                    !shaderName.StartsWith("RiftHunter/", System.StringComparison.Ordinal))
                {
                    material.shader = litShader;
                }
            }

            SetMaterialColor(material, "_BaseColor", baseColor);
            SetMaterialColor(material, "_Color", baseColor);

            if (emissionPower > 0f)
            {
                material.EnableKeyword("_EMISSION");
                SetMaterialColor(material, "_EmissionColor", emissionColor * emissionPower);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GetOrCreateParticleMaterial(string assetName, Color tint)
        {
            string path = Path.Combine(MaterialsFolder, assetName + ".mat").Replace("\\", "/");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Particles/Standard Unlit");
            }

            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            SetMaterialColor(material, "_BaseColor", tint);
            SetMaterialColor(material, "_Color", tint);

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetMaterialColor(Material material, string propertyName, Color color)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetColor(propertyName, color);
            }
        }

        private static void StyleArena(Material floorMaterial, Material wallMaterial)
        {
            GameObject floor = GameObject.Find("ArenaFloor");
            if (floor != null)
            {
                floor.transform.position = Vector3.zero;
                floor.transform.localScale = new Vector3(5f, 1f, 3.75f);
                Renderer renderer = floor.GetComponent<Renderer>();
                if (renderer != null)
                {
                    string neonPath = Path.Combine(MaterialsFolder, "ArenaFloor_NeonGrid.mat").Replace("\\", "/");
                    Material floorNeon = AssetDatabase.LoadAssetAtPath<Material>(neonPath);
                    renderer.sharedMaterial = floorNeon != null ? floorNeon : floorMaterial;
                }
            }

            CreateOrUpdateWall("ArenaWall_North", new Vector3(0f, 0.75f, 19f), new Vector3(51f, 1.5f, 0.5f), wallMaterial);
            CreateOrUpdateWall("ArenaWall_South", new Vector3(0f, 0.75f, -19f), new Vector3(51f, 1.5f, 0.5f), wallMaterial);
            CreateOrUpdateWall("ArenaWall_East", new Vector3(25.25f, 0.75f, 0f), new Vector3(0.5f, 1.5f, 39f), wallMaterial);
            CreateOrUpdateWall("ArenaWall_West", new Vector3(-25.25f, 0.75f, 0f), new Vector3(0.5f, 1.5f, 39f), wallMaterial);
            CreateGrid();
        }

        private static void CreateOrUpdateWall(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject wall = GameObject.Find(name);
            if (wall == null)
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = name;
            }

            wall.transform.position = position;
            wall.transform.localScale = scale;

            Renderer renderer = wall.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void CreateGrid()
        {
            GameObject oldGrid = GameObject.Find("ArenaGrid");
            if (oldGrid != null)
            {
                Object.DestroyImmediate(oldGrid);
            }

            GameObject grid = new GameObject("ArenaGrid");
            const float y = 0.035f;

            for (int x = -24; x <= 24; x += 2)
            {
                CreateGridLine(grid.transform, "Grid_X_" + x, new Vector3(x, y, -17.5f), new Vector3(x, y, 17.5f));
            }

            for (int z = -16; z <= 16; z += 2)
            {
                CreateGridLine(grid.transform, "Grid_Z_" + z, new Vector3(-24.5f, y, z), new Vector3(24.5f, y, z));
            }
        }

        private static void CreateGridLine(Transform parent, string name, Vector3 start, Vector3 end)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);

            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            Material lineMaterial = GetOrCreateMaterial(
                "Grid_Line_Unlit",
                new Color(0.05f, 0.85f, 1f, 1f),
                new Color(0.05f, 0.85f, 1f, 1f),
                1.4f);

            Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (lineShader != null && lineMaterial.shader != lineShader)
            {
                lineMaterial.shader = lineShader;
                EditorUtility.SetDirty(lineMaterial);
            }

            line.sharedMaterial = lineMaterial;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.widthMultiplier = 0.025f;
            line.startColor = new Color(0.05f, 0.8f, 1f, 0.45f);
            line.endColor = new Color(0.05f, 0.8f, 1f, 0.45f);
            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }

        private static void StylePlayer(Material bodyMaterial, Material visorMaterial, Material accentMaterial)
        {
            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                return;
            }

            Renderer rootRenderer = player.GetComponent<Renderer>();
            if (rootRenderer != null)
            {
                rootRenderer.enabled = false;
            }

            Transform oldVisual = player.transform.Find("HunterVisual");
            if (oldVisual != null)
            {
                Object.DestroyImmediate(oldVisual.gameObject);
            }

            GameObject visualRoot = new GameObject("HunterVisual");
            visualRoot.transform.SetParent(player.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            CreateVisualPart("Body", PrimitiveType.Capsule, visualRoot.transform, new Vector3(0f, 0f, 0f), new Vector3(0.75f, 0.85f, 0.75f), bodyMaterial);
            CreateVisualPart("Core", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, 0.25f, 0.22f), new Vector3(0.38f, 0.38f, 0.38f), accentMaterial);
            CreateVisualPart("Visor", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.65f, 0.42f), new Vector3(0.52f, 0.12f, 0.08f), visorMaterial);
            CreateVisualPart("LeftShoulder", PrimitiveType.Sphere, visualRoot.transform, new Vector3(-0.45f, 0.3f, 0f), new Vector3(0.25f, 0.25f, 0.25f), bodyMaterial);
            CreateVisualPart("RightShoulder", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0.45f, 0.3f, 0f), new Vector3(0.25f, 0.25f, 0.25f), bodyMaterial);

            Transform firePoint = player.transform.Find("FirePoint");
            if (firePoint == null)
            {
                GameObject firePointObject = new GameObject("FirePoint");
                firePointObject.transform.SetParent(player.transform, false);
                firePoint = firePointObject.transform;
            }

            firePoint.localPosition = new Vector3(0f, 0.7f, 0.9f);
        }

        private static void CreateVisualPart(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void StyleRifts(Material cyanGlow, Material magentaGlow, Material redGlow)
        {
            RiftController[] sceneRifts = Object.FindObjectsOfType<RiftController>();
            foreach (RiftController rift in sceneRifts)
            {
                ApplyRiftStyle(rift.gameObject, GetRiftMaterial(rift.EffectType, cyanGlow, magentaGlow, redGlow));
            }

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                RiftController rift = root.GetComponent<RiftController>();
                if (rift != null)
                {
                    ApplyRiftStyle(root, GetRiftMaterial(rift.EffectType, cyanGlow, magentaGlow, redGlow));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }

                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material GetRiftMaterial(RiftEffectType type, Material cyanGlow, Material magentaGlow, Material redGlow)
        {
            if (type == RiftEffectType.Slow)
            {
                return cyanGlow;
            }

            if (type == RiftEffectType.Repulse)
            {
                return magentaGlow;
            }

            return redGlow;
        }

        private static void ApplyRiftStyle(GameObject riftObject, Material material)
        {
            riftObject.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);

            Renderer renderer = riftObject.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            SphereCollider collider = riftObject.GetComponent<SphereCollider>();
            if (collider != null)
            {
                collider.radius = 2.4f;
                collider.isTrigger = true;
            }

            Transform particlesTransform = riftObject.transform.Find("RiftParticles");
            ParticleSystem particles;

            if (particlesTransform == null)
            {
                GameObject particlesObject = new GameObject("RiftParticles");
                particlesObject.transform.SetParent(riftObject.transform, false);
                particlesObject.transform.localPosition = Vector3.zero;

                particles = particlesObject.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = particles.main;
                main.startLifetime = 1.3f;
                main.startSpeed = 0.4f;
                main.startSize = 0.12f;
                main.maxParticles = 90;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = 35f;

                ParticleSystem.ShapeModule shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.7f;

                ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
                colorOverLifetime.enabled = true;
                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(GetMaterialColor(material), 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
                );
                colorOverLifetime.color = gradient;
            }
            else
            {
                particles = particlesTransform.GetComponent<ParticleSystem>();
            }

            if (particles != null)
            {
                ApplyParticleRenderingMaterial(particles);
            }
        }

        private static void ApplyParticleRenderingMaterial(ParticleSystem particles)
        {
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            if (renderer == null)
            {
                return;
            }

            Material particleMat = GetOrCreateParticleMaterial("Particle_Rift_Unlit", Color.white);

            renderer.sharedMaterial = particleMat;
            renderer.trailMaterial = particleMat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private static Color GetMaterialColor(Material material)
        {
            if (material.HasProperty("_BaseColor"))
            {
                return material.GetColor("_BaseColor");
            }

            if (material.HasProperty("_Color"))
            {
                return material.GetColor("_Color");
            }

            return Color.white;
        }

        private static void StyleLightingAndCamera()
        {
            RenderSettings.ambientLight = new Color(0.03f, 0.04f, 0.08f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.015f, 0.018f, 0.03f);
            RenderSettings.fogDensity = 0.018f;

            Light mainLight = null;
            GameObject directionalObject = GameObject.Find("Directional Light");
            if (directionalObject != null)
            {
                mainLight = directionalObject.GetComponent<Light>();
            }

            if (mainLight == null)
            {
                foreach (Light candidate in Object.FindObjectsOfType<Light>())
                {
                    if (candidate.type == LightType.Directional)
                    {
                        mainLight = candidate;
                        break;
                    }
                }
            }

            if (mainLight != null)
            {
                mainLight.color = new Color(0.65f, 0.8f, 1f);
                mainLight.intensity = 0.8f;
                mainLight.transform.rotation = Quaternion.Euler(55f, -35f, 20f);
            }

            Camera camera = Camera.main;
            GameObject player = GameObject.Find("Player");
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.015f, 0.018f, 0.03f);
                camera.fieldOfView = 58f;

                TopDownCameraRig rig = camera.GetComponent<TopDownCameraRig>();
                if (rig == null)
                {
                    rig = camera.gameObject.AddComponent<TopDownCameraRig>();
                }

                SerializedObject serializedRig = new SerializedObject(rig);
                serializedRig.FindProperty("offset").vector3Value = new Vector3(0f, 13.5f, -9.5f);
                serializedRig.FindProperty("followSpeed").floatValue = 9f;
                if (player != null)
                {
                    serializedRig.FindProperty("target").objectReferenceValue = player.transform;
                }

                serializedRig.ApplyModifiedProperties();
            }
        }

        private static void WireSceneReferences()
        {
            GameObject player = GameObject.Find("Player");
            GameObject riftManagerObject = GameObject.Find("RiftManager");
            GameObject gameManagerObject = GameObject.Find("GameManager");

            PlayerWeapon weapon = player != null ? player.GetComponent<PlayerWeapon>() : null;
            if (weapon != null)
            {
                SerializedObject serializedWeapon = new SerializedObject(weapon);
                serializedWeapon.FindProperty("mainCamera").objectReferenceValue = Camera.main;
                Transform firePoint = player.transform.Find("FirePoint");
                if (firePoint != null)
                {
                    serializedWeapon.FindProperty("firePoint").objectReferenceValue = firePoint;
                }

                string[] boltGuids = AssetDatabase.FindAssets("EnergyBolt t:Prefab", new[] { "Assets/Prefabs" });
                if (boltGuids.Length > 0)
                {
                    GameObject boltPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(boltGuids[0]));
                    serializedWeapon.FindProperty("boltPrefab").objectReferenceValue = boltPrefab.GetComponent<EnergyBolt>();
                }

                serializedWeapon.ApplyModifiedProperties();
            }

            PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
            GameManager gameManager = gameManagerObject != null ? gameManagerObject.GetComponent<GameManager>() : null;
            if (health != null && gameManager != null)
            {
                SerializedObject serializedHealth = new SerializedObject(health);
                serializedHealth.FindProperty("gameManager").objectReferenceValue = gameManager;
                serializedHealth.ApplyModifiedProperties();
            }

            RiftManager riftManager = riftManagerObject != null ? riftManagerObject.GetComponent<RiftManager>() : null;
            if (gameManager != null && riftManager != null)
            {
                SerializedObject serializedGameManager = new SerializedObject(gameManager);
                serializedGameManager.FindProperty("riftManager").objectReferenceValue = riftManager;
                serializedGameManager.ApplyModifiedProperties();
            }
        }
    }
}
