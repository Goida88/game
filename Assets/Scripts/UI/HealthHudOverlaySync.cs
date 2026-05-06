using UnityEngine;
using UnityEngine.UI;
using RiftHunter.Player;

namespace RiftHunter.UI
{
    /// <summary>Синхронизирует заполнение полоски HP с <see cref="PlayerHealth"/>.</summary>
    public sealed class HealthHudOverlaySync : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text label;

        public void Setup(PlayerHealth health, Image fill, Text text)
        {
            playerHealth = health;
            fillImage = fill;
            label = text;
        }

        private void LateUpdate()
        {
            if (playerHealth == null || fillImage == null)
            {
                return;
            }

            float max = Mathf.Max(1f, playerHealth.MaxHealth);
            float cur = Mathf.Clamp(playerHealth.CurrentHealth, 0f, max);
            fillImage.fillAmount = cur / max;

            if (label != null)
            {
                label.text = $"HP {Mathf.CeilToInt(cur)} / {Mathf.CeilToInt(max)}";
            }
        }
    }
}
