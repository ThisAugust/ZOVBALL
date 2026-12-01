using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollABallTutorial
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        public float speed = 10;
        public Text countText;
        public GameObject winTextObject;
        public GameObject enemy;
        public int Count { get; private set; }
        public bool GameOver { get; private set; }
        public bool HasWon { get; private set; }
        Rigidbody rb;
        float movementX, movementY;

        void Start()
        {
            rb = GetComponent<Rigidbody>();
            Count = 0;
            winTextObject.SetActive(false);
            SetCountText();
        }

        void OnMove(InputValue value)
        {
            Vector2 movement = value.Get<Vector2>();
            movementX = movement.x;
            movementY = movement.y;
        }

        void FixedUpdate()
        {
            if (!GameOver) rb.AddForce(new Vector3(movementX, 0, movementY) * speed);
        }

        void OnTriggerEnter(Collider other)
        {
            if (GameOver || !other.CompareTag("PickUp") || !other.gameObject.activeSelf) return;
            other.gameObject.SetActive(false);
            Count++;
            SetCountText();
        }

        void SetCountText()
        {
            countText.text = "Count: " + Count;
            if (Count < 12) return;
            GameOver = true;
            HasWon = true;
            winTextObject.GetComponent<Text>().text = "You Win!";
            winTextObject.SetActive(true);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            Destroy(enemy);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (GameOver || !collision.gameObject.CompareTag("Enemy")) return;
            GameOver = true;
            winTextObject.GetComponent<Text>().text = "You Lose!";
            winTextObject.SetActive(true);
            Destroy(gameObject);
        }
    }
}
