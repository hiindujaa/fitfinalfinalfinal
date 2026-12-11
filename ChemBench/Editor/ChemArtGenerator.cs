using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChemBench.EditorTools
{
    /// <summary>
    /// ChemBench > Generate Art (Materials + Models).
    /// Makes the rendering side of the project: every material, and visual-only models (no gameplay scripts)
    /// for each piece of equipment, saved under Assets/ChemBench/Art. You then build the real GameObjects yourself:
    /// create an empty, drag the model in as a child, add the components and connect the fields.
    /// Safe to run again: it overwrites the art assets, not your scene or your own prefabs.
    /// </summary>
    public static class ChemArtGenerator
    {
        const string Root = "Assets/ChemBench/Art";
        const string MatDir = Root + "/Materials";
        const string MeshDir = Root + "/Meshes";
        const string ModelDir = Root + "/Models";

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Font font;

        [MenuItem("ChemBench/Generate Art (Materials + Models)", priority = 1)]
        public static void Generate()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(ModelDir);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mats.Clear();

            MakeMaterials();

            Save(TestTubeModel());
            Save(DropperModel());
            Save(DishModel());
            Save(CupModel());
            Save(BeakerModel());
            Save(BuretteModel());
            Save(BurnerModel());
            Save(WireLoopModel());
            Save(RackModel());
            Save(BenchModel());
            Save(ThermometerModel());
            Save(ArrowModel());
            Save(SpotRingModel());
            Save(BoardModel());
            Save(GraphModel());
            Save(PHChartModel());
            Save(ReticleModel());
            Save(RingModel("Lock Ring Model", 0.045f, 0.055f, "Guide Green"));
            Save(RingModel("Aim Ring Model", 0.03f, 0.036f, "Ring White"));
            Save(DiscModel("Shadow Disc Model", 0.5f, "Shadow"));
            Save(SphereModel("Drop", 0.005f, "Drop"));
            Save(SphereModel("Bubble", 0.003f, "Bubble"));
            Save(DiscModel("Puddle", 0.5f, "Puddle"));
            Save(LabelModel());
            Save(DesktopPropsModel());

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("ChemBench", "Art generated in Assets/ChemBench/Art:\n\n• Materials\n• Models (drag these into your GameObjects)\n• Drop, Bubble, Puddle effect prefabs", "OK");
        }

        // ================================================================ materials

        static void MakeMaterials()
        {
            M("Glass", "ChemBench/Glass", 217, 242, 255, 36);
            M("Cup Glass", "ChemBench/Glass", 245, 245, 240, 90);
            M("Liquid", "ChemBench/Liquid", 200, 230, 255, 80);
            M("Bench Top", "ChemBench/Solid", 41, 48, 59);
            M("Bench Edge", "ChemBench/Solid", 217, 140, 38);
            M("White", "ChemBench/Solid", 237, 237, 237);
            M("Card", "ChemBench/Solid", 242, 242, 237);
            M("Metal", "ChemBench/Solid", 150, 155, 165);
            M("Dark", "ChemBench/Solid", 35, 35, 38);
            M("Wood", "ChemBench/Solid", 140, 97, 56);
            M("Blue Handle", "ChemBench/Solid", 51, 115, 217);
            M("Red", "ChemBench/Solid", 217, 26, 26);
            M("Heat Mat", "ChemBench/Solid", 191, 184, 166);
            M("Ink", "ChemBench/Solid", 13, 13, 13);
            M("Gas Pipe", "ChemBench/Solid", 217, 90, 38);
            M("Floor", "ChemBench/Solid", 64, 64, 69);
            M("Desk", "ChemBench/Solid", 128, 120, 110);
            M("Flame Outer", "ChemBench/Unlit", 89, 140, 255, 115);
            M("Flame Inner", "ChemBench/Unlit", 140, 204, 255, 204);
            M("Sample Bead", "ChemBench/Unlit", 255, 255, 255, 255);
            M("Guide Green", "ChemBench/Unlit", 89, 255, 140, 230);
            M("Stream", "ChemBench/Unlit", 255, 255, 255, 255);
            M("Board Back", "ChemBench/Unlit", 13, 18, 26, 210);
            M("Graph Back", "ChemBench/Unlit", 247, 247, 242, 235);
            M("Graph Line", "ChemBench/Unlit", 217, 26, 115, 255);
            M("Graph Axes", "ChemBench/Unlit", 25, 25, 25, 255);
            M("Shadow", "ChemBench/Unlit", 0, 0, 0, 80);
            M("Puddle", "ChemBench/Unlit", 255, 255, 255, 140);
            M("Drop", "ChemBench/Unlit", 200, 230, 255, 230);
            M("Bubble", "ChemBench/Unlit", 255, 255, 255, 140);
            M("Ring White", "ChemBench/Unlit", 255, 255, 255, 150);
            M("Reticle", "ChemBench/Unlit", 89, 255, 140, 200);
            M("pH 1", "ChemBench/Solid", 217, 13, 26);
            M("pH 3", "ChemBench/Solid", 255, 115, 13);
            M("pH 5", "ChemBench/Solid", 255, 217, 26);
            M("pH 7", "ChemBench/Solid", 51, 191, 51);
            M("pH 9", "ChemBench/Solid", 26, 115, 230);
            M("pH 11", "ChemBench/Solid", 77, 51, 191);
            M("pH 13", "ChemBench/Solid", 128, 26, 153);
        }

        static void M(string name, string shader, int r, int g, int b, int a = 255)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogError($"[ChemBench] Shader {shader} not found"); return; }
            if (mat == null)
            {
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = sh;
            mat.SetColor("_Color", new Color(r / 255f, g / 255f, b / 255f, a / 255f));
            EditorUtility.SetDirty(mat);
            mats[name] = mat;
        }

        static Material Mat(string name) => mats[name];

        // ================================================================ shapes

        static readonly Vector2[] BeakerP = { new Vector2(0f, 0f), new Vector2(0.034f, 0f), new Vector2(0.034f, 0.095f) };
        static readonly Vector2[] DropperP = { new Vector2(0f, 0f), new Vector2(0.016f, 0f), new Vector2(0.016f, 0.045f), new Vector2(0.007f, 0.058f), new Vector2(0.005f, 0.068f) };
        static readonly Vector2[] TubeP = { new Vector2(0f, 0f), new Vector2(0.005f, 0.002f), new Vector2(0.0075f, 0.008f), new Vector2(0.0075f, 0.1f) };
        static readonly Vector2[] DishP = { new Vector2(0f, 0f), new Vector2(0.022f, 0.003f), new Vector2(0.034f, 0.012f) };

        /// <summary>Open-topped glass + closed liquid volume from an inner profile.</summary>
        static GameObject VesselModel(string name, Vector2[] p, string glassMat)
        {
            var go = new GameObject(name);
            var outer = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++) outer[i] = new Vector2(p[i].x + 0.0012f, i == 0 ? p[i].y - 0.0015f : p[i].y);
            Part("Glass", Lathe(outer, 40, true, false, name + " Glass"), Mat(glassMat), go.transform);
            var inner = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++) inner[i] = new Vector2(p[i].x * 0.97f, p[i].y + (i == 0 ? 0.0005f : 0f));
            Part("Liquid", Lathe(inner, 32, true, true, name + " Liquid"), Mat("Liquid"), go.transform);
            return go;
        }

        static GameObject TestTubeModel() => VesselModel("Test Tube Model", TubeP, "Glass");
        static GameObject DishModel() => VesselModel("Sample Dish Model", DishP, "Glass");
        static GameObject BeakerModel() => VesselModel("Beaker Model", BeakerP, "Glass");
        static GameObject CupModel() => VesselModel("Insulated Cup Model", BeakerP, "Cup Glass");

        static GameObject DropperModel()
        {
            var go = VesselModel("Dropper Bottle Model", DropperP, "Glass");
            Prim(PrimitiveType.Cylinder, "Collar", go.transform, new Vector3(0, 0.061f, 0), new Vector3(0.018f, 0.003f, 0.018f), "Dark");
            return go;
        }

        static GameObject BuretteModel()
        {
            const float r = 0.0055f, len = 0.56f;
            var go = new GameObject("Burette Stand Model");
            Prim(PrimitiveType.Cube, "Base", go.transform, new Vector3(0, 0.006f, 0.07f), new Vector3(0.12f, 0.012f, 0.12f), "Dark");
            Prim(PrimitiveType.Cylinder, "Rod", go.transform, new Vector3(0, 0.45f, 0.06f), new Vector3(0.012f, 0.45f, 0.012f), "Metal");
            Prim(PrimitiveType.Cube, "Clamp Arm", go.transform, new Vector3(0, 0.62f, 0.01f), new Vector3(0.008f, 0.008f, 0.1f), "Metal");
            Prim(PrimitiveType.Cube, "Clamp Jaw", go.transform, new Vector3(0, 0.62f, -0.04f), new Vector3(0.022f, 0.016f, 0.016f), "Dark");

            var tube = new GameObject("Tube").transform;
            tube.SetParent(go.transform, false);
            tube.localPosition = new Vector3(0, 0.255f, -0.04f);
            Part("Glass", Lathe(new[] { new Vector2(r + 0.0012f, -0.0015f), new Vector2(r + 0.0012f, len) }, 24, false, false, "Burette Glass"), Mat("Glass"), tube);
            Part("Liquid", Lathe(new[] { new Vector2(0f, 0.0005f), new Vector2(r * 0.95f, 0.0005f), new Vector2(r * 0.95f, len) }, 20, false, true, "Burette Liquid"), Mat("Liquid"), tube);
            Part("Jet", Lathe(new[] { new Vector2(0.0012f, -0.085f), new Vector2(0.003f, -0.04f), new Vector2(0.004f, -0.012f) }, 16, false, false, "Burette Jet"), Mat("Glass"), tube);

            // Scale: 0 at the top (50 mL in the tube), a tick every 1 mL, numbers every 10.
            var scale = new GameObject("Scale").transform;
            scale.SetParent(tube, false);
            float area = Mathf.PI * r * r;
            for (int i = 0; i <= 50; i++)
            {
                float y = (50 - i) * 1e-6f / area;
                float l = i % 5 == 0 ? 0.007f : 0.0035f;
                Prim(PrimitiveType.Cube, "Tick " + i, scale, new Vector3(-l * 0.5f, y, -r - 0.0013f), new Vector3(l, 0.0005f, 0.0004f), "Ink");
                if (i % 10 == 0) Text("Number " + i, scale, new Vector3(-0.012f, y, -r - 0.0015f), i.ToString(), 0.008f, new Color(0.1f, 0.1f, 0.1f));
            }

            var sc = new GameObject("Stopcock").transform;
            sc.SetParent(tube, false);
            sc.localPosition = new Vector3(0, -0.022f, 0);
            Prim(PrimitiveType.Cylinder, "Body", sc, Vector3.zero, new Vector3(0.012f, 0.006f, 0.012f), "White");
            var handle = new GameObject("Handle").transform;
            handle.SetParent(sc, false);
            handle.localPosition = new Vector3(0, 0, -0.012f);
            Prim(PrimitiveType.Cube, "Bar", handle, Vector3.zero, new Vector3(0.04f, 0.006f, 0.006f), "Blue Handle");
            return go;
        }

        static GameObject BurnerModel()
        {
            var go = new GameObject("Bunsen Burner Model");
            Prim(PrimitiveType.Cylinder, "Base", go.transform, new Vector3(0, 0.006f, 0), new Vector3(0.09f, 0.006f, 0.09f), "Dark");
            Prim(PrimitiveType.Cylinder, "Barrel", go.transform, new Vector3(0, 0.07f, 0), new Vector3(0.018f, 0.06f, 0.018f), "Metal");
            Prim(PrimitiveType.Cylinder, "Collar", go.transform, new Vector3(0, 0.03f, 0), new Vector3(0.026f, 0.008f, 0.026f), "Metal");
            Prim(PrimitiveType.Cube, "Gas Pipe", go.transform, new Vector3(0.05f, 0.012f, 0), new Vector3(0.06f, 0.008f, 0.008f), "Gas Pipe");
            var flame = new GameObject("Flame").transform;
            flame.SetParent(go.transform, false);
            flame.localPosition = new Vector3(0, 0.13f, 0);
            var outer = new GameObject("Outer").transform; outer.SetParent(flame, false);
            var inner = new GameObject("Inner").transform; inner.SetParent(flame, false);
            Part("Outer Mesh", Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.011f, 0.015f), new Vector2(0.009f, 0.05f), new Vector2(0f, 0.095f) }, 20, false, false, "Flame Outer"), Mat("Flame Outer"), outer);
            Part("Inner Mesh", Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.006f, 0.008f), new Vector2(0f, 0.032f) }, 16, false, false, "Flame Inner"), Mat("Flame Inner"), inner);
            flame.gameObject.SetActive(false);
            return go;
        }

        static GameObject WireLoopModel()
        {
            var go = new GameObject("Wire Loop Model");
            Prim(PrimitiveType.Cylinder, "Handle", go.transform, new Vector3(0, 0.006f, -0.06f), new Vector3(0.01f, 0.035f, 0.01f), "Dark").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Prim(PrimitiveType.Cube, "Wire", go.transform, new Vector3(0, 0.006f, 0.02f), new Vector3(0.0015f, 0.0015f, 0.09f), "Metal");
            var loop = Part("Loop", Ring(0.004f, 0.0055f, 20, "Wire Loop Ring"), Mat("Metal"), go.transform);
            loop.transform.localPosition = new Vector3(0, 0.006f, 0.07f);
            loop.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var bead = Part("Sample", Disc(0.004f, 16, "Sample Bead"), Mat("Sample Bead"), go.transform);
            bead.transform.localPosition = new Vector3(0, 0.006f, 0.07f);
            bead.transform.localRotation = Quaternion.Euler(90, 0, 0);
            bead.SetActive(false);
            return go;
        }

        static GameObject RackModel()
        {
            var go = new GameObject("Test Tube Rack Model");
            Prim(PrimitiveType.Cube, "Base", go.transform, new Vector3(0, 0.004f, 0), new Vector3(0.26f, 0.008f, 0.04f), "Wood");
            Prim(PrimitiveType.Cube, "Top Bar", go.transform, new Vector3(0, 0.06f, 0.012f), new Vector3(0.26f, 0.006f, 0.016f), "Wood");
            Prim(PrimitiveType.Cube, "Left End", go.transform, new Vector3(-0.13f, 0.032f, 0), new Vector3(0.006f, 0.064f, 0.04f), "Wood");
            Prim(PrimitiveType.Cube, "Right End", go.transform, new Vector3(0.13f, 0.032f, 0), new Vector3(0.006f, 0.064f, 0.04f), "Wood");
            return go;
        }

        static GameObject BenchModel()
        {
            var go = new GameObject("Lab Bench Model");
            Prim(PrimitiveType.Cube, "Top", go.transform, new Vector3(0, -0.01f, 0), new Vector3(0.9f, 0.02f, 0.5f), "Bench Top", keepCollider: true);
            Prim(PrimitiveType.Cube, "Front Edge", go.transform, new Vector3(0, 0.002f, -0.244f), new Vector3(0.9f, 0.006f, 0.012f), "Bench Edge");
            Prim(PrimitiveType.Cube, "White Tile", go.transform, new Vector3(0.18f, 0.0008f, 0.06f), new Vector3(0.16f, 0.0016f, 0.16f), "White");
            return go;
        }

        static GameObject ThermometerModel()
        {
            var go = new GameObject("Thermometer Model");
            Prim(PrimitiveType.Cylinder, "Rod", go.transform, new Vector3(0.015f, 0.057f, 0), new Vector3(0.005f, 0.062f, 0.005f), "White").transform.localRotation = Quaternion.Euler(0, 0, 12);
            Prim(PrimitiveType.Sphere, "Bulb", go.transform, new Vector3(0.027f, 0.012f, 0), Vector3.one * 0.008f, "Red");
            return go;
        }

        static GameObject ArrowModel()
        {
            var go = new GameObject("Arrow Model");
            Part("Arrow Mesh", Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.011f, 0.02f), new Vector2(0.004f, 0.02f), new Vector2(0.004f, 0.045f) }, 20, false, true, "Guide Arrow"), Mat("Guide Green"), go.transform);
            return go;
        }

        static GameObject SpotRingModel() => RingModel("Spot Ring Model", 0.035f, 0.042f, "Guide Green");

        static GameObject BoardModel()
        {
            var go = new GameObject("Instruction Board Model");
            Prim(PrimitiveType.Quad, "Backing", go.transform, new Vector3(0, 0, 0.002f), new Vector3(0.4f, 0.16f, 1f), "Board Back");
            Text("Title", go.transform, new Vector3(-0.19f, 0.07f, 0), "Title", 0.016f, new Color(0.45f, 1f, 0.6f), TextAnchor.UpperLeft);
            Text("Body", go.transform, new Vector3(-0.19f, 0.045f, 0), "Instructions appear here.", 0.012f, Color.white, TextAnchor.UpperLeft);
            return go;
        }

        static GameObject GraphModel()
        {
            var go = new GameObject("Graph Model");
            Prim(PrimitiveType.Quad, "Backing", go.transform, new Vector3(0.13f, 0.07f, 0.003f), new Vector3(0.36f, 0.22f, 1f), "Graph Back");
            Line("Axes", go.transform, "Graph Axes", 0.0012f, new[] { new Vector3(0, 0.16f, 0), Vector3.zero, new Vector3(0.3f, 0, 0) });
            Line("Curve", go.transform, "Graph Line", 0.0018f, new Vector3[0]);
            Line("Marker", go.transform, "Graph Axes", 0.001f, new Vector3[0]);
            Text("Y Label", go.transform, new Vector3(-0.02f, 0.172f, 0), "°C", 0.01f, Color.black);
            Text("Y Max", go.transform, new Vector3(-0.015f, 0.16f, 0), "30", 0.008f, Color.black);
            Text("Y Min", go.transform, new Vector3(-0.015f, 0f, 0), "18", 0.008f, Color.black);
            Text("X Label", go.transform, new Vector3(0.15f, -0.015f, 0), "volume of NaOH added (mL)", 0.009f, Color.black);
            return go;
        }

        static GameObject PHChartModel()
        {
            var go = new GameObject("pH Chart Model");
            Prim(PrimitiveType.Cube, "Card", go.transform, new Vector3(0, 0.001f, 0), new Vector3(0.3f, 0.002f, 0.07f), "Card");
            int[] ph = { 1, 3, 5, 7, 9, 11, 13 };
            for (int i = 0; i < ph.Length; i++)
            {
                float x = -0.12f + i * 0.04f;
                Prim(PrimitiveType.Cube, "pH " + ph[i], go.transform, new Vector3(x, 0.003f, 0.008f), new Vector3(0.035f, 0.002f, 0.035f), "pH " + ph[i]);
                Text("Number " + ph[i], go.transform, new Vector3(x, 0.005f, -0.022f), ph[i].ToString(), 0.012f, Color.black).transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            Text("Title", go.transform, new Vector3(0, 0.005f, 0.045f), "Universal indicator: pH", 0.012f, Color.white).transform.localRotation = Quaternion.Euler(90, 0, 0);
            return go;
        }

        static GameObject ReticleModel()
        {
            var go = new GameObject("Bench Reticle Model");
            float hx = 0.45f, hz = 0.25f, w = 0.006f;
            Prim(PrimitiveType.Cube, "Front", go.transform, new Vector3(0, 0.002f, -hz), new Vector3(hx * 2, 0.002f, w), "Reticle");
            Prim(PrimitiveType.Cube, "Back", go.transform, new Vector3(0, 0.002f, hz), new Vector3(hx * 2, 0.002f, w), "Reticle");
            Prim(PrimitiveType.Cube, "Left", go.transform, new Vector3(-hx, 0.002f, 0), new Vector3(w, 0.002f, hz * 2), "Reticle");
            Prim(PrimitiveType.Cube, "Right", go.transform, new Vector3(hx, 0.002f, 0), new Vector3(w, 0.002f, hz * 2), "Reticle");
            Part("Centre", Ring(0.05f, 0.06f, 40, "Reticle Ring"), Mat("Reticle"), go.transform).transform.localPosition = new Vector3(0, 0.002f, 0);
            return go;
        }

        static GameObject RingModel(string name, float inner, float outer, string mat)
        {
            var go = new GameObject(name);
            Part("Ring Mesh", Ring(inner, outer, 40, name), Mat(mat), go.transform);
            return go;
        }

        static GameObject DiscModel(string name, float radius, string mat)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(Disc(radius, 28, name + " Disc"));
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(mat);
            go.transform.localScale = new Vector3(0.1f, 1f, 0.1f);
            return go;
        }

        static GameObject SphereModel(string name, float size, string mat)
        {
            var go = Prim(PrimitiveType.Sphere, name, null, Vector3.zero, Vector3.one * size, mat);
            return go;
        }

        static GameObject LabelModel()
        {
            var tm = Text("Label", null, Vector3.zero, "Label", 0.016f, Color.white);
            tm.gameObject.AddComponent<Billboard>();
            return tm.gameObject;
        }

        static GameObject DesktopPropsModel()
        {
            var go = new GameObject("Desktop Props Model");
            Prim(PrimitiveType.Cube, "Desk", go.transform, new Vector3(0, 0.36f, 0.9f), new Vector3(1.7f, 0.72f, 1.0f), "Desk");
            Prim(PrimitiveType.Plane, "Floor", go.transform, Vector3.zero, Vector3.one, "Floor");
            return go;
        }

        // ================================================================ helpers

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, string mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat);
            return go;
        }

        static GameObject Part(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static TextMesh Text(string name, Transform parent, Vector3 pos, string text, float lineHeight, Color colour, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = lineHeight / 6.4f;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.color = colour;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return tm;
        }

        static void Line(string name, Transform parent, string mat, float width, Vector3[] points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = Mat(mat);
            lr.startWidth = lr.endWidth = width;
            lr.positionCount = points.Length;
            lr.SetPositions(points);
        }

        static Mesh SaveMesh(Mesh m)
        {
            string path = $"{MeshDir}/{m.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(m, existing);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Save(GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{ModelDir}/{go.name}.prefab");
            Object.DestroyImmediate(go);
        }

        // Revolve a (radius, height) profile around Y. Outward normals.
        static Mesh Lathe(IList<Vector2> profile, int segments, bool capBottom, bool capTop, string name)
        {
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var tris = new List<int>();
            int n = profile.Count, ring = segments + 1;
            for (int i = 0; i < n; i++)
            {
                Vector2 t = (profile[Mathf.Min(n - 1, i + 1)] - profile[Mathf.Max(0, i - 1)]).normalized;
                Vector2 n2 = new Vector2(t.y, -t.x);
                for (int j = 0; j <= segments; j++)
                {
                    float a = j / (float)segments * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    verts.Add(new Vector3(profile[i].x * c, profile[i].y, profile[i].x * s));
                    norms.Add(new Vector3(n2.x * c, n2.y, n2.x * s).normalized);
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < segments; j++)
                {
                    int a = i * ring + j, b = a + 1, c = a + ring, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
            if (capBottom && profile[0].x > 1e-5f) Cap(verts, norms, tris, profile[0], segments, false);
            if (capTop && profile[n - 1].x > 1e-5f) Cap(verts, norms, tris, profile[n - 1], segments, true);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
            return mesh;
        }

        static void Cap(List<Vector3> verts, List<Vector3> norms, List<int> tris, Vector2 p, int segments, bool top)
        {
            Vector3 nrm = top ? Vector3.up : Vector3.down;
            int centre = verts.Count;
            verts.Add(new Vector3(0, p.y, 0)); norms.Add(nrm);
            for (int j = 0; j <= segments; j++)
            {
                float a = j / (float)segments * Mathf.PI * 2f;
                verts.Add(new Vector3(p.x * Mathf.Cos(a), p.y, p.x * Mathf.Sin(a))); norms.Add(nrm);
            }
            for (int j = 0; j < segments; j++)
            {
                int v0 = centre + 1 + j, v1 = v0 + 1;
                if (top) { tris.Add(centre); tris.Add(v1); tris.Add(v0); }
                else { tris.Add(centre); tris.Add(v0); tris.Add(v1); }
            }
        }

        static Mesh Disc(float radius, int segments, string name) =>
            Lathe(new[] { new Vector2(0f, 0f), new Vector2(radius, 0f) }, segments, false, true, name);

        static Mesh Ring(float inner, float outer, int segments, string name)
        {
            var verts = new List<Vector3>(); var tris = new List<int>();
            for (int j = 0; j <= segments; j++)
            {
                float a = j / (float)segments * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts.Add(d * inner); verts.Add(d * outer);
            }
            for (int j = 0; j < segments; j++)
            {
                int a = j * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
