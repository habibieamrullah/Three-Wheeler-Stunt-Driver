using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MadBajaj
{
    /// <summary>Title screen, level select, garage and settings, on top of a 3D showroom.</summary>
    public class MainMenu : MonoBehaviour
    {
        public Transform cam, homeView, garageView;
        public BajajVisual showcase;
        public Transform turntable;

        RectTransform root, page;
        int preview;
        Transform view;
        static string T(string id, string en) => Save.T(id, en);
        static readonly Color[] SkinColors = { UIKit.Hex(0x4A9BEA), UIKit.Hex(0xFF7A1A), UIKit.Hex(0xE8303A), UIKit.Hex(0x3CCB55), UIKit.Hex(0xFF62B8), UIKit.Hex(0x8E44E0), UIKit.Hex(0x3A3F48), UIKit.Hex(0xFFC21A) };

        void Start()
        {
            root = UIKit.Canvas("MenuCanvas");
            preview = Save.Skin;
            showcase.ApplySkin(preview);
            view = homeView;
            cam.SetPositionAndRotation(view.position, view.rotation);
            AudioManager.PlayMusic("Music_Menu");
            AdsManager.ShowBanner(true);
            Home();
        }

        void Update()
        {
            turntable.Rotate(0, 22f * Time.deltaTime, 0);
            float k = 1 - Mathf.Exp(-Time.deltaTime * 4f);
            cam.position = Vector3.Lerp(cam.position, view.position + new Vector3(Mathf.Sin(Time.time * .5f), Mathf.Sin(Time.time * .7f) * .5f, 0) * .08f, k);
            cam.rotation = Quaternion.Slerp(cam.rotation, view.rotation, k);
            if (Input.GetKeyDown(KeyCode.Escape)) { if (view == homeView && isHome) Application.Quit(); else Home(); }
        }

        bool isHome;
        RectTransform Page(Transform v)
        {
            if (page) Destroy(page.gameObject);
            isHome = false; view = v;
            return page = UIKit.Stretch(UIKit.Rect("Page", root));
        }

        void Header(string title)
        {
            UIKit.Button(page, null, "arrow", UIKit.Red, Home).RT().Place(0, 1, 34, -26, 120, 120);
            var t = UIKit.Text(page, title, 84, UIKit.Yellow, TextAlignmentOptions.Left); t.rectTransform.Place(0, 1, 184, -34, 900, 110);
            UIKit.CoinPill(page).RT().Place(1, 1, -40, -42, 300, 84);
        }

        // ------------------------------------------------------------------
        public void Home()
        {
            Page(homeView); isHome = true;
            if (preview != Save.Skin) { preview = Save.Skin; showcase.ApplySkin(preview); }
            var title = UIKit.Rect("Title", page).Place(0, 1, 70, -60, 900, 330); title.localEulerAngles = new Vector3(0, 0, 4);
            var a = UIKit.Text(title, "MAD", 190, UIKit.Yellow, TextAlignmentOptions.Left); a.rectTransform.Place(0, 1, 0, 0, 800, 190);
            var b = UIKit.Text(title, "BAJAJ", 240, UIKit.Orange, TextAlignmentOptions.Left); b.rectTransform.Place(0, 1, 40, -138, 900, 230);
            var s = UIKit.Text(page, T("STUNT GILA RODA TIGA!", "CRAZY THREE-WHEEL STUNTS!"), 46, Color.white, TextAlignmentOptions.Left); s.rectTransform.Place(0, 1, 110, -430, 900, 60);
            UIKit.Pop(title); UIKit.Pop(s, .15f);

            var play = UIKit.Button(page, T("MAIN", "PLAY"), "play", UIKit.Green, () => SceneFader.Load(GameConfig.SceneOf(Save.Unlocked)), 92);
            play.RT().Place(0, 0, 100, 330, 600, 190); play.pulse = true;
            UIKit.Button(page, "LEVEL", "levels", UIKit.Blue, Levels, 52).RT().Place(0, 0, 100, 170, 290, 135);
            UIKit.Button(page, T("GARASI", "GARAGE"), "garage", UIKit.Purple, Garage, 52).RT().Place(0, 0, 410, 170, 290, 135);

            UIKit.CoinPill(page).RT().Place(1, 1, -170, -42, 300, 84);
            UIKit.Button(page, null, "gear", UIKit.Blue, Settings).RT().Place(1, 1, -34, -26, 116, 116);
            var stars = UIKit.Img(page, "round", UIKit.Navy.Alpha(.8f)); stars.rectTransform.Place(1, 1, -490, -42, 230, 84);
            UIKit.Img(stars.transform, "star", UIKit.Yellow).rectTransform.Place(0, .5f, 12, 0, 62, 62);
            var st = UIKit.Text(stars.transform, Save.TotalStars + "/" + GameConfig.LevelCount * 3, 42, Color.white); UIKit.Stretch(st.rectTransform); st.rectTransform.offsetMin = new Vector2(70, 0);

            FreeCoins(page).RT().Place(1, 1, -34, -168, 400, 110);
        }

        UIButton FreeCoins(Transform parent)
        {
            var b = UIKit.Button(parent, T("GRATIS +", "FREE +") + GameConfig.FreeCoinsReward, "video", UIKit.Orange, null, 48);
            b.gameObject.AddComponent<RewardGate>().Init(b);
            b.onClick = () => AdsManager.ShowRewarded(ok => { if (ok) { Save.Coins += GameConfig.FreeCoinsReward; PlayerPrefs.Save(); AudioManager.Play("Unlock"); } });
            return b;
        }

        // ------------------------------------------------------------------
        public void Levels()
        {
            Page(homeView);
            var dim = UIKit.Img(page, null, UIKit.Navy.Alpha(.72f), true); UIKit.Stretch(dim.rectTransform, -400);
            Header(T("PILIH LEVEL", "SELECT LEVEL"));
            Color[] tint = { UIKit.Orange, UIKit.Blue, UIKit.Purple, UIKit.Red };
            for (int w = 0; w < 4; w++)
            {
                float y = -170 - w * 188;
                var name = UIKit.Card(page, Color.Lerp(tint[w], Color.black, .15f)); name.rectTransform.Place(.5f, 1, -640, y, 360, 168);
                var nt = UIKit.Text(name.transform, GameConfig.WorldName(w), 46, Color.white); UIKit.Stretch(nt.rectTransform, 16);
                nt.textWrappingMode = TextWrappingModes.Normal;
                for (int i = 0; i < GameConfig.LevelsPerWorld; i++)
                {
                    int lv = w * GameConfig.LevelsPerWorld + i + 1;
                    bool open = lv <= Save.Unlocked;
                    var b = UIKit.Button(page, null, null, open ? tint[w] : UIKit.Cell, open ? () => SceneFader.Load(GameConfig.SceneOf(lv)) : (Action)null);
                    b.RT().Place(.5f, 1, -330 + i * 230, y, 214, 168);
                    b.Interactable = open; b.pulse = lv == Save.Unlocked;
                    if (!open) { UIKit.Img(b.face.transform, "lock", UIKit.Grey).rectTransform.Place(.5f, .5f, 0, 0, 76, 76); continue; }
                    var n = UIKit.Text(b.face.transform, lv.ToString(), 82, Color.white); n.rectTransform.Place(.5f, 1, 0, -6, 200, 96);
                    for (int s = 0; s < 3; s++) UIKit.Img(b.face.transform, "star", s < Save.Stars(lv) ? UIKit.Yellow : UIKit.Navy.Alpha(.55f)).rectTransform.Place(.5f, 0, (s - 1) * 54, 10, 50, 50);
                }
            }
        }

        // ------------------------------------------------------------------
        public void Garage()
        {
            Page(garageView);
            Header(T("GARASI", "GARAGE"));

            var panel = UIKit.Card(page, UIKit.Panel); panel.rectTransform.Place(1, 1, -40, -160, 560, 520);
            for (int i = 0; i < 3; i++)
            {
                int k = i, lv = Save.Upgrade(i); bool max = lv >= GameConfig.MaxUpgrade; int cost = GameConfig.UpgradeCost(lv);
                var row = UIKit.Img(panel.transform, "round", UIKit.Cell); row.rectTransform.Place(.5f, 1, 0, -22 - i * 160, 516, 148);
                var n = UIKit.Text(row.transform, GameConfig.UpgradeName(i), 44, Color.white, TextAlignmentOptions.Left); n.rectTransform.Place(0, 1, 24, -14, 260, 56);
                for (int p = 0; p < GameConfig.MaxUpgrade; p++) UIKit.Img(row.transform, "round", p < lv ? UIKit.Yellow : UIKit.Navy).rectTransform.Place(0, 0, 24 + p * 52, 26, 44, 34);
                var b = UIKit.Button(row.transform, max ? "MAX" : cost.ToString(), max ? null : "coin", max ? UIKit.Grey : Save.Coins >= cost ? UIKit.Green : UIKit.Grey, () =>
                {
                    if (max || Save.Coins < cost) { AudioManager.Play("Fail", .4f, 1.6f); return; }
                    Save.Coins -= cost; Save.SetUpgrade(k, lv + 1); PlayerPrefs.Save(); AudioManager.Play("Unlock"); Garage();
                }, 42);
                b.RT().Place(1, .5f, -18, 0, 196, 108);
            }

            var strip = UIKit.Card(page, UIKit.Panel); strip.rectTransform.Place(.5f, 0, 0, 150, 1180, 150);
            for (int i = 0; i < SkinColors.Length; i++)
            {
                int k = i;
                var b = UIKit.Button(strip.transform, null, null, SkinColors[i], () => { preview = k; showcase.ApplySkin(k); Garage(); });
                b.RT().Place(0, .5f, 24 + i * 143, 4, 130, 112);
                if (i == preview) { var o = UIKit.Img(b.transform, "check", Color.white); UIKit.Stretch(o.rectTransform, 26); }
                else if (!Save.OwnsSkin(i)) { var o = UIKit.Img(b.transform, "lock", Color.white.Alpha(.85f)); UIKit.Stretch(o.rectTransform, 28); }
            }

            var name = UIKit.Text(page, GameConfig.SkinName(preview), 60, Color.white); name.rectTransform.Place(.5f, 0, -300, 322, 560, 80);
            bool own = Save.OwnsSkin(preview), used = Save.Skin == preview; int price = GameConfig.SkinPrices[preview];
            var act = UIKit.Button(page, used ? T("DIPAKAI", "EQUIPPED") : own ? T("PAKAI", "USE") : price.ToString(), used ? "check" : own ? null : "coin",
                used ? UIKit.Grey : own || Save.Coins >= price ? UIKit.Green : UIKit.Grey, () =>
            {
                if (used) return;
                if (!own)
                {
                    if (Save.Coins < price) { AudioManager.Play("Fail", .4f, 1.6f); return; }
                    Save.Coins -= price; Save.OwnSkin(preview); AudioManager.Play("Unlock");
                }
                Save.Skin = preview; PlayerPrefs.Save(); Garage();
            }, 54);
            act.RT().Place(.5f, 0, 200, 312, 380, 116);
            FreeCoins(page).RT().Place(0, 1, 40, -180, 400, 116);
        }

        // ------------------------------------------------------------------
        void Settings()
        {
            Page(homeView);
            var dim = UIKit.Img(page, null, UIKit.Navy.Alpha(.72f), true); UIKit.Stretch(dim.rectTransform, -400);
            Header(T("PENGATURAN", "SETTINGS"));
            var card = UIKit.Card(page, UIKit.Panel); card.rectTransform.Place(.5f, .5f, 0, 20, 900, 660);
            float y = -40;
            void Toggle(string name, string icon, Func<bool> get, Action<bool> set, string on, string off)
            {
                var row = UIKit.Img(card.transform, "round", UIKit.Cell); row.rectTransform.Place(.5f, 1, 0, y, 820, 112);
                UIKit.Img(row.transform, icon, UIKit.Yellow).rectTransform.Place(0, .5f, 28, 0, 64, 64);
                var l = UIKit.Text(row.transform, name, 48, Color.white, TextAlignmentOptions.Left); UIKit.Stretch(l.rectTransform); l.rectTransform.offsetMin = new Vector2(120, 0);
                UIKit.Button(row.transform, get() ? on : off, null, get() ? UIKit.Green : UIKit.Grey, () => { set(!get()); PlayerPrefs.Save(); Settings(); }, 42).RT().Place(1, .5f, -18, 0, 260, 88);
                y -= 122;
            }
            Toggle(T("MUSIK", "MUSIC"), "sound", () => Save.Music, v => { Save.Music = v; AudioManager.RefreshMute(); }, "ON", "OFF");
            Toggle(T("SUARA", "SOUND"), "sound", () => Save.Sfx, v => Save.Sfx = v, "ON", "OFF");
            Toggle(T("GETAR", "VIBRATION"), "bolt", () => Save.Vibrate, v => Save.Vibrate = v, "ON", "OFF");
            Toggle(T("BAHASA", "LANGUAGE"), "gear", () => Save.Indonesian, v => Save.Indonesian = v, "INDONESIA", "ENGLISH");
            if (AdsManager.PrivacyOptionsRequired)
                UIKit.Button(card.transform, T("PRIVASI IKLAN", "AD PRIVACY"), null, UIKit.Blue, AdsManager.ShowPrivacyOptions, 40).RT().Place(.5f, 1, 0, y, 500, 92);
        }
    }
}
