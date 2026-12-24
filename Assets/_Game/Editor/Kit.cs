using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;

namespace MadBajaj.EditorTools
{
    /// <summary>Builds every prop, hazard, material and particle prefab. Shapes come from ProBuilder and are baked to mesh assets.</summary>
    public class Kit
    {
        public const string Root = "Assets/_Game/Generated";
        public GameObject coin, boost, ring, gate, finish, hammer, sweeper, piston, crate, barrel, cone, platform, crumble, pillar;
        public GameObject palm, rock, cloud, lava, island, boat, neonTower;
        public GameObject[] buildings;
        public GameObject coinBurst, landBurst, crashBurst, confetti;
        public PhysicsMaterial slick;
        public Material palette, gold, glowBlue, glowOrange, glowGreen, glowPink, glowRed, ghost, fx;
        public Material[] windows; // building textures: plain, night

        // Palette cells
        public enum C { White, Red, Orange, Yellow, Green, DarkGreen, Blue, Navy, Grey, DarkGrey, Black, Wood, Sand, Rock, Purple, Cream }
        static readonly int[] Rgb = { 0xF7F7F2, 0xE8383B, 0xFF8A1F, 0xFFD23F, 0x5CCB4A, 0x2E8B45, 0x2E8BFF, 0x26315E, 0xA9B2C3, 0x5A6275, 0x23262F, 0x9A6236, 0xF2D596, 0x5B4A4A, 0x8E5BFF, 0xFFE9C4 };

        /// <summary>Collects coloured shapes into one palette-textured mesh.</summary>
        class Builder
        {
            readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> uv = new(); readonly List<int> tri = new();
            public Builder Add(ProBuilderMesh pb, C color, Vector3 pos, Vector3 euler = default, Vector3? scale = null)
            {
                pb.ToMesh(); pb.Refresh();
                var m = pb.GetComponent<MeshFilter>().sharedMesh; var mx = Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale ?? Vector3.one);
                int k = v.Count; var cell = new Vector2(((int)color % 4 + .5f) / 4f, ((int)color / 4 + .5f) / 4f);
                var nm = mx.inverse.transpose;
                for (int i = 0; i < m.vertexCount; i++) { v.Add(mx.MultiplyPoint3x4(m.vertices[i])); var nn = nm.MultiplyVector(m.normals[i]); if (!(nn.sqrMagnitude > 1e-10f)) { zero++; nn = Vector3.up; } n.Add(nn.normalized); uv.Add(cell); }
                foreach (int t in m.triangles) tri.Add(k + t);
                Object.DestroyImmediate(pb.gameObject); return this;
            }
            public Builder Box(C c, Vector3 pos, Vector3 size, Vector3 euler = default) => Add(ShapeGenerator.GenerateCube(PivotLocation.Center, size), c, pos, euler);
            public Builder Cyl(C c, Vector3 pos, float r, float h, int sides = 12, Vector3 euler = default) => Add(ShapeGenerator.GenerateCylinder(PivotLocation.Center, sides, r, h, 0, 1), c, pos, euler);
            public Builder Cone(C c, Vector3 pos, float r, float h, int sides = 10, Vector3 euler = default, Vector3? s = null) => Add(ShapeGenerator.GenerateCone(PivotLocation.Center, r, h, sides), c, pos, euler, s);
            public Builder Ball(C c, Vector3 pos, float r, int sub = 2, Vector3? s = null, Vector3 euler = default) => Add(ShapeGenerator.GenerateIcosahedron(PivotLocation.Center, r, sub), c, pos, euler, s);
            public Builder Torus(C c, Vector3 pos, float inner, float outer, Vector3 euler = default) => Add(ShapeGenerator.GenerateTorus(PivotLocation.Center, 24, 10, outer + inner, inner, true, 360, 360), c, pos, euler);
            int zero;
            public Mesh Save(string name)
            {
                if (zero > 0) Debug.Log($"PROBE {name}: fixed {zero} empty normals");
                var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
                return SaveAsset(m, Root + "/Meshes/" + name + ".asset");
            }
        }

