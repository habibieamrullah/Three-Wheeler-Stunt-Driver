using UnityEngine;

namespace MadBajaj
{
    /// <summary>Keeps ambient particles around the player.</summary>
    public class FollowPlayer : MonoBehaviour
    {
        void LateUpdate() { if (GameManager.I && GameManager.I.Car) transform.position = GameManager.I.Car.transform.position; }
    }
}
