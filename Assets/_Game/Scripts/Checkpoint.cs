using UnityEngine;

namespace MadBajaj
{
    public class Checkpoint : MonoBehaviour
    {
        public Renderer[] lights;
        public Material onMaterial;
        public bool finish;
        bool used;

        void OnTriggerEnter(Collider c)
        {
            if (used || !c.GetComponentInParent<BajajController>()) return;
            used = true;
            if (onMaterial) foreach (var r in lights) r.sharedMaterial = onMaterial;
            if (finish) GameManager.I.Finish(); else GameManager.I.ReachCheckpoint(this);
        }
    }
}
