#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MadBajaj
{
    /// <summary>
    /// Desktop-only smoke test. "MadBajaj.exe -autotest 1-20 -out results.txt [-shots dir] [-speed 4]" drives every
    /// level with a simple path follower and records whether it can be finished. Not compiled into mobile builds.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        string outFile, shots; int from, to; float speed;
        float stuntHold; bool trick;

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            string range = Arg("-autotest"); if (range == null) return;
            AdsManager.Disabled = true;
            var t = new GameObject("AutoTest").AddComponent<AutoTest>(); DontDestroyOnLoad(t.gameObject);
            var p = range.Split('-'); t.from = int.Parse(p[0]); t.to = int.Parse(p[p.Length - 1]);
            t.outFile = Arg("-out") ?? "autotest.txt"; t.shots = Arg("-shots"); t.speed = float.Parse(Arg("-speed") ?? "4");
            Application.runInBackground = true;
        }

        void Log(string s) { File.AppendAllText(outFile, s + "\n"); Debug.Log("[AutoTest] " + s); }

        IEnumerator Shot(string name)
        {
            if (shots == null) yield break;
            Directory.CreateDirectory(shots);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(shots, name + ".png"));
            yield return null; yield return null;
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(outFile, "ERROR " + m + "\n" + s + "\n"); };
            if (shots != null && from == 1)
            {
                yield return new WaitForSeconds(1.5f); yield return Shot("menu_home");
                var m = FindAnyObjectByType<MainMenu>();
                m.Levels(); yield return new WaitForSeconds(.6f); yield return Shot("menu_levels");
                m.Garage(); yield return new WaitForSeconds(1.5f); yield return Shot("menu_garage");
            }
            Hud.Driver = Drive;
            for (int lv = from; lv <= to; lv++)
            {
                yield return SceneManager.LoadSceneAsync(GameConfig.SceneOf(lv));
                yield return null;
                var gm = GameManager.I; float start = Time.time; int next = 1; bool air = false, fail = false; string deaths = ""; int d = 0;
                Time.timeScale = speed;
                while (!gm.Finished && !fail)
                {
                    if (gm.Playing) Time.timeScale = speed;
                    if (gm.Deaths > d) { d = gm.Deaths; deaths += " " + Mathf.RoundToInt(gm.Progress * gm.path.Length); }
                    if (gm.Lives <= 0 && !gm.Playing) { yield return new WaitForSeconds(1.2f); gm.Revive(); }
                    fail = Time.time - start > 170 || d > 14;
                    if (shots != null && gm.Playing && gm.Progress > next / 6f) { yield return Shot($"L{lv:00}_{next}"); next++; }
                    if (shots != null && !air && gm.Playing && gm.Car.AirTime > .7f) { air = true; yield return Shot($"L{lv:00}_air"); }
                    yield return null;
                }
                Log($"L{lv:00} {(gm.Finished ? "OK  " : "FAIL")} time={gm.Clock:0.0} par={gm.parTime:0} len={gm.path.Length:0} progress={gm.Progress:P0} coins={gm.coins.Collected}/{gm.coins.Total} stunts={gm.StuntCount} score={gm.StuntScore} deaths={gm.Deaths} at[{deaths}]");
                if (shots != null && gm.Finished && lv == from) { yield return new WaitForSecondsRealtime(4f); yield return Shot("result"); }
            }
            Log("DONE"); Application.Quit();
        }

        void Drive(BajajController car)
        {
            var gm = GameManager.I; if (!gm || !gm.Playing) { car.Throttle = car.Steer = 0; car.Stunt = false; return; }
            float at = gm.path.distance[gm.Index], v = car.Body.linearVelocity.magnitude;
            Vector3 aim = gm.path.At(at + 7f + v * .32f);
            foreach (var m in FindObjectsByType<Mover>(FindObjectsSortMode.None)) // pass sweepers along the edge
            {
                if (m.kind != Mover.Kind.Spin) continue;
                Vector3 to = car.transform.InverseTransformPoint(m.transform.position);
                if (to.z > -3f && to.z < 26f && Mathf.Abs(to.x) < 9f) aim += m.transform.parent.right * 3.6f;
            }
            Vector3 local = car.transform.InverseTransformPoint(aim);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            car.Steer = Mathf.Clamp(angle / 16f, -1, 1);
            car.Throttle = Mathf.Abs(angle) > 28f && v > 15f ? -1 : 1;
            car.NitroHeld = false;
            // A backflip whenever the jump is big enough.
            if (car.Grounded) { trick = false; car.Stunt = car.Throttle < 0; }
            else
            {
                if (car.AirTime < .15f && car.Body.linearVelocity.y > 6.5f) trick = true;
                car.Stunt = trick && Mathf.Abs(car.PitchTurned) < 300f;
                if (car.Stunt) car.Steer = 0;
            }
        }
    }
}
#endif
