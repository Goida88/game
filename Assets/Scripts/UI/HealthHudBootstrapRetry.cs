using System.Collections;
using UnityEngine;
using RiftHunter.Player;

namespace RiftHunter.UI
{
    /// <summary>
    /// До ~2 с. пытается создать Canvas-HP, если PlayerHealth появился позже загрузки сцены.
    /// </summary>
    public sealed class HealthHudBootstrapRetry : MonoBehaviour
    {
        public static void KickOff()
        {
            GameObject go = new GameObject("__HealthHudBootstrapRetry");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<HealthHudBootstrapRetry>();
        }

        private void Start()
        {
            StartCoroutine(RetryLoop());
        }

        private IEnumerator RetryLoop()
        {
            for (int i = 0; i < 120; i++)
            {
                HealthHudCanvasFactory.EnsureHud(Object.FindObjectOfType<PlayerHealth>(true));
                if (HealthHudCanvasFactory.IsHudReady())
                {
                    Destroy(gameObject);
                    yield break;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
