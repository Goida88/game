using UnityEngine;

namespace RiftHunter.Player
{
    public class PlayerWeapon : MonoBehaviour
    {
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform firePoint;
        [SerializeField] private EnergyBolt boltPrefab;
        [SerializeField] private float fireCooldown = 0.18f;

        private Plane aimPlane;
        private float nextFireTime;

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            aimPlane = new Plane(Vector3.up, Vector3.zero);
        }

        private void Update()
        {
            AimAtMouse();

            if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                Fire();
            }
        }

        private void AimAtMouse()
        {
            if (mainCamera == null)
            {
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (!aimPlane.Raycast(ray, out float distance))
            {
                return;
            }

            Vector3 target = ray.GetPoint(distance);
            Vector3 direction = target - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        private void Fire()
        {
            if (boltPrefab == null || firePoint == null)
            {
                return;
            }

            nextFireTime = Time.time + fireCooldown;
            Instantiate(boltPrefab, firePoint.position, firePoint.rotation);
        }
    }
}
