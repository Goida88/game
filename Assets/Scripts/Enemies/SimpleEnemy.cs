using UnityEngine;
using UnityEngine.AI;
using RiftHunter.Player;
using RiftHunter.Rifts;

namespace RiftHunter.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class SimpleEnemy : MonoBehaviour, IRiftEffectReceiver
    {
        [SerializeField] private float maxHealth = 40f;
        [SerializeField] private float damage = 12f;
        [SerializeField] private float attackCooldown = 1f;

        private NavMeshAgent agent;
        private Transform target;
        private float health;
        private float baseSpeed;
        private float slowTimer;
        private float nextAttackTime;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = maxHealth;
            baseSpeed = agent.speed;
        }

        private void Start()
        {
            PlayerController player = FindObjectOfType<PlayerController>();
            if (player != null)
            {
                target = player.transform;
            }
        }

        private void Update()
        {
            if (target != null)
            {
                agent.SetDestination(target.position);
            }

            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
            }
            else
            {
                agent.speed = baseSpeed;
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            if (Time.time < nextAttackTime)
            {
                return;
            }

            if (collision.gameObject.TryGetComponent(out PlayerHealth playerHealth))
            {
                nextAttackTime = Time.time + attackCooldown;
                playerHealth.TakeDamage(damage);
            }
        }

        public void TakeDamage(float amount)
        {
            health -= amount;
            if (health <= 0f)
            {
                Destroy(gameObject);
            }
        }

        public void ApplySlow(float multiplier, float duration)
        {
            agent.speed = baseSpeed * Mathf.Clamp(multiplier, 0.1f, 1f);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyDamage(float amount)
        {
            TakeDamage(amount);
        }

        public void ApplyImpulse(Vector3 impulse)
        {
            agent.Move(impulse);
        }
    }
}
