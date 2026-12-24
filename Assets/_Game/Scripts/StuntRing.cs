using UnityEngine;

namespace MadBajaj
{
    public class StuntRing : MonoBehaviour
    {
        bool used; float pop;
        void OnTriggerEnter(Collider c)
        {
            if (used || !c.GetComponentInParent<BajajController>()) return;
            used = true;
            GameManager.I.OnRing(transform.position);
        }
        void Update()
        {
            transform.GetChild(0).Rotate(0, 0, 60f * Time.deltaTime, Space.Self);
            if (!used) return;
            pop += Time.deltaTime * 2.5f;
            transform.localScale = Vector3.one * (1 + pop);
            if (pop > 1f) gameObject.SetActive(false);
        }
    }
}
