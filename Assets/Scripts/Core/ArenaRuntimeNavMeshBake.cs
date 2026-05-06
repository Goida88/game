using Unity.AI.Navigation;
using UnityEngine;

namespace RiftHunter.Core
{
    /// <summary>
    /// Builds a playable NavMesh at runtime so Arena works without manual bake.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    [DefaultExecutionOrder(50)]
    public sealed class ArenaRuntimeNavMeshBake : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<NavMeshSurface>().BuildNavMesh();
        }
    }
}
