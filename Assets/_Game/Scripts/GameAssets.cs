using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MadBajaj
{
    /// <summary>Shared references, stored in Resources/GameAssets.asset (built by Tools > Mad Bajaj).</summary>
    public class GameAssets : ScriptableObject
    {
        public TMP_FontAsset font;
        public Sprite[] sprites;
        public AudioClip[] clips;
        public Material[] skins;
        public GameObject bajaj;
        public GameObject coinBurst, landBurst, crashBurst, confetti;

        static GameAssets instance;
        Dictionary<string, Sprite> spriteMap;
        Dictionary<string, AudioClip> clipMap;

        public static GameAssets I => instance != null ? instance : instance = Resources.Load<GameAssets>("GameAssets");

        public static Sprite Sprite(string name)
        {
            if (I.spriteMap == null)
            {
                I.spriteMap = new Dictionary<string, Sprite>();
                foreach (var s in I.sprites) if (s) I.spriteMap[s.name] = s;
            }
            return I.spriteMap.TryGetValue(name, out var r) ? r : null;
        }

        public static AudioClip Clip(string name)
        {
            if (I.clipMap == null)
            {
                I.clipMap = new Dictionary<string, AudioClip>();
                foreach (var c in I.clips) if (c) I.clipMap[c.name] = c;
            }
            return I.clipMap.TryGetValue(name, out var r) ? r : null;
        }

        public static void Burst(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            if (prefab) Destroy(Instantiate(prefab, pos, rot), 4f);
        }
    }
}