        /// <summary>Overwrites in place so existing references keep working.</summary>
        public static T SaveAsset<T>(T obj, string path) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!old) { AssetDatabase.CreateAsset(obj, path); return obj; }
            EditorUtility.CopySerialized(obj, old); EditorUtility.SetDirty(old);
            Object.DestroyImmediate(obj); return old;
        }

        public static Material Lit(string name, Color c, float smooth = .2f, Texture tex = null, Color? glow = null, bool simple = true)
        {
            var m = new Material(Shader.Find(simple ? "Universal Render Pipeline/Simple Lit" : "Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", c); m.SetTexture("_BaseMap", tex); m.SetFloat("_Smoothness", smooth);
            if (simple) m.SetColor("_SpecColor", Color.white * smooth * .5f);
            if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; if (tex) m.SetTexture("_EmissionMap", tex); }
            return SaveAsset(m, Root + "/Materials/" + name + ".mat");
        }

        static GameObject Go(string name, Mesh mesh, Material mat, Transform parent = null, bool shadow = true)
        {
            var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false);
            if (mesh) { g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; if (!shadow) r.shadowCastingMode = ShadowCastingMode.Off; }
            return g;
        }

        public static GameObject Prefab(GameObject g)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(g, Root + "/Prefabs/" + g.name + ".prefab"); Object.DestroyImmediate(g); return p;
        }

        static BoxCollider Box(GameObject g, Vector3 c, Vector3 s, bool trigger = false) { var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = s; b.isTrigger = trigger; return b; }

        public void Build()
        {
            foreach (var d in new[] { "Meshes", "Materials", "Prefabs", "Textures" }) System.IO.Directory.CreateDirectory(Root + "/" + d);
            AssetDatabase.Refresh();

            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) tex.SetPixel(x, y, UIKit.Hex(Rgb[y / 4 * 4 + x / 4]));
            System.IO.File.WriteAllBytes(Root + "/Textures/Palette.png", tex.EncodeToPNG()); AssetDatabase.ImportAsset(Root + "/Textures/Palette.png");
            var ti = (TextureImporter)AssetImporter.GetAtPath(Root + "/Textures/Palette.png"); ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
            palette = Lit("Palette", Color.white, .15f, AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Palette.png"));
            gold = Lit("Gold", UIKit.Hex(0xFFC21A), .8f, null, new Color(.55f, .3f, 0));
            glowBlue = Lit("GlowBlue", UIKit.Hex(0x22AAFF), .3f, null, new Color(.1f, 1.1f, 2.6f));
            glowOrange = Lit("GlowOrange", UIKit.Hex(0xFF7A1A), .3f, null, new Color(2.8f, .9f, .1f));
            glowGreen = Lit("GlowGreen", UIKit.Hex(0x35E070), .3f, null, new Color(.2f, 2f, .5f));
            glowPink = Lit("GlowPink", UIKit.Hex(0xFF3FB0), .3f, null, new Color(2.6f, .25f, 1.6f));
            glowRed = Lit("GlowRed", UIKit.Hex(0xFF3030), .3f, null, new Color(1.6f, .1f, .1f));
            slick = SaveAsset(new PhysicsMaterial("Slick") { dynamicFriction = .05f, staticFriction = .05f, bounciness = .05f, frictionCombine = PhysicsMaterialCombine.Minimum }, Root + "/Slick.physicMaterial");
            Particles();

            // --- coin
            var m = new Builder().Cyl(C.Yellow, Vector3.zero, .62f, .16f, 20, new Vector3(90, 0, 0)).Cyl(C.Yellow, Vector3.zero, .40f, .24f, 20, new Vector3(90, 0, 0)).Save("Coin");
            coin = Prefab(Go("Coin", m, gold, null, false));

            // --- boost pad: three glowing chevrons on a dark plate
            {
                var g = Go("BoostPad", new Builder().Box(C.Navy, Vector3.zero, new Vector3(4.6f, .05f, 7f)).Save("BoostPlate"), palette, null, false);
                var b = new Builder(); for (int i = 0; i < 3; i++) { float z = -2.3f + i * 2.1f; b.Box(C.White, new Vector3(-.85f, .05f, z), new Vector3(2.3f, .05f, .55f), new Vector3(0, -38, 0)).Box(C.White, new Vector3(.85f, .05f, z), new Vector3(2.3f, .05f, .55f), new Vector3(0, 38, 0)); }
                Go("Chevrons", b.Save("BoostChevrons"), glowBlue, g.transform, false);
                Box(g, new Vector3(0, 1, 0), new Vector3(5.4f, 2.4f, 7f), true); g.AddComponent<BoostPad>(); boost = Prefab(g);
            }
            // --- fire ring
            {
                var g = new GameObject("FireRing");
                Go("Ring", new Builder().Torus(C.White, Vector3.zero, .28f, 3.6f, new Vector3(90, 0, 0)).Save("Ring"), glowOrange, g.transform, false);
                var fire = MakeParticles("Fire", new Color(1, .55f, .1f), new Color(1, .15f, .02f, 0), 110, .7f, 1.1f, 1.2f, g.transform); var sh = fire.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 3.5f; sh.radiusThickness = 0; sh.rotation = Vector3.zero;
                var vel = fire.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = 2.4f;
                Box(g, Vector3.zero, new Vector3(6.6f, 6.6f, 1.4f), true); g.AddComponent<StuntRing>(); ring = Prefab(g);
            }
            gate = MakeGate("CheckpointGate", false); finish = MakeGate("FinishGate", true);

            // --- swinging hammer hanging from a frame
            {
                var g = Go("Hammer", new Builder().Box(C.Yellow, new Vector3(-6f, 4.2f, 0), new Vector3(.6f, 11f, .8f)).Box(C.Yellow, new Vector3(6f, 4.2f, 0), new Vector3(.6f, 11f, .8f)).Box(C.Black, new Vector3(0, 9.7f, 0), new Vector3(13f, .7f, 1f)).Save("HammerFrame"), palette);
                Box(g, new Vector3(-6f, 4.2f, 0), new Vector3(.6f, 11f, .8f)); Box(g, new Vector3(6f, 4.2f, 0), new Vector3(.6f, 11f, .8f));
                var h = Go("Arm", new Builder().Cyl(C.DarkGrey, new Vector3(0, -3.6f, 0), .16f, 7f, 8).Cyl(C.Red, new Vector3(0, -7.9f, 0), 1.1f, 2.6f, 16, new Vector3(0, 0, 90)).Cyl(C.White, new Vector3(0, -7.9f, 0), 1.16f, .5f, 16, new Vector3(0, 0, 90)).Save("HammerArm"), palette, g.transform);
                h.transform.localPosition = new Vector3(0, 9.7f, 0); var c = h.AddComponent<CapsuleCollider>(); c.center = new Vector3(0, -7.9f, 0); c.radius = 1.1f; c.height = 3f; c.direction = 0;
                var mv = h.AddComponent<Mover>(); h.GetComponent<Rigidbody>().isKinematic = true; mv.kind = Mover.Kind.Swing; mv.axis = Vector3.forward; mv.amount = 52; mv.period = 3.2f; hammer = Prefab(g);
            }
            // --- spinning bar
            {
                var g = Go("Sweeper", new Builder().Cyl(C.Navy, new Vector3(0, .45f, 0), .7f, .9f, 14).Save("SweeperBase"), palette); var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .7f; cc.height = 1.6f; cc.center = new Vector3(0, .6f, 0);
                var b = new Builder(); for (int i = -3; i <= 2; i++) b.Cyl(i % 2 == 0 ? C.Red : C.White, new Vector3((i + .5f) * .95f, 0, 0), .26f, .95f, 10, new Vector3(0, 0, 90));
                var h = Go("Bar", b.Save("SweeperBar"), palette, g.transform); h.transform.localPosition = new Vector3(0, .95f, 0); var c = h.AddComponent<CapsuleCollider>(); c.radius = .26f; c.height = 5.7f; c.direction = 0; c.sharedMaterial = slick;
                var mv = h.AddComponent<Mover>(); h.GetComponent<Rigidbody>().isKinematic = true; mv.kind = Mover.Kind.Spin; mv.axis = Vector3.up; mv.amount = 95; sweeper = Prefab(g);
            }
            // --- punching wall
            {
                var g = Go("Piston", new Builder().Box(C.DarkGrey, new Vector3(-1f, 1.1f, 0), new Vector3(1.6f, 2.6f, 3.4f)).Save("PistonBase"), palette);
                var b = new Builder().Box(C.Orange, new Vector3(0, 1.2f, 0), new Vector3(.8f, 2.1f, 3f)).Box(C.Black, new Vector3(.42f, 1.2f, 0), new Vector3(.06f, .5f, 3.02f)).Cyl(C.Grey, new Vector3(-2.2f, 1.2f, 0), .3f, 4f, 10, new Vector3(0, 0, 90));
                var h = Go("Punch", b.Save("PistonHead"), palette, g.transform); h.transform.localPosition = new Vector3(.2f, 0, 0); Box(h, new Vector3(0, 1.2f, 0), new Vector3(.8f, 2.1f, 3f)).sharedMaterial = slick;
                var mv = h.AddComponent<Mover>(); h.GetComponent<Rigidbody>().isKinematic = true; mv.kind = Mover.Kind.Piston; mv.axis = Vector3.right; mv.amount = 4.4f; mv.period = 2.6f; piston = Prefab(g);
            }
            // --- smashable stuff
            crate = Loose("Crate", new Builder().Box(C.Wood, new Vector3(0, .6f, 0), Vector3.one * 1.1f).Box(C.Sand, new Vector3(0, .6f, 0), new Vector3(1.2f, .18f, 1.2f)).Box(C.Sand, new Vector3(0, 1.1f, 0), new Vector3(1.2f, .16f, 1.2f)).Box(C.Sand, new Vector3(0, .1f, 0), new Vector3(1.2f, .16f, 1.2f)), 9, g => Box(g, new Vector3(0, .6f, 0), Vector3.one * 1.18f));
            barrel = Loose("Barrel", new Builder().Cyl(C.Red, new Vector3(0, .6f, 0), .5f, 1.18f, 14).Cyl(C.White, new Vector3(0, .6f, 0), .53f, .24f, 14).Cyl(C.DarkGrey, new Vector3(0, 1.17f, 0), .53f, .08f, 14), 9, g => { var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(0, .6f, 0); c.radius = .5f; c.height = 1.2f; Box(g, new Vector3(0, .6f, 0), new Vector3(.7f, 1.18f, .7f)); });
            cone = Loose("Cone", new Builder().Box(C.Orange, new Vector3(0, .04f, 0), new Vector3(.62f, .08f, .62f)).Cone(C.Orange, new Vector3(0, .5f, 0), .26f, .9f, 12).Cyl(C.White, new Vector3(0, .48f, 0), .165f, .16f, 12), 2, g => Box(g, new Vector3(0, .42f, 0), new Vector3(.5f, .84f, .5f)));

            // --- moving and falling floors
            {
                var g = Go("SlidingPlatform", new Builder().Box(C.Orange, new Vector3(0, -.35f, 0), new Vector3(9f, .7f, 13f)).Box(C.DarkGrey, new Vector3(0, .0f, 0), new Vector3(8.4f, .06f, 12.4f)).Box(C.Yellow, new Vector3(-4.35f, .03f, 0), new Vector3(.3f, .08f, 13f)).Box(C.Yellow, new Vector3(4.35f, .03f, 0), new Vector3(.3f, .08f, 13f)).Cone(C.Grey, new Vector3(0, -1.5f, 0), 2f, 1.8f, 10, new Vector3(180, 0, 0)).Save("Platform"), palette);
                Box(g, new Vector3(0, -.33f, 0), new Vector3(9f, .7f, 13f)).sharedMaterial = slick; var mv = g.AddComponent<Mover>(); g.GetComponent<Rigidbody>().isKinematic = true; mv.kind = Mover.Kind.Slide; mv.axis = Vector3.right; platform = Prefab(g);
                g = Go("CrumbleTile", new Builder().Box(C.Red, new Vector3(0, -.32f, 0), new Vector3(8f, .6f, 6f)).Box(C.Cream, new Vector3(0, 0, 0), new Vector3(7.4f, .05f, 5.4f)).Box(C.Red, new Vector3(0, .02f, 0), new Vector3(6.6f, .05f, .5f), new Vector3(0, 36, 0)).Box(C.Red, new Vector3(0, .02f, 0), new Vector3(6.6f, .05f, .5f), new Vector3(0, -36, 0)).Save("Crumble"), palette);
                Box(g, new Vector3(0, -.3f, 0), new Vector3(8f, .65f, 6f)).sharedMaterial = slick; Box(g, new Vector3(0, .8f, 0), new Vector3(7.6f, 1.6f, 5.6f), true); g.AddComponent<CrumbleTile>(); crumble = Prefab(g);
            }
            pillar = Prefab(Go("Pillar", new Builder().Cyl(C.Grey, new Vector3(0, .5f, 0), 1.1f, 1f, 10).Save("Pillar"), palette));

            // --- scenery
            {
                var b = new Builder(); Vector3 p = Vector3.zero; float lean = 0;
                for (int i = 0; i < 6; i++) { lean += 4; var q = Quaternion.Euler(0, 0, -lean); b.Cyl(i % 2 == 0 ? C.Wood : C.Sand, p + q * Vector3.up * .8f, .36f - i * .03f, 1.7f, 8, new Vector3(0, 0, -lean)); p += q * Vector3.up * 1.6f; }
                for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45, 0); b.Box(i % 2 == 0 ? C.Green : C.DarkGreen, p + q * new Vector3(0, .25f, 1.1f), new Vector3(.95f, .1f, 2.3f), new Vector3(-6, i * 45, 0)); b.Box(i % 2 == 0 ? C.Green : C.DarkGreen, p + q * new Vector3(0, -.25f, 2.9f), new Vector3(.7f, .09f, 2f), new Vector3(36, i * 45, 0)); }
                for (int i = 0; i < 3; i++) b.Ball(C.Wood, p + Quaternion.Euler(0, i * 120, 0) * new Vector3(0, -.3f, .45f), .3f, 1);
                palm = Prefab(Go("Palm", b.Save("Palm"), palette));
            }
            rock = Prefab(Go("Rock", new Builder().Ball(C.Rock, new Vector3(0, 6, 0), 8, 1, new Vector3(1, 1.7f, .9f), new Vector3(10, 20, 14)).Ball(C.DarkGrey, new Vector3(6, 2, 3), 5, 1, new Vector3(1, 1.3f, 1), new Vector3(30, 60, 0)).Ball(C.Rock, new Vector3(-5, 1, 4), 5, 1, new Vector3(1, 1, 1), new Vector3(0, 100, 30)).Save("Rock"), palette));
            lava = Prefab(Go("Volcano", new Builder().Cone(C.Rock, new Vector3(0, 35, 0), 60, 90, 14).Cone(C.DarkGrey, new Vector3(38, 14, 22), 34, 46, 9).Cone(C.DarkGrey, new Vector3(-40, 12, 10), 30, 40, 9).Save("Volcano"), palette, null, false));
            cloud = Prefab(Go("Cloud", new Builder().Ball(C.White, Vector3.zero, 6, 2, new Vector3(1.5f, .8f, 1)).Ball(C.White, new Vector3(8, -.8f, 1), 4.4f, 2, new Vector3(1.3f, .8f, 1)).Ball(C.White, new Vector3(-8, -.6f, -1), 4.8f, 2, new Vector3(1.3f, .8f, 1)).Ball(C.White, new Vector3(2.5f, 3f, 0), 4.4f, 2).Save("Cloud"), palette, null, false));
            {
                var g = Go("Island", new Builder().Ball(C.Sand, new Vector3(0, -2.4f, 0), 14, 3, new Vector3(1.2f, .34f, 1)).Ball(C.Green, new Vector3(-1, .2f, 1), 8.5f, 2, new Vector3(1.2f, .36f, 1)).Ball(C.Rock, new Vector3(7, 1.4f, -5), 3, 1).Save("Island"), palette);
                for (int i = 0; i < 4; i++) { var t = (GameObject)PrefabUtility.InstantiatePrefab(palm, g.transform); t.transform.localPosition = new Vector3[] { new(-5, 2.3f, 3), new(2, 2.6f, -2), new(5, 1.6f, 5), new(-7, 1.7f, -4) }[i]; t.transform.localRotation = Quaternion.Euler(0, i * 97, 0); t.transform.localScale = Vector3.one * (1 + i * .18f); }
                island = Prefab(g);
            }
            boat = Prefab(Go("Boat", new Builder().Box(C.Red, new Vector3(0, .5f, 0), new Vector3(2.6f, 1.4f, 7f)).Cone(C.Red, new Vector3(0, .5f, 4.4f), 1.3f, 2f, 4, new Vector3(90, 45, 0)).Box(C.Cream, new Vector3(0, 1.25f, 0), new Vector3(2.2f, .2f, 6.4f)).Cyl(C.Wood, new Vector3(0, 4, .5f), .12f, 6, 8).Cone(C.White, new Vector3(0, 4.4f, -.8f), 2.2f, 4.6f, 3, new Vector3(0, 90, 0), new Vector3(.1f, 1, 1)).Save("Boat"), palette));
            Buildings();
        }

        GameObject MakeGate(string name, bool fin)
        {
            var b = new Builder().Box(fin ? C.White : C.Navy, new Vector3(-5.4f, 3, 0), new Vector3(.8f, 6.4f, .8f)).Box(fin ? C.White : C.Navy, new Vector3(5.4f, 3, 0), new Vector3(.8f, 6.4f, .8f));
            if (fin)
            {
                for (int y = 0; y < 2; y++) for (int x = 0; x < 12; x++) b.Box((x + y) % 2 == 0 ? C.Black : C.White, new Vector3(-5.5f + x, 5.6f + y, 0), new Vector3(1, 1, .6f));
                for (int y = 0; y < 2; y++) for (int x = 0; x < 9; x++) b.Box((x + y) % 2 == 0 ? C.Black : C.White, new Vector3(-4 + x, .012f, y - .5f), new Vector3(1, .02f, 1));
            }
            else b.Box(C.Navy, new Vector3(0, 6, 0), new Vector3(11.6f, 1, .8f));
            var g = Go(name, b.Save(name), palette);
            var l = new Builder().Box(C.White, new Vector3(-4.95f, 3, 0), new Vector3(.12f, 5.6f, .4f)).Box(C.White, new Vector3(4.95f, 3, 0), new Vector3(.12f, 5.6f, .4f)).Box(C.White, new Vector3(0, fin ? 5f : 5.42f, 0), new Vector3(9.8f, .14f, .4f)).Save(name + "Light");
            var r = Go("Light", l, fin ? glowGreen : glowOrange, g.transform, false).GetComponent<Renderer>();
            Box(g, new Vector3(0, 5, 0), new Vector3(14, 16, 1.2f), true);
            var c = g.AddComponent<Checkpoint>(); c.finish = fin; c.lights = new[] { r }; c.onMaterial = glowGreen;
            var post = new GameObject("Posts"); post.transform.SetParent(g.transform, false); Box(post, new Vector3(-5.6f, 3, 0), new Vector3(.6f, 6, .6f)); Box(post, new Vector3(5.6f, 3, 0), new Vector3(.6f, 6, .6f));
            return Prefab(g);
        }

        GameObject Loose(string name, Builder b, float mass, System.Action<GameObject> collider)
        {
            var g = Go(name, b.Save(name), palette); collider(g);
            var r = g.AddComponent<Rigidbody>(); r.mass = mass; r.angularDamping = .4f; r.linearDamping = .1f; return Prefab(g);
        }

        void Buildings()
        {
            string art = "Assets/_Game/Art/City/";
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(art + "GedungTexture" + n + ".jpg");
            var day = new List<GameObject>();
            string[] fbx = { "BuildingA1", "BuildingA1", "BuildingA1", "BuildingB", "BuildingC" }, tex = { "A1", "A2", "A3", "B1", "B1" };
            for (int i = 0; i < fbx.Length; i++)
            {
                var mat = Lit("Building" + i, UIKit.Hex(0xFFE6D8), .1f, T(tex[i]));
                // A flat lift turns the black facades into hazy sunset purple.
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", new Color(.16f, .085f, .15f)); EditorUtility.SetDirty(mat);
                var g = new GameObject("Building_" + i); var src = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(art + fbx[i] + ".FBX"), g.transform); src.name = "Model";
                Bounds b = default; bool first = true;
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var a = r.sharedMaterials; for (int k = 0; k < a.Length; k++) a[k] = mat; r.sharedMaterials = a; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                // Normalise: at most 40 m tall and 22 m wide, centred, standing on y = 0.
                float s = Mathf.Min(40f / b.size.y, 22f / Mathf.Max(b.size.x, b.size.z)); Vector3 foot = new Vector3(b.center.x, b.min.y, b.center.z) - src.transform.position;
                src.transform.localScale *= s; src.transform.localPosition = -foot * s;
                Debug.Log($"PROBE building {i} size {b.size * s}"); day.Add(Prefab(g));
            }
            buildings = day.ToArray();

            // Neon tower: dark box with a lit window texture and glowing edges.
            var wt = new Texture2D(64, 128, TextureFormat.RGB24, false); var rnd = new System.Random(4);
            Color[] lit = { UIKit.Hex(0xFFD58A), UIKit.Hex(0x7FE3FF), UIKit.Hex(0xFF8AD0) };
            for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++) wt.SetPixel(x, y, Color.black);
            for (int cy = 0; cy < 16; cy++) for (int cx = 0; cx < 8; cx++) { if (rnd.NextDouble() > .5) continue; var col = lit[rnd.Next(10) < 7 ? 0 : rnd.Next(1, 3)] * (float)(.5 + rnd.NextDouble() * .5); for (int y = 2; y < 6; y++) for (int x = 1; x < 6; x++) wt.SetPixel(cx * 8 + x, cy * 8 + y, col); }
            string wp = Root + "/Textures/NightWindows.png"; System.IO.File.WriteAllBytes(wp, wt.EncodeToPNG()); AssetDatabase.ImportAsset(wp);
            var night = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { enableInstancing = true };
            night.SetColor("_BaseColor", UIKit.Hex(0x1B2150)); night.EnableKeyword("_EMISSION"); night.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(wp)); night.SetTexture("_BaseMap", null); night.SetColor("_EmissionColor", Color.white * 1.5f); night.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            night = SaveAsset(night, Root + "/Materials/NightWindows.mat");
            var tower = Go("NeonTower", null, null); var body = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(body.GetComponent<Collider>()); body.name = "Body"; body.transform.SetParent(tower.transform, false); body.transform.localScale = new Vector3(16, 40, 16); body.transform.localPosition = Vector3.up * 20; body.GetComponent<Renderer>().sharedMaterial = night;
            var e = new Builder(); for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -8 : 8, z = i < 2 ? -8 : 8; e.Box(C.White, new Vector3(x, 20, z), new Vector3(.35f, 40, .35f)); }
            e.Box(C.White, new Vector3(0, 40, 8), new Vector3(16, .35f, .35f)).Box(C.White, new Vector3(0, 40, -8), new Vector3(16, .35f, .35f)).Box(C.White, new Vector3(8, 40, 0), new Vector3(.35f, .35f, 16)).Box(C.White, new Vector3(-8, 40, 0), new Vector3(.35f, .35f, 16));
            Go("Edges", e.Save("TowerEdges"), glowPink, tower.transform, false); neonTower = Prefab(tower);
        }

        // ---- particles -----------------------------------------------------
        public ParticleSystem MakeParticles(string name, Color a, Color b, float rate, float life, float size, float speed, Transform parent, bool world = true, bool additive = true)
        {
            var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false);
            var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); m.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed);
            m.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; m.maxParticles = 300; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = p.emission; e.rateOverTime = rate;
            var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(a.a * .7f, .4f), new GradientAlphaKey(0, 1) }); c.color = gr;
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial = additive ? fx : ghost; return p;
        }

        GameObject Burst(string name, Color a, Color b, int count, float life, float size, float speed, float gravity, bool additive, Color[] many = null)
        {
            var p = MakeParticles(name, a, b, 0, life, size, speed, null, true, additive); var m = p.main; m.loop = false; m.duration = 1; m.gravityModifier = gravity;
            if (many != null) { var g = new Gradient(); var k = new GradientColorKey[many.Length]; for (int i = 0; i < many.Length; i++) k[i] = new GradientColorKey(many[i], (i + 1f) / many.Length); g.SetKeys(k, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) }); g.mode = GradientMode.Fixed; var mc = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor }; m.startColor = mc; }
            var e = p.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            var s = p.shape; s.shapeType = many != null ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere; s.radius = .4f; if (many != null) { s.angle = 35; s.rotation = new Vector3(-90, 0, 0); }
            return Prefab(p.gameObject);
        }

        Material Fx(string name, bool additive, Texture tex)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); m.SetTexture("_BaseMap", tex); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_SrcBlendAlpha", 0); m.SetFloat("_DstBlendAlpha", 1); m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; return SaveAsset(m, Root + "/Materials/" + name + ".mat");
        }

        void Particles()
        {
            var glow = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/UI/glow.png"); var sq = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/UI/round.png");
            fx = Fx("FxAdd", true, glow); ghost = Fx("FxSmoke", false, glow); var paper = Fx("FxPaper", false, sq);
            coinBurst = Burst("CoinBurst", new Color(1, .85f, .3f), new Color(1, .75f, .2f), 8, .35f, .3f, 6, .5f, true);
            landBurst = Burst("LandBurst", new Color(1, .95f, .85f, .55f), new Color(.8f, .75f, .7f), 22, .8f, 2.2f, 7, -.05f, false);
            crashBurst = Burst("CrashBurst", new Color(1, .7f, .2f), new Color(.8f, .1f, 0), 45, .9f, 2.4f, 13, .5f, true);
            confetti = Burst("Confetti", Color.white, Color.white, 110, 2.6f, .32f, 16, .9f, false, new[] { UIKit.Red, UIKit.Yellow, UIKit.Green, UIKit.Blue, UIKit.Purple, UIKit.Orange });
            var pr = PrefabUtility.LoadPrefabContents(Root + "/Prefabs/Confetti.prefab"); pr.GetComponent<ParticleSystemRenderer>().sharedMaterial = paper; PrefabUtility.SaveAsPrefabAsset(pr, Root + "/Prefabs/Confetti.prefab"); PrefabUtility.UnloadPrefabContents(pr);
        }
    }
}
