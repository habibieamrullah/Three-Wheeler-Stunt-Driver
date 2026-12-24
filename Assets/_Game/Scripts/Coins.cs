using UnityEngine;

namespace MadBajaj
{
    /// <summary>Spins, magnetises and collects all coins of a level from one Update instead of one script per coin.</summary>
    public class Coins : MonoBehaviour
    {
        Transform[] coin;
        bool[] taken;
        Vector3[] home;
        int streak; float lastTime;
        public int Total => transform.childCount;
        public int Collected { get; private set; }

        void Awake()
        {
            int n = transform.childCount;
            coin = new Transform[n]; taken = new bool[n]; home = new Vector3[n];
            for (int i = 0; i < n; i++) { coin[i] = transform.GetChild(i); home[i] = coin[i].position; }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || !gm.Car) return;
            Vector3 p = gm.Car.transform.position + gm.Car.transform.up * 0.8f;
            Quaternion spin = Quaternion.Euler(0, Time.time * 170f, 0);
            for (int i = 0; i < coin.Length; i++)
            {
                if (taken[i]) continue;
                float d = (coin[i].position - p).sqrMagnitude;
                if (d > 90f * 90f) continue;
                coin[i].rotation = spin;
                if (d < 4.6f)
                {
                    taken[i] = true; Collected++;
                    coin[i].gameObject.SetActive(false);
                    streak = Time.time - lastTime < 0.9f ? Mathf.Min(streak + 1, 14) : 0;
                    lastTime = Time.time;
                    AudioManager.Play("Coin", 0.5f, 1f + streak * 0.045f);
                    GameAssets.Burst(GameAssets.I.coinBurst, coin[i].position, Quaternion.identity);
                    gm.OnCoin();
                }
                else if (d < 25f) coin[i].position = Vector3.MoveTowards(coin[i].position, p, Time.deltaTime * 14f);
                else if (coin[i].position != home[i]) coin[i].position = Vector3.MoveTowards(coin[i].position, home[i], Time.deltaTime * 14f);
            }
        }
    }
}
