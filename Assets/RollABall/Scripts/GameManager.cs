using UnityEngine;
using UnityEngine.UI;
namespace RollABall
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public int targetCount = 12;
        public PlayerController player;
        public GameObject enemy;
        public Text countText, winText;
        public AudioSource audioSource;
        [Tooltip("Winning tune: source MP3 from 4.000 to 7.000 seconds.")]
        public AudioClip victoryClip;
        public int Collected { get; private set; }
        public bool IsPlaying { get; private set; } = true;
        void Awake() { Instance = this; Time.timeScale = 1; }
        void Start() { countText.text = "Count: 0"; winText.gameObject.SetActive(false); }
        public void Collect()
        {
            if (!IsPlaying) return;
            Collected++;
            countText.text = "Count: " + Collected;
            if (Collected < targetCount) return;
            IsPlaying = false;
            player.Stop();
            if (enemy != null) Destroy(enemy);
            winText.text = "You Win!";
            winText.gameObject.SetActive(true);
            if (victoryClip != null) audioSource.PlayOneShot(victoryClip);
        }
        public void Lose()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            player.Stop();
            winText.text = "You Lose!";
            winText.gameObject.SetActive(true);
            Destroy(player.gameObject);
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
