using UnityEngine;

namespace MadBajaj
{
    /// <summary>Keeps a "watch ad" button grey until a rewarded ad is actually ready.</summary>
    public class RewardGate : MonoBehaviour
    {
        UIButton button; Color color; bool shown = true;
        public void Init(UIButton b) { button = b; color = b.face.color; Refresh(); }
        void Update() => Refresh();
        void Refresh()
        {
            bool ready = AdsManager.RewardedReady;
            if (ready == shown) return;
            shown = ready; button.Interactable = ready; button.SetColor(ready ? color : UIKit.Grey);
        }
    }
}
