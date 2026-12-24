using TMPro;
using UnityEngine;

namespace MadBajaj
{
    public class CoinCounter : MonoBehaviour
    {
        public TextMeshProUGUI text; public RectTransform icon;
        float shown = -1, bump;
        void OnEnable() => Save.CoinsChanged += Bump;
        void OnDisable() => Save.CoinsChanged -= Bump;
        void Bump() => bump = 1;
        void Update()
        {
            int target = Save.Coins;
            if (shown < 0) shown = target;
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * Mathf.Max(60, Mathf.Abs(target - shown) * 4));
            text.text = Mathf.RoundToInt(shown).ToString("N0");
            bump = Mathf.MoveTowards(bump, 0, Time.unscaledDeltaTime * 4);
            icon.localScale = Vector3.one * (1 + bump * 0.3f);
        }
    }
}
