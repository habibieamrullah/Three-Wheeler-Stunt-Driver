using UnityEngine;

namespace MadBajaj
{
    /// <summary>Decorative rotation and bobbing.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 degreesPerSecond; public float bob, bobPeriod = 4f;
        Vector3 home;
        void Awake() => home = transform.localPosition;
        void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
            if (bob > 0) transform.localPosition = home + Vector3.up * (Mathf.Sin(Time.time / bobPeriod * Mathf.PI * 2f + home.x) * bob);
        }
    }
}
