using UnityEngine;
namespace RollABall
{
    public class AmmoPickup : MonoBehaviour
    {
        public bool Collected { get; private set; }
        void OnTriggerEnter(Collider other)
        {
            if (Collected || !GameManager.Instance.IsPlaying || other.GetComponent<PlayerController>() == null) return;
            Collected = true;
            GameManager.Instance.Collect();
            gameObject.SetActive(false);
        }
    }
}
