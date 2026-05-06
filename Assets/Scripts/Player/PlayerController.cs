using UnityEngine;

using RiftHunter.Rifts;



namespace RiftHunter.Player

{

    [RequireComponent(typeof(Rigidbody))]

    [RequireComponent(typeof(PlayerHealth))]

    public class PlayerController : MonoBehaviour, IRiftEffectReceiver

    {

        [SerializeField] private float moveSpeed = 7f;

        [SerializeField] private float turnSpeed = 18f;



        private Rigidbody body;

        private PlayerHealth health;

        private Vector3 moveInput;

        private float slowMultiplier = 1f;

        private float slowTimer;



        private void Awake()

        {

            body = GetComponent<Rigidbody>();

            health = GetComponent<PlayerHealth>();

            body.freezeRotation = true;

        }



        private void Update()

        {

            moveInput = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));

            moveInput = Vector3.ClampMagnitude(moveInput, 1f);



            if (slowTimer > 0f)

            {

                slowTimer -= Time.deltaTime;

            }

            else

            {

                slowMultiplier = 1f;

            }

        }



        private void FixedUpdate()

        {

            Vector3 velocity = moveInput * (moveSpeed * slowMultiplier);

            body.velocity = new Vector3(velocity.x, body.velocity.y, velocity.z);



            if (moveInput.sqrMagnitude > 0.01f)

            {

                Quaternion targetRotation = Quaternion.LookRotation(moveInput, Vector3.up);

                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime));

            }

        }



        public void ApplySlow(float multiplier, float duration)

        {

            slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);

            slowTimer = Mathf.Max(slowTimer, duration);

        }



        public void ApplyDamage(float amount)

        {

            health.TakeDamage(amount);

        }



        public void ApplyImpulse(Vector3 impulse)

        {

            body.AddForce(impulse, ForceMode.Impulse);

        }

    }

}

