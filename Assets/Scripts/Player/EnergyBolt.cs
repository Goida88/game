using UnityEngine;
using RiftHunter.Enemies;
using RiftHunter.Rifts;

namespace RiftHunter.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class EnergyBolt : MonoBehaviour
    {
        [SerializeField] private float speed = 18f;
        [SerializeField] private float damage = 15f;
        [SerializeField] private float lifeTime = 2.5f;
        [SerializeField] private Color boltColor = new Color(0.25f, 0.9f, 1f);

        private Rigidbody body;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            ApplyVisuals();
        }

        private void Start()
        {
            body.useGravity = false;
            body.velocity = transform.forward * speed;
            Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out RiftController rift))
            {
                rift.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            if (other.TryGetComponent(out SimpleEnemy enemy))
            {
                enemy.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyVisuals()
        {
            Renderer boltRenderer = GetComponentInChildren<Renderer>();
            if (boltRenderer != null)
            {
                boltRenderer.material = CreateGlowMaterial(boltColor);
            }

            TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.18f;
            trail.endWidth = 0f;
            trail.material = CreateGlowMaterial(boltColor);
            trail.startColor = boltColor;
            trail.endColor = new Color(boltColor.r, boltColor.g, boltColor.b, 0f);

            Light boltLight = gameObject.AddComponent<Light>();
            boltLight.type = LightType.Point;
            boltLight.color = boltColor;
            boltLight.range = 3f;
            boltLight.intensity = 1.5f;
        }

        private Material CreateGlowMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 2.5f);
            }

            return material;
        }
    }
}
