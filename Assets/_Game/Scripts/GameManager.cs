using System.Collections;
using UnityEngine;

namespace MadBajaj
{
    /// <summary>Runs one level: countdown, lives, checkpoints, stunt scoring, finish and rewards.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Filled in by the level generator")]
        public int level = 1;
        public TrackPath path;
        public Coins coins;
        public Transform spawn;
        public FollowCamera cam;
        public float parTime = 60f;
        public float finishDistance = 500f;
        [System.Serializable] public struct Hint { public float at; public string id, en; }
        public Hint[] hints;

        public BajajController Car { get; private set; }
        public BajajVisual Visual { get; private set; }
        public bool Playing { get; private set; }
        public float Clock { get; private set; }
        public int Lives { get; private set; } = GameConfig.Lives;
        public int Deaths { get; private set; }
        public int StuntScore { get; private set; }
        public int StuntCount { get; private set; }
        public int Index { get; private set; }
        public float Progress => Mathf.Clamp01(path.distance[Index] / finishDistance);
        public bool Finished { get; private set; }

        Hud hud;
        Vector3 respawnPos; Quaternion respawnRot; int respawnIndex;
        int nextHint; bool revived, respawning; float stuckAt, stuckTime;
        /// <summary>Automatic resets after getting stuck.</summary>
        public int Resets { get; private set; }

        void Awake()
        {
            I = this;
            Time.timeScale = 1;
            var go = Instantiate(GameAssets.I.bajaj, spawn.position, spawn.rotation);
            Car = go.GetComponent<BajajController>();
            Visual = go.GetComponent<BajajVisual>();
            if (GameConfig.WorldOf(level) == 2) Visual.headLight.enabled = true;
            respawnPos = spawn.position; respawnRot = spawn.rotation;
            Car.Landed += OnLanded;
            Car.Flipped += () => Crash();
            Car.Boosted += () => { AudioManager.Play("Boost", .8f); cam.Shake(.35f); };
            cam.target = Car;
            hud = new GameObject("HUD").AddComponent<Hud>();
            hud.Build(this);
        }

        IEnumerator Start()
        {
            cam.Snap();
            AdsManager.ShowBanner(false);
            AudioManager.PlayMusic(GameConfig.WorldMusic[GameConfig.WorldOf(level)]);
            yield return new WaitForSeconds(0.5f);
            for (int i = 3; i > 0; i--)
            {
                hud.Big(i.ToString(), UIKit.Yellow, .7f); AudioManager.Play("Beep");
                yield return new WaitForSeconds(0.65f);
            }
            hud.Big("GO!", UIKit.Green, 1f); AudioManager.Play("Go");
            Playing = true; Car.InputEnabled = true;
        }

        void Update()
        {
            if (!Playing) return;
            Clock += Time.deltaTime;
            Index = path.Nearest(Car.transform.position, Index);
            float d = path.distance[Index];
            while (hints != null && nextHint < hints.Length && d >= hints[nextHint].at)
            {
                hud.Hint(Save.T(hints[nextHint].id, hints[nextHint].en)); nextHint++;
            }
            if (!respawning && Car.transform.position.y < path.FloorAround(Index) - 9f) Crash();

            // Wedged in a gap or against an obstacle: gas is held but nothing moves. Reset without taking a life.
            if (respawning || Car.Throttle < .1f || Mathf.Abs(d - stuckAt) > 3f) { stuckAt = d; stuckTime = 0; }
            else if ((stuckTime += Time.deltaTime) > 3.5f) { stuckTime = 0; Crash(true); }
        }

        public void OnCoin() { Save.Coins++; hud.CoinTick(); }

        public void OnRing(Vector3 pos)
        {
            AudioManager.Play("Stunt"); Car.AddNitro(.35f);
            GameAssets.Burst(GameAssets.I.confetti, pos, Quaternion.identity);
            AddStunt(Save.T("CINCIN API!", "FIRE RING!"), 250, UIKit.Orange);
        }

        void AddStunt(string name, int points, Color color)
        {
            StuntScore += points; StuntCount++;
            hud.Stunt(name, points, color);
        }

