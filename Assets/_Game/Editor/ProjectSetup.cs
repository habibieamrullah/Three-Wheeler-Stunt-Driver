using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace MadBajaj.EditorTools
{
    /// <summary>Tools > Mad Bajaj: regenerates settings, prefabs and scenes, and makes builds.</summary>
    public static class ProjectSetup
    {
        public const string AdMobAndroidAppId = "ca-app-pub-5796843895531667~7332994417";
        public const string Version = "3.0.0";
        /// <summary>Must go up with every upload to Google Play.</summary>
        public const int VersionCode = 5;
        /// <summary>Permanent once the app is uploaded to Google Play.</summary>
        public const string PackageName = "com.ciihuy.madbajaiy";
        const string Gen = Kit.Root + "/";

        [MenuItem("Tools/Mad Bajaj/Rebuild All Levels (overwrites scenes)")]
        static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("Mad Bajaj", "Rebuild every level and the menu? Manual edits in those scenes are lost.", "Rebuild", "Cancel")) All();
        }

        public static void All()
        {
            Directory.CreateDirectory(Gen + "Settings"); Directory.CreateDirectory("Assets/_Game/Resources"); AssetDatabase.Refresh();
            Textures(); var profile = Pipeline(); Player(); AdMob();
            var kit = new Kit(); kit.Build();
            var (car, display) = Bajaj(kit);
            Assets(kit, car);
            AssetDatabase.SaveAssets();
            var gen = new LevelGenerator(kit, profile);
            for (int i = 1; i <= GameConfig.LevelCount; i++) gen.Level(i);
            gen.Menu(display);
            var scenes = new List<EditorBuildSettingsScene> { new("Assets/_Game/Scenes/MainMenu.unity", true) };
            for (int i = 1; i <= GameConfig.LevelCount; i++) scenes.Add(new("Assets/_Game/Scenes/" + GameConfig.SceneOf(i) + ".unity", true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("PROBE setup done");
        }

        static void Textures()
        {
            foreach (var f in Directory.GetFiles("Assets/_Game/Art/UI", "*.png"))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); if (!t) continue;
                t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = true; t.alphaIsTransparency = true;
                t.spriteBorder = Path.GetFileName(f) == "round.png" ? Vector4.one * 42 : Vector4.zero; t.SaveAndReimport();
            }
            foreach (var f in Directory.GetFiles("Assets/_Game/Audio", "Music_*.ogg"))
            {
                var a = (AudioImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; a.defaultSampleSettings = s; a.SaveAndReimport();
            }
        }

        static VolumeProfile Pipeline()
        {
            string rp = Gen + "Settings/Renderer.asset", ap = Gen + "Settings/URP.asset", vp = Gen + "Settings/PostFX.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
            if (!rd) { rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, rp); }
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(rd);
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ap);
            if (!urp) { urp = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(urp, ap); }
            urp.supportsHDR = true; urp.msaaSampleCount = 2; urp.shadowDistance = 85; urp.shadowCascadeCount = 2; urp.mainLightShadowmapResolution = 2048; urp.supportsCameraDepthTexture = false; urp.supportsCameraOpaqueTexture = false; urp.maxAdditionalLightsCount = 1; urp.useSRPBatcher = true;
            var so = new SerializedObject(urp); var ss = so.FindProperty("m_SoftShadowsSupported"); if (ss != null) ss.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp; int q = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; }
            QualitySettings.SetQualityLevel(q, false);

            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp);
            if (!p)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, vp);
                T Add<T>() where T : VolumeComponent { var c = p.Add<T>(); AssetDatabase.AddObjectToAsset(c, p); return c; }
                var b = Add<Bloom>(); b.intensity.Override(.7f); b.threshold.Override(1f); b.scatter.Override(.6f);
                var t = Add<Tonemapping>(); t.mode.Override(TonemappingMode.Neutral);
                var c = Add<ColorAdjustments>(); c.saturation.Override(16); c.contrast.Override(8); c.postExposure.Override(.12f);
                var v = Add<Vignette>(); v.intensity.Override(.2f); v.smoothness.Override(.5f);
                EditorUtility.SetDirty(p);
            }
            return p;
        }

        static void Player()
        {
            PlayerSettings.companyName = "CiihuyCom Games"; PlayerSettings.productName = "Mad Bajaj"; PlayerSettings.bundleVersion = Version; PlayerSettings.Android.bundleVersionCode = VersionCode; PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.SplashScreen.show = false; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); ps.FindProperty("activeInputHandler").intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo();
            Physics.gravity = new Vector3(0, -Track.Gravity, 0); Physics.defaultSolverIterations = 8;
            var ts = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            var fixedStep = ts.FindProperty("Fixed Timestep"); if (fixedStep.propertyType == SerializedPropertyType.Float) { fixedStep.floatValue = 1f / 60f; ts.ApplyModifiedPropertiesWithoutUndo(); } else Time.fixedDeltaTime = 1f / 60f;
            StoreArt.ApplyIcons();
        }

        static void AdMob()
        {
            var type = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings")).First(t => t != null);
            var inst = (ScriptableObject)type.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            var so = new SerializedObject(inst); so.FindProperty("adMobAndroidAppId").stringValue = AdMobAndroidAppId; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(inst);
        }

        static (GameObject, GameObject) Bajaj(Kit kit)
        {
            const float K = 1.3f; string art = "Assets/_Game/Art/Bajaj/";
            var glass = Kit.Lit("BajajGlass", UIKit.Hex(0x1D2A3A), .92f, null, null, false); var inner = Kit.Lit("BajajInterior", UIKit.Hex(0x2B2B33), .2f);
            foreach (var n in GameConfig.SkinNames)
            {
                var m = Kit.Lit("Skin_" + n, Color.white, n == "Gold" ? .75f : n == "Black" ? .7f : .5f, AssetDatabase.LoadAssetAtPath<Texture2D>(art + "Skins/Bajaj_" + n + ".png"), null, false);
                if (n == "Gold") { m.SetFloat("_Metallic", .35f); EditorUtility.SetDirty(m); }
            }
            var skin = AssetDatabase.LoadAssetAtPath<Material>(Gen + "Materials/Skin_Blue.mat");

            var root = new GameObject("Bajaj"); var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(art + "Bajaj.FBX")); model.name = "Model"; model.transform.SetParent(body, false); model.transform.localScale *= K;
            var painted = new List<Renderer>();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                string mn = r.sharedMaterials[0] ? r.sharedMaterials[0].name : ""; var mat = mn == "BajajTexture" ? skin : mn == "Koco" ? glass : inner; if (mat == skin) painted.Add(r);
                r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
            }
            string[] ban = { "Ban002", "Ban001", "Ban003" }; var wheels = new Transform[3]; var mounts = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var w = model.GetComponentsInChildren<Transform>().First(t => t.name == ban[i]); var c = w.GetComponent<Renderer>().bounds.center;
                wheels[i] = new GameObject("Wheel" + i).transform; wheels[i].SetParent(root.transform, false); wheels[i].position = c; w.SetParent(wheels[i], true);
                mounts[i] = new GameObject("Mount" + i).transform; mounts[i].SetParent(root.transform, false); mounts[i].position = c + Vector3.up * .277f;
            }

            var v = root.AddComponent<BajajVisual>(); v.body = body; v.wheels = wheels; v.painted = painted.ToArray();
            ParticleSystem Fx(string n, Vector3 p, bool add, Color a, Color b, float rate, float life, float size, float speed)
            {
                var s = kit.MakeParticles(n, a, b, rate, life, size, speed, root.transform, true, add); s.transform.localPosition = p; s.transform.localRotation = Quaternion.Euler(-12, 180, 0);
                var sh = s.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = .08f; var e = s.emission; e.enabled = false; return s;
            }
            v.smoke = new[] { Fx("SmokeL", new Vector3(-.83f, .15f, -.75f), false, new Color(1, 1, 1, .35f), new Color(.85f, .85f, .9f), 40, .9f, 1.5f, 2f), Fx("SmokeR", new Vector3(.83f, .15f, -.75f), false, new Color(1, 1, 1, .35f), new Color(.85f, .85f, .9f), 40, .9f, 1.5f, 2f) };
            v.flames = new[] { Fx("FlameL", new Vector3(-.45f, .5f, -1.3f), true, new Color(.4f, .75f, 1), new Color(1, .35f, .05f), 90, .28f, .75f, 9f), Fx("FlameR", new Vector3(.45f, .5f, -1.3f), true, new Color(.4f, .75f, 1), new Color(1, .35f, .05f), 90, .28f, .75f, 9f) };
            foreach (var f in v.flames) { var m = f.main; m.simulationSpace = ParticleSystemSimulationSpace.Local; }
            v.trails = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var t = new GameObject("Trail" + i).AddComponent<TrailRenderer>(); t.transform.SetParent(root.transform, false); t.transform.localPosition = new Vector3(i == 0 ? -.72f : .72f, .95f, -1.24f); t.time = .35f; t.startWidth = .13f; t.endWidth = 0; t.minVertexDistance = .4f; t.sharedMaterial = kit.fx; t.emitting = false; t.shadowCastingMode = ShadowCastingMode.Off;
                t.startColor = new Color(1, .25f, .15f, .9f); t.endColor = new Color(1, .2f, .1f, 0); v.trails[i] = t;
            }
            var hl = new GameObject("HeadLight").AddComponent<Light>(); hl.transform.SetParent(root.transform, false); hl.transform.localPosition = new Vector3(0, 1.1f, 1.6f); hl.transform.localRotation = Quaternion.Euler(10, 0, 0); hl.type = LightType.Spot; hl.range = 34; hl.spotAngle = 75; hl.intensity = 60; hl.color = UIKit.Hex(0xFFF0C8); hl.enabled = false; v.headLight = hl;

            var disp = Object.Instantiate(root); disp.name = "BajajDisplay"; var display = Kit.Prefab(disp);

            var box = root.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.18f, .08f); box.size = new Vector3(1.75f, 1.3f, 2.5f); box.sharedMaterial = kit.slick;
            root.AddComponent<Rigidbody>(); var ctl = root.AddComponent<BajajController>(); ctl.wheelMounts = mounts; ctl.wheelRadius = .26f;
            return (Kit.Prefab(root), display);
        }

        static void Assets(Kit kit, GameObject car)
        {
            string fp = Gen + "Settings/Bangers SDF.asset"; var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fp);
            if (!font)
            {
                font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/Bangers.ttf"), 90, 12, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
                AssetDatabase.CreateAsset(font, fp); font.material.name = "Bangers Material"; font.atlasTexture.name = "Bangers Atlas"; AssetDatabase.AddObjectToAsset(font.material, font); AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
                string chars = ""; for (char c = ' '; c < 127; c++) chars += c; font.TryAddCharacters(chars, out string missing); if (!string.IsNullOrEmpty(missing)) Debug.Log("PROBE font lacks " + missing);
                var m = font.material; m.EnableKeyword("OUTLINE_ON"); m.SetColor("_OutlineColor", UIKit.Hex(0x10142E)); m.SetFloat("_OutlineWidth", .2f); m.SetFloat("_FaceDilate", .2f);
                m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", new Color(.04f, .05f, .14f, .75f)); m.SetFloat("_UnderlayOffsetY", -.55f); m.SetFloat("_UnderlayOffsetX", 0); m.SetFloat("_UnderlayDilate", .3f); m.SetFloat("_UnderlaySoftness", .08f);
                EditorUtility.SetDirty(font); EditorUtility.SetDirty(m);
            }
            const string path = "Assets/_Game/Resources/GameAssets.asset"; var ga = AssetDatabase.LoadAssetAtPath<GameAssets>(path);
            if (!ga) { ga = ScriptableObject.CreateInstance<GameAssets>(); AssetDatabase.CreateAsset(ga, path); }
            T[] Load<T>(string dir, string filter) where T : Object => AssetDatabase.FindAssets(filter, new[] { dir }).Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(o => o).ToArray();
            ga.font = font; ga.sprites = Load<Sprite>("Assets/_Game/Art/UI", "t:Sprite").Where(s => s.name != "AppIcon" && s.name != "newicon" && s.name != "ZKCS").ToArray(); ga.clips = Load<AudioClip>("Assets/_Game/Audio", "t:AudioClip");
            ga.skins = GameConfig.SkinNames.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Gen + "Materials/Skin_" + n + ".mat")).ToArray();
            ga.bajaj = car; ga.coinBurst = kit.coinBurst; ga.landBurst = kit.landBurst; ga.crashBurst = kit.crashBurst; ga.confetti = kit.confetti; EditorUtility.SetDirty(ga);
        }

        /// <summary>Writes the AdMob dependencies into Assets/Plugins/Android/mainTemplate.gradle.</summary>
        static void ResolveAndroid()
        {
            var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GooglePlayServices.PlayServicesResolver")).FirstOrDefault(x => x != null);
            var m = t?.GetMethod("ResolveSync", new[] { typeof(bool) });
            if (m == null) { Debug.LogWarning("Android Resolver not found; run Assets > External Dependency Manager > Android Resolver > Resolve"); return; }
            Debug.Log("PROBE resolve " + m.Invoke(null, new object[] { true })); AssetDatabase.Refresh();
        }

        public static void AllAndApk() { All(); BuildTestApk(); }

        public static void AllAndTestBuild() { All(); BuildWindowsTest(); }

        // ---- builds --------------------------------------------------------
        static void Make(BuildTarget target, string path, BuildOptions opt)
        {
            Directory.CreateDirectory("Builds");
            var r = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Select(s => s.path).ToArray(), path, target, opt);
            Debug.Log($"PROBE build {path} {r.summary.result} {r.summary.totalSize / 1048576f:0.0} MB errors {r.summary.totalErrors}");
            if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed");
        }

        public static void BuildWindowsTest() => Make(BuildTarget.StandaloneWindows64, "Builds/Win/MadBajaj.exe", BuildOptions.Development);

        /// <summary>Installable test build: shows Google's test ads.</summary>
        [MenuItem("Tools/Mad Bajaj/Build Test APK (test ads)")]
        public static void BuildTestApk() { ResolveAndroid(); EditorUserBuildSettings.buildAppBundle = false; Make(BuildTarget.Android, "Builds/MadBajaj-test.apk", BuildOptions.Development); }

        /// <summary>
        /// Release bundle for Google Play with live ads. Signs with the keystore in Player Settings, or with the environment
        /// variables MB_KEYSTORE, MB_KEYSTORE_PASS, MB_KEY_ALIAS and MB_KEY_PASS so no secret has to be stored in the project.
        /// </summary>
        [MenuItem("Tools/Mad Bajaj/Build Release AAB (live ads)")]
        public static void BuildReleaseAab() => Release(true);

        /// <summary>Signed APK with live ads, for sharing outside Google Play.</summary>
        [MenuItem("Tools/Mad Bajaj/Build Release APK (live ads)")]
        public static void BuildReleaseApk() => Release(false);

        static void Release(bool bundle)
        {
            string Env(string n) => System.Environment.GetEnvironmentVariable(n);
            string store = Env("MB_KEYSTORE"); bool env = !string.IsNullOrEmpty(store);
            var old = (PlayerSettings.Android.useCustomKeystore, PlayerSettings.Android.keystoreName, PlayerSettings.Android.keyaliasName);
            if (env)
            {
                PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = store; PlayerSettings.Android.keystorePass = Env("MB_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Env("MB_KEY_ALIAS"); PlayerSettings.Android.keyaliasPass = Env("MB_KEY_PASS") ?? Env("MB_KEYSTORE_PASS");
            }
            else if (!PlayerSettings.Android.useCustomKeystore) { Debug.LogError("Set your keystore in Player Settings > Publishing Settings first; Google Play rejects debug-signed bundles."); if (Application.isBatchMode) EditorApplication.Exit(3); return; }
            try { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName); PlayerSettings.bundleVersion = Version; PlayerSettings.Android.bundleVersionCode = VersionCode; StoreArt.ApplyIcons(); ResolveAndroid(); EditorUserBuildSettings.buildAppBundle = bundle; Make(BuildTarget.Android, bundle ? "Builds/MadBajaj.aab" : "Builds/MadBajaj.apk", BuildOptions.None); }
            finally
            {
                if (env)
                {
                    (PlayerSettings.Android.useCustomKeystore, PlayerSettings.Android.keystoreName, PlayerSettings.Android.keyaliasName) = old;
                    PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = ""; AssetDatabase.SaveAssets();
                }
            }
        }

        /// <summary>Regenerates everything, renders raw store art and makes a clean desktop build for screenshots.</summary>
        public static void AllAndStoreCapture() { All(); StoreArt.Render(); BuildCapture(); }
        public static void BuildCapture() => Make(BuildTarget.StandaloneWindows64, "Builds/WinShots/MadBajaj.exe", BuildOptions.None);
    }
}
