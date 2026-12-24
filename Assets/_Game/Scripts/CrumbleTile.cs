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
            if (!busy && c.GetComponentInParent<BajajController>()) StartCoroutine(Fall());
        }
        IEnumerator Fall()
        {
            busy = true;
            for (float t = 0; t < delay; t += Time.deltaTime)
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
