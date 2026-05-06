using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RiftHunter.Enemies
{
    /// <summary>
    /// Спавн SimpleEnemy: сериализованная ссылка, резервный корень префаба и загрузка из Resources
    /// (на дисках с нестандартными путями Unity часто обнуляет ссылки в сцене — Resources остаётся рабочим).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class EnemySpawner : MonoBehaviour
    {
        private const string ResourcesPrefabPath = "RiftHunter/SimpleEnemy";
        private const string ProjectPrefabAssetPath = "Assets/Resources/RiftHunter/SimpleEnemy.prefab";

        [SerializeField] private SimpleEnemy enemyPrefab;
        [Tooltip("Если компонентное поле выше обнулилось, укажи тот же префаб как GameObject.")]
        [SerializeField] private GameObject enemyPrefabRoot;

        [SerializeField] private Vector2 arenaHalfSize = new Vector2(24f, 17f);
        [SerializeField] private float spawnInterval = 5f;
        [SerializeField] private int maxEnemies = 8;

        private bool warnedMissingPrefab;
        private SimpleEnemy spawnTemplate;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (enemyPrefab != null || enemyPrefabRoot != null)
            {
                return;
            }

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPrefabAssetPath);
            if (asset == null)
            {
                return;
            }

            SimpleEnemy found = asset.GetComponentInChildren<SimpleEnemy>(true);
            if (found != null)
            {
                enemyPrefab = found;
            }

            enemyPrefabRoot = asset;
            EditorUtility.SetDirty(this);
        }
#endif

        private void Awake()
        {
            spawnTemplate = ResolveSpawnTemplate();
        }

        private SimpleEnemy ResolveSpawnTemplate()
        {
            if (enemyPrefab != null)
            {
                return enemyPrefab;
            }

            if (enemyPrefabRoot != null)
            {
                SimpleEnemy fromRoot = enemyPrefabRoot.GetComponentInChildren<SimpleEnemy>(true);
                if (fromRoot != null)
                {
                    return fromRoot;
                }
            }

            GameObject loaded = Resources.Load<GameObject>(ResourcesPrefabPath);
            if (loaded != null)
            {
                SimpleEnemy fromRes = loaded.GetComponentInChildren<SimpleEnemy>(true);
                if (fromRes != null)
                {
                    return fromRes;
                }
            }

            return null;
        }

        private void Start()
        {
            StartCoroutine(SpawnLoop());
        }

        private IEnumerator SpawnLoop()
        {
            yield return null;

            while (enabled)
            {
                if (spawnTemplate == null)
                {
                    spawnTemplate = ResolveSpawnTemplate();
                }

                if (spawnTemplate == null)
                {
                    if (!warnedMissingPrefab)
                    {
                        warnedMissingPrefab = true;
                        Debug.LogWarning(
                            "EnemySpawner: не найден префаб врага. Ожидалось Resources.Load(\"" + ResourcesPrefabPath +
                            "\") или назначение в инспекторе. Спавн отключён.", this);
                    }
                }
                else if (CountActiveEnemies() < maxEnemies)
                {
                    Instantiate(spawnTemplate, GetSpawnPosition(), Quaternion.identity);
                }

                yield return new WaitForSeconds(spawnInterval);
            }
        }

        private static int CountActiveEnemies()
        {
            return Object.FindObjectsByType<SimpleEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        }

        private Vector3 GetSpawnPosition()
        {
            bool spawnOnHorizontalEdge = Random.value > 0.5f;

            if (spawnOnHorizontalEdge)
            {
                return new Vector3(
                    Random.Range(-arenaHalfSize.x, arenaHalfSize.x),
                    1f,
                    Random.value > 0.5f ? arenaHalfSize.y : -arenaHalfSize.y);
            }

            return new Vector3(
                Random.value > 0.5f ? arenaHalfSize.x : -arenaHalfSize.x,
                1f,
                Random.Range(-arenaHalfSize.y, arenaHalfSize.y));
        }
    }
}
