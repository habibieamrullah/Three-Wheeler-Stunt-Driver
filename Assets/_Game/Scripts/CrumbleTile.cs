using System.Collections;
using UnityEngine;

namespace MadBajaj
{
    /// <summary>Platform that shakes and drops shortly after being driven over, then comes back.</summary>
    public class CrumbleTile : MonoBehaviour
    {
        public float delay = 0.45f;
        Vector3 home; bool busy;
        void Awake() => home = transform.position;
        void OnTriggerEnter(Collider c)
        {
            var car = busy ? null : c.GetComponentInParent<BajajController>();
            // Give a slow car (just restarted from a checkpoint) enough time to get across.
            if (car) StartCoroutine(Fall(Mathf.Clamp(10f / Mathf.Max(car.Body.linearVelocity.magnitude, 1f), delay, 1.8f)));
        }
        /// <summary>Puts the tile back at once, when the player restarts from a checkpoint.</summary>
        public void Restore() { StopAllCoroutines(); transform.position = home; busy = false; }
        IEnumerator Fall(float wait)
        {
            busy = true;
            for (float t = 0; t < wait; t += Time.deltaTime)
            {
                transform.position = home + Random.insideUnitSphere * 0.05f;
                yield return null;
            }
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { transform.position = home + Vector3.down * (13f * t * t); yield return null; }
            yield return new WaitForSeconds(1.2f);
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { transform.position = home + Vector3.down * (6f * (1 - t / 0.4f)); yield return null; }
            transform.position = home; busy = false;
        }
    }
}
