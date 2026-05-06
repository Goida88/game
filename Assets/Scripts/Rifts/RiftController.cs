using System;

using UnityEngine;

using RiftHunter.Enemies;

using RiftHunter.Player;



namespace RiftHunter.Rifts

{

    [RequireComponent(typeof(SphereCollider))]

    public class RiftController : MonoBehaviour

    {

        [SerializeField] private RiftEffectType effectType;

        [SerializeField] private float maxStability = 100f;

        [SerializeField] private float focusCloseSpeed = 28f;

        [SerializeField] private float slowMultiplier = 0.45f;

        [SerializeField] private float damagePerSecond = 8f;

        [SerializeField] private float repulseForce = 14f;

        [SerializeField] private Renderer visualRenderer;

        [SerializeField] private ParticleSystem closeEffect;

        [SerializeField] private float pulseAmplitude = 0.12f;

        [SerializeField] private float pulseSpeed = 4f;

        [SerializeField] private float rotationSpeed = 90f;

        [SerializeField] private float zoneRingHeight = 0.05f;



        public static event Action<RiftController> RiftClosed;



        private PlayerController playerInRange;

        private float stability;

        private bool isClosed;

        private Vector3 startScale;

        private float pulseOffset;

        private Color effectColor;



        public RiftEffectType EffectType => effectType;



        private void Awake()

        {

            stability = maxStability;

            startScale = transform.localScale;

            pulseOffset = UnityEngine.Random.value * Mathf.PI * 2f;



            if (visualRenderer == null)

            {

                visualRenderer = GetComponent<MeshRenderer>();

            }

            if (visualRenderer == null)

            {

                foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))

                {

                    if (renderer is ParticleSystemRenderer)

                    {

                        continue;

                    }

                    visualRenderer = renderer;

                    break;

                }

            }



            GetComponent<SphereCollider>().isTrigger = true;

            ApplyDebugColor();

            CreateZoneRing();

            CreatePointLight();

        }



        private void Update()

        {

            if (isClosed)

            {

                return;

            }



            AnimateVisual();



            if (playerInRange != null && Input.GetKey(KeyCode.E))

            {

                TakeDamage(focusCloseSpeed * Time.deltaTime);

            }

        }



        private void OnTriggerEnter(Collider other)

        {

            PlayerController player = other.GetComponentInParent<PlayerController>();

            if (player != null)

            {

                playerInRange = player;

            }

        }



        private void OnTriggerStay(Collider other)

        {

            // Не перебираем GetComponents<MonoBehaviour>: при Missing Script или служебных типах возможен InvalidCastException.

            PlayerController player = other.GetComponentInParent<PlayerController>();

            if (player != null)

            {

                ApplyEffect(other, player);

                return;

            }



            SimpleEnemy enemy = other.GetComponentInParent<SimpleEnemy>();

            if (enemy != null)

            {

                ApplyEffect(other, enemy);

            }

        }



        private void OnTriggerExit(Collider other)

        {

            PlayerController player = other.GetComponentInParent<PlayerController>();

            if (playerInRange != null && player != null && player == playerInRange)

            {

                playerInRange = null;

            }

        }



        public void TakeDamage(float amount)

        {

            if (isClosed || amount <= 0f)

            {

                return;

            }



            stability -= amount;

            if (stability <= 0f)

            {

                Close();

            }

        }



        private void Close()

        {

            isClosed = true;

            RiftClosed?.Invoke(this);



            if (closeEffect != null)

            {

                Instantiate(closeEffect, transform.position, Quaternion.identity);

            }



            Destroy(gameObject);

        }



        private void ApplyDebugColor()

        {

            if (visualRenderer == null)

            {

                return;

            }



            effectColor = Color.white;

            switch (effectType)

            {

                case RiftEffectType.Slow:

                    effectColor = new Color(0.1f, 0.8f, 1f);

                    break;

                case RiftEffectType.Repulse:

                    effectColor = new Color(1f, 0.15f, 1f);

                    break;

                case RiftEffectType.Damage:

                    effectColor = new Color(1f, 0.15f, 0.05f);

                    break;

            }



            Material material = CreateGlowMaterial(effectColor);

            visualRenderer.material = material;



            if (visualRenderer.material.HasProperty("_EmissionColor"))

            {

                visualRenderer.material.EnableKeyword("_EMISSION");

                visualRenderer.material.SetColor("_EmissionColor", effectColor * 3f);

            }

        }



        private void ApplyEffect(Collider other, IRiftEffectReceiver receiver)

        {

            switch (effectType)

            {

                case RiftEffectType.Slow:

                    receiver.ApplySlow(slowMultiplier, 0.15f);

                    break;

                case RiftEffectType.Damage:

                    receiver.ApplyDamage(damagePerSecond * Time.deltaTime);

                    break;

                case RiftEffectType.Repulse:

                    Vector3 direction = other.transform.position - transform.position;

                    direction.y = 0f;

                    receiver.ApplyImpulse(direction.normalized * (repulseForce * Time.deltaTime));

                    break;

            }

        }



        private void AnimateVisual()

        {

            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed + pulseOffset) * pulseAmplitude;

            transform.localScale = startScale * pulse;

            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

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



            return material;

        }



        private void CreateZoneRing()

        {

            SphereCollider sphereCollider = GetComponent<SphereCollider>();

            float radius = sphereCollider.radius * Mathf.Max(transform.localScale.x, transform.localScale.z);



            GameObject ring = new GameObject("Zone Ring");

            ring.transform.SetParent(transform, false);

            ring.transform.position = new Vector3(transform.position.x, zoneRingHeight, transform.position.z);



            LineRenderer line = ring.AddComponent<LineRenderer>();

            line.useWorldSpace = false;

            line.loop = true;

            line.widthMultiplier = 0.08f;

            line.material = CreateGlowMaterial(effectColor);

            line.startColor = effectColor;

            line.endColor = effectColor;



            const int points = 96;

            line.positionCount = points;

            for (int i = 0; i < points; i++)

            {

                float angle = i / (float)points * Mathf.PI * 2f;

                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));

            }

        }



        private void CreatePointLight()

        {

            GameObject lightObject = new GameObject("Rift Light");

            lightObject.transform.SetParent(transform, false);

            lightObject.transform.localPosition = Vector3.up * 0.5f;



            Light riftLight = lightObject.AddComponent<Light>();

            riftLight.type = LightType.Point;

            riftLight.color = effectColor;

            riftLight.range = 5f;

            riftLight.intensity = 2f;

        }

    }

}

