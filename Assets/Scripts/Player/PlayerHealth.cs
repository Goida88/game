using System;
using System.Collections;
using UnityEngine;
using RiftHunter.Core;
using RiftHunter.UI;

namespace RiftHunter.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private GameManager gameManager;

        public event Action<float, float> HealthChanged;

        public float CurrentHealth { get; private set; }

        public float MaxHealth => maxHealth;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindObjectOfType<GameManager>();
            }

            CurrentHealth = maxHealth;
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            HealthHudCanvasFactory.EnsureHud(this);
        }

        private void LateUpdate()
        {
            HealthHudCanvasFactory.RepairHudFromActivePlayer(this);
        }

        private IEnumerator Start()
        {
            HealthHudCanvasFactory.EnsureHud(this);
            yield return null;
            HealthHudCanvasFactory.EnsureHud(this);
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || CurrentHealth <= 0f)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0f)
            {
                gameManager?.Lose();
            }
        }
    }
}
