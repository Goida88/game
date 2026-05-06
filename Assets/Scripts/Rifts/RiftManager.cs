using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RiftHunter.Rifts
{
    /// <summary>
    /// Спавн по корням префабов GameObject.
    /// Если ссылки в сцене обнулились (часто на дисках с нестандартными путями), подставляются префабы из Resources.
    /// </summary>
    public class RiftManager : MonoBehaviour
    {
        private static readonly string[] RiftResourcesPaths =
        {
            "RiftHunter/Rifts/RiftDamage Variant",
            "RiftHunter/Rifts/RiftRepulse Variant",
            "RiftHunter/Rifts/RiftSlow",
        };

        [SerializeField] private GameObject[] riftPrefabRoots;
        [SerializeField] private Vector2 arenaHalfSize = new Vector2(24f, 17f);
        [SerializeField] private float spawnHeightY = 0.65f;
        [SerializeField] private float spawnInterval = 7f;
        [SerializeField] private int maxActiveRifts = 4;

        private readonly List<RiftController> activeRifts = new List<RiftController>();
        private Coroutine spawnRoutine;

        private void Awake()
        {
            TryPopulatePrefabRootsFromResources();
        }

        private void OnEnable()
        {
            RiftController.RiftClosed += HandleRiftClosed;
        }

        private void OnDisable()
        {
            RiftController.RiftClosed -= HandleRiftClosed;
        }

        /// <summary>Всегда берём корни префабов из Resources, если они там есть — ссылки из сцены на нестандартных путях часто битые и дают ошибки при Instantiate.</summary>
        private void TryPopulatePrefabRootsFromResources()
        {
            var loaded = new List<GameObject>(RiftResourcesPaths.Length);
            foreach (string path in RiftResourcesPaths)
            {
                GameObject prefab = Resources.Load<GameObject>(path);
                if (prefab != null)
                {
                    loaded.Add(prefab);
                }
            }

            if (loaded.Count > 0)
            {
                riftPrefabRoots = loaded.ToArray();
            }
        }

        public void BeginSpawning()
        {
            TryPopulatePrefabRootsFromResources();

            if (spawnRoutine == null)
            {
                spawnRoutine = StartCoroutine(SpawnLoop());
            }
        }

        private IEnumerator SpawnLoop()
        {
            while (enabled)
            {
                SpawnRiftIfPossible();
                yield return new WaitForSeconds(spawnInterval);
            }
        }

        private void SpawnRiftIfPossible()
        {
            TryPopulatePrefabRootsFromResources();
            activeRifts.RemoveAll(rift => rift == null);

            if (activeRifts.Count >= maxActiveRifts || riftPrefabRoots == null || riftPrefabRoots.Length == 0)
            {
                return;
            }

            GameObject prefabRoot = PickRandomNonNullPrefab();
            if (prefabRoot == null)
            {
                return;
            }

            Vector3 position = new Vector3(
                Random.Range(-arenaHalfSize.x, arenaHalfSize.x),
                spawnHeightY,
                Random.Range(-arenaHalfSize.y, arenaHalfSize.y));

            GameObject instance = Instantiate(prefabRoot, position, Quaternion.identity);
            RiftController rift = instance.GetComponent<RiftController>();
            if (rift == null)
            {
                rift = instance.GetComponentInChildren<RiftController>(true);
            }

            if (rift == null)
            {
                Destroy(instance);
                return;
            }

            activeRifts.Add(rift);
        }

        private GameObject PickRandomNonNullPrefab()
        {
            int n = riftPrefabRoots.Length;
            int start = Random.Range(0, n);
            for (int i = 0; i < n; i++)
            {
                GameObject go = riftPrefabRoots[(start + i) % n];
                if (go != null)
                {
                    return go;
                }
            }

            return null;
        }

        private void HandleRiftClosed(RiftController rift)
        {
            activeRifts.Remove(rift);
        }
    }
}
