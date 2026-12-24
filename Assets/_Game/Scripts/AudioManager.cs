using UnityEngine;

namespace MadBajaj
{
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;
        AudioSource music;
        AudioSource[] pool;
        int next;

        static AudioManager I
        {
            get
            {
                if (instance) return instance;
                var go = new GameObject("Audio");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AudioManager>();
                instance.music = go.AddComponent<AudioSource>();
                instance.music.loop = true;
                instance.music.volume = 0.42f;
                instance.pool = new AudioSource[8];
                for (int i = 0; i < 8; i++) { instance.pool[i] = go.AddComponent<AudioSource>(); instance.pool[i].playOnAwake = false; }
                return instance;
            }
        }

        public static void PlayMusic(string clip)
        {
            var c = GameAssets.Clip(clip);
            if (I.music.clip != c) { I.music.clip = c; I.music.Play(); }
            I.music.mute = !Save.Music;
        }

        public static void RefreshMute() => I.music.mute = !Save.Music;
        public static void MusicPitch(float p) => I.music.pitch = p;

        public static void Play(string clip, float volume = 1f, float pitch = 1f)
        {
            if (!Save.Sfx) return;
            var c = GameAssets.Clip(clip);
            if (!c) return;
            var s = I.pool[I.next++ % I.pool.Length];
            s.clip = c; s.volume = volume; s.pitch = pitch; s.Play();
        }
    }
}
