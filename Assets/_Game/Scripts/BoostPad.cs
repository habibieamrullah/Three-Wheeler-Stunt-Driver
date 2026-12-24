using UnityEngine;

namespace MadBajaj
{
    public class BoostPad : MonoBehaviour
    {
        public float speed = 36f;
        void OnTriggerEnter(Collider c)
        {
            var car = c.GetComponentInParent<BajajController>();
            if (car) car.Boost(transform.forward, speed);
        }
    }
}
