using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MadBajaj.EditorTools
{
    /// <summary>Turns the layouts in Levels.cs into finished scenes and builds the menu scene.</summary>
    public class LevelGenerator
    {
        struct World
        {
            public Color top, mid, bottom, sun, light, ambSky, ambEq, ambGround, fog, road, curbA, curbB, body, ground;
            public Vector3 sunAngles; public float intensity, stars, sunSize, fogStart, fogEnd, drop; public bool glowCurb;
        }
        static Color H(int c) => UIKit.Hex(c);

        static readonly World[] Worlds =
        {
            new World { top = H(0x4B5FD0), mid = H(0xFFB07A), bottom = H(0xE08A7A), sun = H(0xFFE9A8), light = H(0xFFDDB0), ambSky = H(0xB4BCF4), ambEq = H(0xF4C4AA), ambGround = H(0x8A6A78), fog = H(0xF5AC84),
                road = H(0x4A4F68), curbA = H(0xF0443E), curbB = H(0xFFF6E8), body = H(0xFF9A3D), ground = H(0xA0707A), sunAngles = new Vector3(30, 70, 0), intensity = 1.7f, sunSize = .075f, fogStart = 90, fogEnd = 420, drop = 30 },
            new World { top = H(0x1E86F0), mid = H(0xBDEBFF), bottom = H(0x6FD0EE), sun = H(0xFFFBE0), light = H(0xFFF7E0), ambSky = H(0xA8D8FF), ambEq = H(0xC8E6E8), ambGround = H(0x6FB8B8), fog = H(0xB4E6FA),
                road = H(0xF0D9A6), curbA = H(0x18B8C8), curbB = H(0xFFFFFF), body = H(0xFF7F6B), sunAngles = new Vector3(46, 60, 0), intensity = 1.35f, sunSize = .05f, fogStart = 130, fogEnd = 520, drop = 13 },
            new World { top = H(0x0A0B2E), mid = H(0x6A2A9A), bottom = H(0x1A0E3A), sun = H(0xCFE0FF), light = H(0xA9B4FF), ambSky = H(0x5A5CB8), ambEq = H(0x7A4AA8), ambGround = H(0x30285E), fog = H(0x43207A),
                road = H(0x2C2F58), curbA = H(0xFF3FB0), curbB = H(0x25D9FF), body = H(0x4A3AA0), ground = H(0x17143A), sunAngles = new Vector3(38, 75, 0), intensity = 1f, stars = 1, sunSize = .06f, fogStart = 70, fogEnd = 380, drop = 34, glowCurb = true },
            new World { top = H(0x2A1230), mid = H(0xE0522A), bottom = H(0x7A1E14), sun = H(0xFFC27A), light = H(0xFFB488), ambSky = H(0xB08098), ambEq = H(0xE08A68), ambGround = H(0x9A3A20), fog = H(0xB0432A),
                road = H(0x3D3540), curbA = H(0xFFB020), curbB = H(0x2A2430), body = H(0x7A4A48), sunAngles = new Vector3(32, 65, 0), intensity = 1.6f, sunSize = .05f, fogStart = 80, fogEnd = 400, drop = 18 },
        };

        readonly Kit kit; readonly VolumeProfile profile;
        public LevelGenerator(Kit kit, VolumeProfile profile) { this.kit = kit; this.profile = profile; }

        void Atmosphere(World w, int index, float farClip = 650)
        {
            string dir = Kit.Root + "/Materials/";
            var sky = new Material(Shader.Find("MadBajaj/GradientSky"));
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = w.light; sun.intensity = w.intensity; sun.shadows = LightShadows.Soft; sun.shadowStrength = .7f; sun.transform.eulerAngles = w.sunAngles;
            sky.SetColor("_Top", w.top); sky.SetColor("_Mid", w.mid); sky.SetColor("_Bottom", w.bottom); sky.SetColor("_SunColor", w.sun); sky.SetVector("_SunDir", -sun.transform.forward); sky.SetFloat("_SunSize", w.sunSize); sky.SetFloat("_Stars", w.stars); sky.SetFloat("_Power", .75f);
            sky = Kit.SaveAsset(sky, dir + "Sky" + index + ".mat");
            RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = w.ambSky; RenderSettings.ambientEquatorColor = w.ambEq; RenderSettings.ambientGroundColor = w.ambGround;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = w.fog; RenderSettings.fogStartDistance = w.fogStart; RenderSettings.fogEndDistance = w.fogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            var vol = new GameObject("Post FX").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile;
        }

        static Camera Cam()
        {
            var g = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var c = g.GetComponent<Camera>(); c.farClipPlane = 650; c.nearClipPlane = .3f; c.fieldOfView = 60; c.allowHDR = true;
            var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.renderShadows = true; d.stopNaN = true; return c;
        }

        static string ScenePath(string name) => "Assets/_Game/Scenes/" + name + ".unity";

        public void Level(int n)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int wi = GameConfig.WorldOf(n); var w = Worlds[wi]; Atmosphere(w, wi);
            Transform road = new GameObject("Track").transform, props = new GameObject("Props").transform, coinT = new GameObject("Coins").transform, scenery = new GameObject("Scenery").transform;

            var t = new Track(road, props, coinT, kit); Levels.Lay(n, t); t.Finish();
            t.Build(new[]
            {
                Kit.Lit($"Road{wi}", w.road, .15f),
                Kit.Lit($"CurbA{wi}", w.curbA, .2f, null, w.glowCurb ? w.curbA * 1.7f : (Color?)null), Kit.Lit($"CurbB{wi}", w.curbB, .2f, null, w.glowCurb ? w.curbB * 1.5f : (Color?)null),
                Kit.Lit($"Line{wi}", Color.white, .2f, null, w.glowCurb ? Color.white * .7f : (Color?)null), Kit.Lit($"Body{wi}", w.body, .2f),
            });
            float ground = t.path.Min(p => p.y) - w.drop;
            t.Pillars(ground);

            var tp = road.gameObject.AddComponent<TrackPath>(); tp.points = t.path.ToArray(); tp.distance = new float[tp.points.Length];
            for (int i = 1; i < tp.points.Length; i++) tp.distance[i] = tp.distance[i - 1] + Vector3.Distance(tp.points[i], tp.points[i - 1]);

            Scenery(wi, w, t, ground, scenery, n);

            var spawn = new GameObject("Spawn").transform; spawn.position = new Vector3(0, .6f, 7);
            var cam = Cam().gameObject.AddComponent<FollowCamera>(); cam.transform.position = new Vector3(0, 4, -2);
            var gm = new GameObject("Game").AddComponent<GameManager>(); gm.level = n; gm.path = tp; gm.finishDistance = t.Length - 44; gm.coins = coinT.gameObject.AddComponent<Coins>(); gm.spawn = spawn; gm.cam = cam; gm.hints = t.hints.ToArray();
            gm.parTime = Mathf.Round(t.Length / 23f + 6);
            foreach (var l in t.log) Debug.Log($"PROBE L{n:00} {l}");
            Debug.Log($"PROBE L{n:00} length {t.Length:0} coins {coinT.childCount}");
            EditorSceneManager.SaveScene(scene, ScenePath(GameConfig.SceneOf(n)));
        }

        void Scenery(int wi, World w, Track t, float ground, Transform parent, int seed)
        {
            var rnd = new System.Random(seed * 31 + 7); float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            Bounds b = new Bounds(t.path[0], Vector3.zero); foreach (var p in t.path) b.Encapsulate(p);
            var used = new List<Vector4>();
            bool Free(Vector3 p, float r)
            {
                foreach (var q in t.path) { float dx = q.x - p.x, dz = q.z - p.z; if (dx * dx + dz * dz < (r + 11) * (r + 11)) return false; }
                foreach (var u in used) { float dx = u.x - p.x, dz = u.z - p.z; if (dx * dx + dz * dz < (r + u.w) * (r + u.w)) return false; }
                return true;
            }
            GameObject Add(GameObject prefab, Vector3 p, float yaw, Vector3 scale, float radius)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = scale;
                foreach (var tr in g.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
                used.Add(new Vector4(p.x, p.y, p.z, radius)); return g;
            }
            // Candidate spots scattered along both sides of the road.
            void Along(int step, float near, float far, float radius, System.Action<Vector3, float> put)
            {
                for (int i = 2; i < t.path.Count - 2; i += step) for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 f = t.path[i + 1] - t.path[i]; f.y = 0; if (f.sqrMagnitude < .01f) continue; f.Normalize();
                    Vector3 p = t.path[i] + Vector3.Cross(Vector3.up, f) * side * R(near, far) + f * R(-8, 8); p.y = ground;
                    if (Free(p, radius)) put(p, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
                }
            }

            // Ground, sea or lava
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane); plane.name = "Ground"; Object.DestroyImmediate(plane.GetComponent<Collider>()); plane.transform.SetParent(parent);
            plane.transform.position = new Vector3(b.center.x, ground, b.center.z); plane.transform.localScale = new Vector3(b.size.x + 1300, 10, b.size.z + 1300) / 10f; plane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Material gm;
            if (wi == 1 || wi == 3)
            {
                gm = new Material(Shader.Find("MadBajaj/ToonLiquid"));
                gm.SetColor("_Deep", wi == 1 ? H(0x0C8FCB) : H(0xD93A08)); gm.SetColor("_Light", wi == 1 ? H(0x35D0E0) : H(0xFF8A12)); gm.SetColor("_Foam", wi == 1 ? H(0xE8FFFF) : H(0x5A1408)); gm.SetFloat("_Scale", wi == 1 ? .07f : .05f); gm.SetFloat("_Line", wi == 1 ? .07f : .16f); gm.SetFloat("_Speed", wi == 1 ? .8f : .35f);
                gm = Kit.SaveAsset(gm, Kit.Root + "/Materials/Liquid" + wi + ".mat");
            }
            else gm = Kit.Lit("Ground" + wi, w.ground, .05f);
            plane.GetComponent<Renderer>().sharedMaterial = gm;

            switch (wi)
            {
                case 0:
                    Along(5, 26, 60, 11, (p, yaw) => Add(kit.buildings[rnd.Next(kit.buildings.Length)], p, yaw + 90 * rnd.Next(4), new Vector3(1, R(.55f, 1.35f), 1), 12));
                    Along(7, 75, 170, 14, (p, yaw) => Add(kit.buildings[rnd.Next(kit.buildings.Length)], p, yaw + 90 * rnd.Next(4), new Vector3(1.2f, R(1f, 2.1f), 1.2f), 16)); break;
                case 1:
                    Along(6, 24, 75, 14, (p, yaw) => Add(kit.island, p + Vector3.up * .3f, R(0, 360), Vector3.one * R(.8f, 1.5f), 18));
                    Along(17, 26, 90, 6, (p, yaw) => Add(kit.boat, p, R(0, 360), Vector3.one * R(1, 1.6f), 7));
                    Along(16, 100, 230, 22, (p, yaw) => Add(kit.rock, p, R(0, 360), Vector3.one * R(1.4f, 3f), 26)); break;
                case 2:
                    Along(5, 26, 62, 11, (p, yaw) => { var g = Add(kit.neonTower, p, yaw, new Vector3(R(.8f, 1.2f), R(.6f, 1.7f), R(.8f, 1.2f)), 12); g.transform.Find("Edges").GetComponent<Renderer>().sharedMaterial = new[] { kit.glowPink, kit.glowBlue, kit.glowOrange, kit.glowGreen }[rnd.Next(4)]; });
                    Along(8, 80, 180, 14, (p, yaw) => Add(kit.neonTower, p, yaw, new Vector3(1.4f, R(1.2f, 2.6f), 1.4f), 16)); break;
                case 3:
                    Along(5, 24, 80, 11, (p, yaw) => Add(kit.rock, p + Vector3.down * 3, R(0, 360), new Vector3(R(.7f, 1.3f), R(.9f, 2.4f), R(.7f, 1.3f)), 14));
                    Along(24, 190, 260, 70, (p, yaw) => Add(kit.lava, p + Vector3.down * 5, R(0, 360), Vector3.one * R(1f, 1.5f), 80));
                    var em = kit.MakeParticles("Embers", new Color(1, .6f, .15f), new Color(1, .1f, 0), 45, 5, .35f, .5f, null); em.gameObject.name = "Embers"; var sh = em.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(60, 20, 60); var v = em.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.y = 3.5f; v.x = 1.5f; v.z = 0; var m = em.main; m.loop = true; m.playOnAwake = true; m.prewarm = true;
                    em.gameObject.AddComponent<FollowPlayer>(); break;
            }
            if (wi < 2)
                for (int i = 0; i < 26; i++)
                {
                    var p = t.path[rnd.Next(t.path.Count)] + new Vector3(R(-260, 260), 0, R(-260, 260)); p.y = b.max.y + R(28, 80);
                    var c = Add(kit.cloud, p, R(0, 360), Vector3.one * R(1, 2.4f), 0);
                }
        }

        public void Menu(GameObject bajajDisplay)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var w = Worlds[0]; Atmosphere(w, 0);
            var props = new GameObject("Set").transform;
            Object.FindAnyObjectByType<Light>().transform.eulerAngles = new Vector3(35, 40, 0);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Ground"; ground.transform.SetParent(props); ground.transform.localScale = Vector3.one * 120; ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Kit.Root + "/Materials/Ground0.mat"); ground.transform.position = Vector3.down * 24;
            GameObject Add(GameObject p, Vector3 pos, float yaw, Vector3 s) { var g = (GameObject)PrefabUtility.InstantiatePrefab(p, props); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); g.transform.localScale = s; return g; }
            var rnd = new System.Random(3);
            for (int i = 0; i < 26; i++) Add(kit.buildings[i % kit.buildings.Length], new Vector3(-150 + (i % 13) * 25, -24, 55 + i / 13 * 45 + rnd.Next(12)), 90 * rnd.Next(4), new Vector3(1, .7f + (float)rnd.NextDouble() * .8f + i / 13 * .5f, 1));
            for (int i = 0; i < 9; i++) Add(kit.cloud, new Vector3(-130 + i * 34, 34 + rnd.Next(26), 130), rnd.Next(360), Vector3.one * (1.2f + (float)rnd.NextDouble()));

            // Showroom plate and a stunt road behind it
            var plate = new Track(new GameObject("Road").transform, props, new GameObject("Coins").transform, kit);
            plate.S(60).Jump(18, 26, 26, 0).Ring().S(60).Finish();
            plate.Build(new[] { "Road0", "CurbA0", "CurbB0", "Line0", "Body0" }.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Kit.Root + "/Materials/" + n + ".mat")).ToArray());
            var road = GameObject.Find("Road").transform; road.SetPositionAndRotation(new Vector3(-95, 0, 24), Quaternion.Euler(0, 90, 0));
            foreach (Transform c in props) if (c.name == "FireRing" || c.name == "FinishGate") { var lp = c.position; c.position = road.TransformPoint(lp); c.rotation = road.rotation * c.rotation; }
            Object.DestroyImmediate(GameObject.Find("Coins"));
            var table = new GameObject("Turntable").transform;
            var podium = Add(kit.pillar, new Vector3(0, -24, 0), 0, new Vector3(2.5f, 23.98f, 2.5f));
            var show = (GameObject)PrefabUtility.InstantiatePrefab(bajajDisplay, table); show.transform.localPosition = Vector3.zero; show.transform.localRotation = Quaternion.Euler(0, 150, 0);

            Transform View(string n, Vector3 p, Vector3 look) { var v = new GameObject(n).transform; v.position = p; v.rotation = Quaternion.LookRotation(look - p); return v; }
            var cam = Cam(); cam.fieldOfView = 38;
            var menu = new GameObject("Menu").AddComponent<MainMenu>(); menu.cam = cam.transform; menu.turntable = table; menu.showcase = show.GetComponent<BajajVisual>();
            menu.homeView = View("HomeView", new Vector3(-1.6f, 2.1f, -7.6f), new Vector3(-2.3f, 1.5f, 0)); menu.garageView = View("GarageView", new Vector3(.4f, 1.9f, -7.4f), new Vector3(.95f, .45f, 0));
            cam.transform.SetPositionAndRotation(menu.homeView.position, menu.homeView.rotation);
            EditorSceneManager.SaveScene(scene, ScenePath("MainMenu"));
        }
    }
}
