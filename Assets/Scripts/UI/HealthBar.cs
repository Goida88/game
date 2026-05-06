using UnityEngine;
using UnityEngine.UI;
using RiftHunter.Player;

namespace RiftHunter.UI
{
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text hpCaption;

        /// <summary>Привязаны ли игрок и полоска (иначе HUD из редактора «пустой»).</summary>
        public bool IsHudWired => playerHealth != null && fillImage != null;

        /// <summary>Связать шкалу из кода (рантайм-HUD без ручной сборки сцены).</summary>
        public void Bind(PlayerHealth health, Image fill, Text captionOptional = null)
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= UpdateView;
            }

            playerHealth = health;
            fillImage = fill;
            hpCaption = captionOptional;

            if (playerHealth != null)
            {
                playerHealth.HealthChanged += UpdateView;
                UpdateView(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            }
        }

        private void Start()
        {
            if (playerHealth != null && fillImage != null)
            {
                UpdateView(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += UpdateView;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= UpdateView;
            }
        }

        private void UpdateView(float current, float max)
        {
            if (fillImage != null)
            {
                fillImage.fillAmount = max <= 0f ? 0f : current / max;
            }

            if (hpCaption != null)
            {
                hpCaption.text = $"HP {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }
    }
}
