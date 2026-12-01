using UnityEngine;
using UnityEngine.InputSystem;

namespace RollABall
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [Min(1)] public float acceleration = 26;
        [Min(1)] public float maxSpeed = 7;
        public Transform soldierVisual;
        public Rigidbody Body { get; private set; }
        public Vector2 Movement { get; private set; }
        // Runtime smoke tests inject the same input vector used by the keyboard/controller.
        public bool testInputEnabled;
        public Vector2 testInput;
        Vector3 spawn;

        void Awake() { Body = GetComponent<Rigidbody>(); spawn = transform.position; }
        void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) { Movement = Vector2.zero; return; }
            if (testInputEnabled) { Movement = Vector2.ClampMagnitude(testInput, 1); return; }
            Vector2 move = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            }
            if (Gamepad.current != null && Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.01f)
                move = Gamepad.current.leftStick.ReadValue();
            Movement = Vector2.ClampMagnitude(move, 1);
        }

        void FixedUpdate()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            Body.AddForce(new Vector3(Movement.x, 0, Movement.y) * acceleration, ForceMode.Acceleration);
            Vector3 flat = new Vector3(Body.linearVelocity.x, 0, Body.linearVelocity.z);
            if (flat.magnitude > maxSpeed)
            {
                flat = flat.normalized * maxSpeed;
                Body.linearVelocity = new Vector3(flat.x, Body.linearVelocity.y, flat.z);
            }
            if (transform.position.y < -5) { Body.position = spawn; Stop(); }
        }

        void LateUpdate()
        {
            // Keep the recognizable soldier silhouette upright while the physics sphere rolls.
            if (soldierVisual == null) return;
            soldierVisual.position = transform.position;
            Vector3 velocity = Body.linearVelocity;
            float bob = Mathf.Sin(Time.time * 13) * Mathf.Min(velocity.magnitude, 3) * 0.008f;
            soldierVisual.position += Vector3.up * bob;
            soldierVisual.rotation = Quaternion.Slerp(soldierVisual.rotation,
                Quaternion.Euler(velocity.z * 2, 0, -velocity.x * 2), Time.deltaTime * 8);
        }

        public void Stop() { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; Movement = Vector2.zero; }
        void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag("Enemy")) GameManager.Instance.Lose();
        }
    }
}
