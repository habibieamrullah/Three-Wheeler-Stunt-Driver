using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MadBajaj.EditorTools
{
    /// <summary>Raw renders for the app icon and Google Play graphics, and the launcher icon settings.</summary>
    public static class StoreArt
    {
        const string Out = "Builds/StoreRaw/", Icons = "Assets/_Game/Art/Icon/";

        public static void Render()
        {
            Directory.CreateDirectory(Out);
            Cars(); Backdrops();
            Debug.Log("PROBE store art done");
        }

        static void Shoot(Camera cam, int w, int h, string name)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt; for (int i = 0; i < 3; i++) cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null; File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); rt.Release();
        }

        /// <summary>The bajaj alone on a transparent background.</summary>
        static void Cars()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.95f, .95f, 1); RenderSettings.ambientEquatorColor = new Color(.7f, .68f, .75f); RenderSettings.ambientGroundColor = new Color(.6f, .45f, .4f);
            void Sun(float x, float y, float i, Color c) { var l = new GameObject("L").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = i; l.color = c; l.transform.eulerAngles = new Vector3(x, y, 0); }
            Sun(35, 20, 1.5f, new Color(1, .96f, .88f));
            var prefab = AssetDatabase.FindAssets("BajajDisplay t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>).First(g => g);
            var car = Object.Instantiate(prefab);
            foreach (var t in car.GetComponentsInChildren<TrailRenderer>()) t.enabled = false;
            foreach (var p in car.GetComponentsInChildren<ParticleSystem>()) p.gameObject.SetActive(false);
            var cam = new GameObject("C").AddComponent<Camera>(); cam.transform.position = new Vector3(0, 0, -8); cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var poses = new (string, Vector3)[] { ("hero", new Vector3(-16, 148, -10)), ("heroR", new Vector3(-16, 212, 10)), ("front", new Vector3(-10, 165, -8)), ("rear", new Vector3(-22, 35, 12)), ("flip", new Vector3(-50, 125, -15)) };
            foreach (var skin in new[] { "Blue", "Orange", "Red" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(Kit.Root + "/Materials/Skin_" + skin + ".mat");
                foreach (var r in car.GetComponent<BajajVisual>().painted) r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray();
                foreach (var (n, e) in poses) { car.transform.rotation = Quaternion.Euler(e); car.transform.position = -(car.transform.rotation * new Vector3(0, 1.05f, .1f)); Shoot(cam, 1536, 1536, $"car_{skin}_{n}"); }
            }
        }

        /// <summary>Empty views along the road in each world.</summary>
        static void Backdrops()
        {
            foreach (int lv in new[] { 3, 5, 8, 13, 18 })
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/" + GameConfig.SceneOf(lv) + ".unity");
                var path = Object.FindAnyObjectByType<TrackPath>(); var cam = Camera.main; cam.fieldOfView = 62;
                for (int k = 1; k <= 7; k++)
                {
                    float d = path.distance[path.distance.Length - 1] * k / 8f; Vector3 a = path.At(d), b = path.At(d + 30);
                    cam.transform.position = a + Vector3.up * 3.2f; cam.transform.LookAt(b + Vector3.up * 4.5f); Shoot(cam, 2048, 1000, $"bg_L{lv:00}_{k}");
                }
            }
        }

        /// <summary>Launcher icon: legacy, round and adaptive (foreground + background layers).</summary>
        public static void ApplyIcons()
        {
            Texture2D Tex(string n)
            {
                string p = Icons + n + ".png"; var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti) return null;
                if (ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            Texture2D full = Tex("Icon"), back = Tex("IconBack"), fore = Tex("IconFore"); if (!full || !back || !fore) { Debug.LogWarning("Icon art missing"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var i in icons) { if (i.maxLayerCount >= 2) i.SetTextures(back, fore); else i.SetTextures(full); }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons); Debug.Log($"PROBE icon {kind} x{icons.Length}");
            }
        }
    }
}
