using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MadBajaj
{
    /// <summary>In-level UI: driving controls, status bar, stunt pop-ups, pause, fail and result windows.</summary>
    public class Hud : MonoBehaviour
    {
        GameManager gm;
        RectTransform root, controls, window;
        UIButton left, right, gas, stunt, nitro;
        Image nitroFill, progressFill, speedFill, flash;
        RectTransform progressPin;
        TextMeshProUGUI clock, coinText, speedText, hintText, stuntLabel;
        Image[] hearts;
        Image hintBox;
        float hintTime; bool paused;

        /// <summary>When set, replaces player input (automated tests).</summary>
        public static Action<BajajController> Driver;

        static string T(string id, string en) => Save.T(id, en);

        public void Build(GameManager manager)
        {
            gm = manager;
            root = UIKit.Canvas("HudCanvas");
            flash = UIKit.Img(root.parent, null, Color.white.Alpha(0)); UIKit.Stretch(flash.rectTransform);
            controls = UIKit.Stretch(UIKit.Rect("Controls", root));

            // --- top bar
            var pause = UIKit.Button(root, null, "pause", UIKit.Blue, Pause); pause.RT().Place(0, 1, 30, -26, 110, 110);
            var hp = UIKit.Img(root, "round", UIKit.Navy.Alpha(.7f)); hp.rectTransform.Place(0, 1, 160, -36, 260, 86);
            hearts = new Image[GameConfig.Lives];
            for (int i = 0; i < hearts.Length; i++) { hearts[i] = UIKit.Img(hp.transform, "heart", UIKit.Red); hearts[i].rectTransform.Place(0, .5f, 22 + i * 74, 0, 64, 64); }

            var bar = UIKit.Img(root, "round", UIKit.Navy.Alpha(.7f)); bar.rectTransform.Place(.5f, 1, 0, -44, 640, 40);
            progressFill = UIKit.Img(bar.transform, "round", UIKit.Green);
            progressFill.rectTransform.anchorMin = Vector2.zero; progressFill.rectTransform.anchorMax = new Vector2(0, 1); progressFill.rectTransform.offsetMin = Vector2.one * 7; progressFill.rectTransform.offsetMax = Vector2.one * -7;
            progressPin = UIKit.Img(bar.transform, "bolt", UIKit.Yellow).rectTransform; progressPin.anchorMin = progressPin.anchorMax = new Vector2(0, .5f); progressPin.sizeDelta = new Vector2(58, 58);
            var lv = UIKit.Text(root, "LEVEL " + gm.level, 34, Color.white, TextAlignmentOptions.Left); lv.rectTransform.Place(.5f, 1, -210, -88, 220, 50);
            clock = UIKit.Text(root, "0.0", 44, Color.white, TextAlignmentOptions.Right); clock.rectTransform.Place(.5f, 1, 210, -88, 220, 50);

            var cp = UIKit.Img(root, "round", UIKit.Navy.Alpha(.7f)); cp.rectTransform.Place(1, 1, -30, -36, 270, 86);
            var ci = UIKit.Img(cp.transform, "coin", Color.white); ci.rectTransform.Place(0, .5f, 12, 0, 66, 66);
            coinText = UIKit.Text(cp.transform, "0/" + gm.coins.Total, 44, UIKit.Yellow); UIKit.Stretch(coinText.rectTransform); coinText.rectTransform.offsetMin = new Vector2(78, 0);

            // --- driving controls: steering under the left thumb, pedals under the right one
            left = Pad(null, "arrow", 0, 46, 46, 230, UIKit.Navy); right = Pad(null, "arrow", 0, 300, 46, 230, UIKit.Navy);
            right.icon.rectTransform.localScale = new Vector3(-1, 1, 1);
            gas = Pad("GAS", "play", 1, -46, 46, 260, UIKit.Green); gas.icon.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
            stunt = Pad(T("REM", "BRAKE"), "flip", 1, -330, 46, 205, UIKit.Red); stuntLabel = stunt.label;
            nitro = Pad("NITRO", "bolt", 1, -58, 330, 205, UIKit.Orange);
            nitroFill = UIKit.Img(nitro.transform, "ring", UIKit.Yellow); UIKit.Stretch(nitroFill.rectTransform, -14);
            nitroFill.type = Image.Type.Filled; nitroFill.fillMethod = Image.FillMethod.Radial360; nitroFill.fillOrigin = 2; nitroFill.fillClockwise = true;

            // --- speedometer
            var sp = UIKit.Rect("Speed", root); sp.Place(.5f, 0, 0, 24, 300, 120);
            speedText = UIKit.Text(sp, "0", 84, Color.white, TextAlignmentOptions.Right); speedText.rectTransform.Place(.5f, 0, -55, 24, 180, 90);
            var u = UIKit.Text(sp, "KM/H", 32, UIKit.Yellow, TextAlignmentOptions.Left); u.rectTransform.Place(.5f, 0, 92, 34, 100, 50);
            var sb = UIKit.Img(sp, "round", UIKit.Navy.Alpha(.7f)); sb.rectTransform.Place(.5f, 0, 0, 0, 280, 22);
            speedFill = UIKit.Img(sb.transform, "round", UIKit.Orange); speedFill.rectTransform.anchorMin = Vector2.zero; speedFill.rectTransform.offsetMin = Vector2.one * 4; speedFill.rectTransform.offsetMax = Vector2.one * -4;

            hintBox = UIKit.Img(root, "round", UIKit.Navy.Alpha(.85f)); hintBox.rectTransform.Place(.5f, 1, 0, -170, 980, 100);
            hintText = UIKit.Text(hintBox.transform, "", 42, Color.white); UIKit.Stretch(hintText.rectTransform, 14); hintText.enableAutoSizing = true; hintText.fontSizeMin = 20; hintText.fontSizeMax = 42;
            hintBox.gameObject.SetActive(false);
            RefreshLives();
        }

        UIButton Pad(string label, string icon, float side, float x, float y, float size, Color c)
        {
            var img = UIKit.Img(controls, "circle", c.Alpha(.62f), true);
            var b = img.gameObject.AddComponent<UIButton>(); b.face = img; b.hold = true;
            b.icon = UIKit.Img(img.transform, icon, Color.white); UIKit.Stretch(b.icon.rectTransform, size * .27f);
            if (label != null)
            {
                b.icon.rectTransform.offsetMin += Vector2.up * size * .1f; b.icon.rectTransform.offsetMax += Vector2.up * size * .06f;
                b.label = UIKit.Text(img.transform, label, size * .16f, Color.white); b.label.rectTransform.Place(.5f, 0, 0, size * .1f, size, size * .2f);
            }
            var ring = UIKit.Img(img.transform, "ring", Color.white.Alpha(.55f)); UIKit.Stretch(ring.rectTransform);
            b.RT().Place(side, 0, x, y, size, size);
            return b;
        }

        void Update()
        {
            var car = gm.Car;
            bool air = !car.Grounded && car.AirTime > .12f;
            if (Driver != null) Driver(car);
            else ReadInput(car);
            stuntLabel.text = air ? "STUNT!" : T("REM", "BRAKE");
            stunt.face.color = (air ? UIKit.Purple : UIKit.Red).Alpha(air ? .9f : .62f);
            stunt.pulse = air;

            if (Input.GetKeyDown(KeyCode.Escape)) { if (paused) Resume(); else Pause(); }

            nitroFill.fillAmount = car.NitroFuel;
            clock.text = gm.Clock.ToString("0.0"); clock.color = gm.Clock > gm.parTime ? UIKit.Red : Color.white;
            progressFill.rectTransform.anchorMax = new Vector2(Mathf.Max(.05f, gm.Progress), 1);
            progressPin.anchorMin = progressPin.anchorMax = new Vector2(gm.Progress, .5f); progressPin.anchoredPosition = Vector2.zero;
            float kmh = car.Body.linearVelocity.magnitude * 3.6f;
            speedText.text = Mathf.RoundToInt(kmh).ToString();
            speedFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(kmh / 150f, .06f, 1), 1);
            if (flash.color.a > 0) flash.color = Color.white.Alpha(flash.color.a - Time.unscaledDeltaTime * 2.5f);
            if (hintTime > 0 && (hintTime -= Time.deltaTime) <= 0) hintBox.gameObject.SetActive(false);
        }

        void ReadInput(BajajController car)
        {
            float s = (right.Held ? 1 : 0) - (left.Held ? 1 : 0) + Input.GetAxisRaw("Horizontal");
            bool brake = stunt.Held || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            bool go = gas.Held || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            car.NitroHeld = nitro.Held || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            // Digital buttons ramp quickly instead of snapping, which keeps taps precise.
            car.Steer = Mathf.MoveTowards(car.Steer, Mathf.Clamp(s, -1, 1), Time.deltaTime * (Mathf.Abs(s) < .1f ? 9f : 5.5f));
            car.Stunt = brake;
            car.Throttle = brake ? -1 : (go || car.NitroHeld ? 1 : 0);
        }

        // --- feedback -------------------------------------------------------
        public void Big(string s, Color c, float life, float size = 170, float y = 130)
        {
            var t = UIKit.Text(root, s, size, c); t.rectTransform.Place(.5f, .5f, 0, y, 1400, 220);
            t.gameObject.AddComponent<FloatText>().life = life;
        }

        FloatText lastStunt;
        public void Stunt(string name, int points, Color c)
        {
            if (lastStunt) Destroy(lastStunt.gameObject);
            var t = UIKit.Text(root, name + "\n<size=70%><color=#FFFFFF>+" + points + "</color></size>", 100, c);
            t.rectTransform.Place(.5f, .5f, 0, 190, 1400, 240); t.rectTransform.localEulerAngles = new Vector3(0, 0, 4);
            lastStunt = t.gameObject.AddComponent<FloatText>(); lastStunt.life = 1.6f;
        }

        public void Hint(string s) { hintText.text = s; hintTime = 5f; hintBox.gameObject.SetActive(true); }
        public void Flash() => flash.color = Color.white.Alpha(.8f);
        public void CoinTick() => coinText.text = gm.coins.Collected + "/" + gm.coins.Total;
        public void RefreshLives() { for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < gm.Lives ? UIKit.Red : UIKit.Grey.Alpha(.45f); }

        // --- windows --------------------------------------------------------
        RectTransform Window(string title, Color color, float w, float h)
        {
            CloseWindow();
            controls.gameObject.SetActive(false); hintBox.gameObject.SetActive(false);
            window = UIKit.Stretch(UIKit.Rect("Window", root));
            var dim = UIKit.Img(window, null, UIKit.Navy.Alpha(.62f), true); UIKit.Stretch(dim.rectTransform, -400);
            var card = UIKit.Card(window, UIKit.Panel, true); card.rectTransform.Place(.5f, .5f, 0, -20, w, h);
            var head = UIKit.Card(card.transform, color); head.rectTransform.Place(.5f, 1, 0, 58, w * .72f, 124);
            var t = UIKit.Text(head.transform, title, 72, Color.white); UIKit.Stretch(t.rectTransform);
            UIKit.Pop(card);
            return card.rectTransform;
        }

        void CloseWindow() { if (window) Destroy(window.gameObject); window = null; }

        public void HideWindow() { CloseWindow(); controls.gameObject.SetActive(true); }

        public void Pause()
        {
            if (paused || !gm.Playing) return;
            paused = true; Time.timeScale = 0; AudioListener.pause = true;
            var w = Window(T("JEDA", "PAUSED"), UIKit.Blue, 760, 640);
            UIKit.Button(w, T("LANJUT", "RESUME"), "play", UIKit.Green, Resume, 60).RT().Place(.5f, 1, 0, -100, 560, 140);
            UIKit.Button(w, T("ULANGI", "RESTART"), "restart", UIKit.Orange, () => Leave(GameConfig.SceneOf(gm.level)), 54).RT().Place(.5f, 1, 0, -262, 560, 130);
            UIKit.Button(w, "MENU", "home", UIKit.Red, () => Leave("MainMenu"), 54).RT().Place(.5f, 1, 0, -414, 560, 130);
        }

        void Resume()
        {
            if (!paused) return;
            paused = false; CloseWindow(); controls.gameObject.SetActive(true); Time.timeScale = 1; AudioListener.pause = false;
        }

        void Leave(string scene) { AudioListener.pause = false; SceneFader.Load(scene); }

        public void ShowFail(bool canRevive)
        {
            var w = Window(T("GAGAL!", "CRASHED!"), UIKit.Red, 820, canRevive ? 640 : 500);
            var p = UIKit.Text(w, T("Sudah jalan ", "You made it ") + Mathf.RoundToInt(gm.Progress * 100) + "%", 54, Color.white); p.rectTransform.Place(.5f, 1, 0, -92, 700, 80);
            float y = -190;
            if (canRevive)
            {
                var b = UIKit.Button(w, T("LANJUT +2 NYAWA", "CONTINUE +2 LIVES"), "video", UIKit.Green, null, 50); b.RT().Place(.5f, 1, 0, y, 640, 140);
                RewardButton(b, gm.Revive);
                y -= 165;
            }
            UIKit.Button(w, T("ULANGI", "RETRY"), "restart", UIKit.Orange, () => AdsManager.Break(() => Leave(GameConfig.SceneOf(gm.level))), 50).RT().Place(.5f, 1, -165, y, 310, 130);
            UIKit.Button(w, "MENU", "home", UIKit.Blue, () => AdsManager.Break(() => Leave("MainMenu")), 50).RT().Place(.5f, 1, 165, y, 310, 130);
        }

        /// <summary>Wires a "watch ad" button: greyed out until an ad is loaded, one use only.</summary>
        void RewardButton(UIButton b, Action reward)
        {
            b.gameObject.AddComponent<RewardGate>().Init(b);
            b.onClick = () => { b.Interactable = false; AdsManager.ShowRewarded(ok => { if (!b) return; if (ok) reward(); else b.Interactable = true; }); };
        }

        public void ShowResult(int stars, bool fast, bool rich, int bonus, bool record)
        {
            var w = Window(T("MANTAP!", "AWESOME!"), UIKit.Orange, 1040, 850);
            for (int i = 0; i < 3; i++)
            {
                float s = i == 1 ? 210 : 165;
                var bg = UIKit.Img(w, "star", UIKit.Navy); bg.rectTransform.Place(.5f, 1, (i - 1) * 215, i == 1 ? -80 : -108, s, s);
                if (i >= stars) continue;
                var st = UIKit.Img(bg.transform, "star", UIKit.Yellow); UIKit.Stretch(st.rectTransform, 8);
                var pop = st.gameObject.AddComponent<PopIn>(); pop.delay = .35f + i * .28f; pop.sound = "Star";
            }
            Row(w, -310, fast, T("Waktu ", "Time ") + gm.Clock.ToString("0.0") + "s", record ? T("REKOR BARU!", "NEW RECORD!") : T("target ", "target ") + gm.parTime.ToString("0") + "s");
            Row(w, -388, rich, T("Koin ", "Coins ") + gm.coins.Collected + "/" + gm.coins.Total, T("target 70%", "target 70%"));
            Row(w, -466, gm.StuntCount > 0, "Stunt x" + gm.StuntCount, gm.StuntScore + T(" poin", " pts"));

            int earned = bonus + gm.coins.Collected;
            var coin = UIKit.Img(w, "coin", Color.white); coin.rectTransform.Place(0, 0, 80, 186, 84, 84);
            var total = UIKit.Text(w, "+" + earned, 70, UIKit.Yellow, TextAlignmentOptions.Left); total.rectTransform.Place(0, 0, 180, 184, 280, 90);
            var dbl = UIKit.Button(w, T("KOIN x2", "COINS x2"), "video", UIKit.Purple, null, 50); dbl.RT().Place(1, 0, -70, 172, 440, 118); dbl.pulse = true;
            RewardButton(dbl, () => { Save.Coins += earned; total.text = "+" + earned * 2; AudioManager.Play("Unlock"); dbl.gameObject.SetActive(false); });

            UIKit.Button(w, null, "home", UIKit.Blue, () => AdsManager.Break(() => Leave("MainMenu"))).RT().Place(0, 0, 70, 34, 124, 124);
            UIKit.Button(w, null, "restart", UIKit.Orange, () => AdsManager.Break(() => Leave(GameConfig.SceneOf(gm.level)))).RT().Place(0, 0, 212, 34, 124, 124);
            bool last = gm.level >= GameConfig.LevelCount;
            var next = UIKit.Button(w, last ? "MENU" : T("LANJUT", "NEXT"), last ? "home" : "play", UIKit.Green, () => AdsManager.Break(() => Leave(last ? "MainMenu" : GameConfig.SceneOf(gm.level + 1))), 64);
            next.RT().Place(1, 0, -70, 34, 614, 124); next.pulse = true;
        }

        static void Row(Transform w, float y, bool ok, string a, string b)
        {
            var r = UIKit.Img(w, "round", UIKit.Cell); r.rectTransform.Place(.5f, 1, 0, y, 900, 70);
            UIKit.Img(r.transform, ok ? "check" : "star", ok ? UIKit.Green : UIKit.Grey).rectTransform.Place(0, .5f, 22, 0, 44, 44);
            var l = UIKit.Text(r.transform, a, 40, Color.white, TextAlignmentOptions.Left); UIKit.Stretch(l.rectTransform); l.rectTransform.offsetMin = new Vector2(88, 0);
            var m = UIKit.Text(r.transform, b, 36, UIKit.Yellow, TextAlignmentOptions.Right); UIKit.Stretch(m.rectTransform); m.rectTransform.offsetMax = new Vector2(-28, 0);
        }
    }
}