        void OnLanded(float air, float pitch, float roll, float impact)
        {
            if (impact > 5) { GameAssets.Burst(GameAssets.I.landBurst, Car.transform.position, Quaternion.identity); AudioManager.Play("Land", Mathf.Clamp01(impact / 22f)); }
            cam.Shake(Mathf.Clamp(impact / 26f, 0, .7f));
            if (!Playing || Vector3.Dot(Car.transform.up, Vector3.up) < .3f) return;
            int flips = Mathf.FloorToInt((Mathf.Abs(pitch) + 95f) / 360f), rolls = Mathf.FloorToInt((Mathf.Abs(roll) + 95f) / 360f);
            if (flips + rolls > 0)
            {
                string n = flips > 0 ? (pitch < 0 ? "BACKFLIP" : "FRONTFLIP") : "BARREL ROLL";
                int k = Mathf.Max(flips, rolls);
                if (flips > 0 && rolls > 0) n = "MAD COMBO";
                AddStunt(k > 1 ? n + " x" + k : n, 300 * (flips + rolls) * k, UIKit.Yellow);
                Car.AddNitro(.35f * (flips + rolls)); AudioManager.Play("Stunt", 1, 1 + .1f * k);
            }
            else if (air > 1.25f) { AddStunt(Save.T("TERBANG ", "BIG AIR ") + air.ToString("0.0") + "s", Mathf.RoundToInt(air * 60), Color.white); Car.AddNitro(.12f); }
        }

        public void ReachCheckpoint(Checkpoint c)
        {
            respawnPos = c.transform.position + Vector3.up * .8f; respawnRot = c.transform.rotation; respawnIndex = Index;
            AudioManager.Play("Checkpoint"); hud.Big("CHECKPOINT", UIKit.Green, 1f, 90, -40); Car.AddNitro(.2f);
        }

        public void Crash(bool free = false)
        {
            if (!Playing || respawning) return;
            respawning = true;
            if (!free) { Deaths++; Lives--; } else Resets++;
            Car.InputEnabled = false;
            GameAssets.Burst(GameAssets.I.crashBurst, Car.transform.position, Quaternion.identity);
            AudioManager.Play("Crash"); cam.Shake(1f);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Save.Vibrate) Handheld.Vibrate();
#endif
            hud.RefreshLives();
            StartCoroutine(Lives > 0 ? Respawn() : Fail());
        }

        IEnumerator Respawn()
        {
            hud.Big(Save.T("ADUH!", "OUCH!"), UIKit.Red, .9f);
            yield return new WaitForSeconds(.75f);
            hud.Flash();
            Car.Teleport(respawnPos, respawnRot);
            Index = respawnIndex;
            cam.Snap();
            yield return new WaitForSeconds(.25f);
            Car.InputEnabled = true; respawning = false;
        }

        IEnumerator Fail()
        {
            Playing = false;
            yield return new WaitForSeconds(.9f);
            AudioManager.Play("Fail");
            hud.ShowFail(!revived);
        }

        /// <summary>Continue from the last checkpoint after a rewarded ad (once per run).</summary>
        public void Revive()
        {
            revived = true; Lives = GameConfig.ReviveLives; Playing = true;
            hud.HideWindow(); hud.RefreshLives();
            StartCoroutine(Respawn());
        }

        public void Finish()
        {
            if (!Playing) return;
            Playing = false; Finished = true;
            Car.InputEnabled = false; Car.Parking = true;
            StartCoroutine(FinishRoutine());
        }

        IEnumerator FinishRoutine()
        {
            Vector3 p = Car.transform.position;
            GameAssets.Burst(GameAssets.I.confetti, p + Car.transform.right * 4, Quaternion.identity);
            GameAssets.Burst(GameAssets.I.confetti, p - Car.transform.right * 4, Quaternion.identity);
            AudioManager.Play("Win");
            hud.Big("FINISH!", UIKit.Yellow, 1.6f);
            Time.timeScale = .35f;
            yield return new WaitForSecondsRealtime(.8f);
            Time.timeScale = 1; cam.Orbit = true;

            // One star each: finishing, beating par, and grabbing 70% of the coins.
            bool fast = Clock <= parTime, rich = coins.Collected >= coins.Total * .7f;
            int stars = 1 + (fast ? 1 : 0) + (rich ? 1 : 0);
            bool first = Save.Stars(level) == 0;
            int bonus = (first ? 100 + level * 10 : 30) + stars * 20 + StuntScore / 20;
            Save.Coins += bonus;
            Save.SetStars(level, stars);
            bool record = Save.SetBestTime(level, Clock);
            if (level < GameConfig.LevelCount && Save.Unlocked <= level) Save.Unlocked = level + 1;
            PlayerPrefs.Save();
            yield return new WaitForSecondsRealtime(1f);
            Visual.Mute();
            hud.ShowResult(stars, fast, rich, bonus, record);
        }

        void OnDestroy() { if (I == this) I = null; }
        void OnApplicationPause(bool p) { if (p) { PlayerPrefs.Save(); if (Playing) hud.Pause(); } }
    }
}
