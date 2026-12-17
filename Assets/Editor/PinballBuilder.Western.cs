using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static partial class PinballBuilder
{
    sealed class WesternArt
    {
        public readonly Material Dark, Rust, Teal, Brass, Copper, Ivory, Lamp, Red, Print, Stone;

        public WesternArt()
        {
            Dark = Surface("Western_Dark", 0x34252A);
            Rust = Surface("Western_Rust", 0xAE4C35);
            Teal = Surface("Western_Teal", 0x246C60);
            Brass = Surface("Western_Brass", 0xE2B461, 0.58f, 0.42f);
            Copper = Surface("Western_Copper", 0xA65A37, 0.37f, 0.22f);
            Ivory = Surface("Western_Ivory", 0xFFE2A3, 0.5f);
            Lamp = Surface("Western_Lamp", 0xFFC768, glow: 1.3f);
            Red = Surface("Western_Red", 0xE23320, glow: 1.6f);
            Stone = Surface("Western_Stone", 0xB99B87);
            Print = Surface("Western_Print", 0xFFFFFF, 0.35f);
            Print.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Playfield_CopperGulch.jpg"));
            EditorUtility.SetDirty(Print);

            var modelMaterials = new Dictionary<string, Material>
            {
                ["TownTrim"] = Dark, ["TownRust"] = Rust, ["TownTeal"] = Teal, ["TownSign"] = Brass,
                ["TownGoldGlass"] = Lamp, ["TownRedGlass"] = Red, ["TownIvory"] = Ivory,
                ["TownEnamel"] = Surface("Western_Enamel", 0xFFF2CF, 0.39f),
                ["TownMouth"] = Surface("Western_Mouth", 0x412720, 0.23f),
                ["TownTealGlass"] = Surface("Western_JadeLamp", 0x47D5A5, glow: 0.9f),
                ["TownCactus"] = Surface("Western_Cactus", 0x338956),
                ["TownHat"] = Surface("Western_Hat", 0x78442E),
                ["WeedBark"] = Surface("Western_WeedBark", 0x825131),
                ["WeedOchre"] = Surface("Western_WeedOchre", 0xBA8049),
                ["WeedStraw"] = Surface("Western_WeedStraw", 0xE2B777),
            };
            foreach (string model in new[]
            {
                "DustySaloon", "AssayOffice", "CopperMine", "CopperSheriff", "CopperCactus",
                "CopperWaterTower", "CopperMineCart", "CopperTumbleweed",
            })
            {
                string path = $"Assets/Models/{model}.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                foreach (var source in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
                    if (source is Material material && modelMaterials.TryGetValue(material.name, out var ours))
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), ours);
                importer.SaveAndReimport();
            }
        }
    }

    static Color Paint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    static Material Surface(string name, int rgb, float smooth = 0.32f, float metal = 0f, float glow = 0f)
    {
        var color = Paint(rgb);
        var mat = Mat(name, color);
        mat.color = color;
        mat.SetFloat("_Smoothness", smooth);
        mat.SetFloat("_Metallic", metal);
        if (glow > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color.linear * glow);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Deco(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
        Material mat, Vector3 euler = default)
    {
        var go = Prim(type, name, parent, pos, scale, mat);
        go.transform.localEulerAngles = euler;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Transform Group(string name, Transform parent, Vector3 pos = default, float yaw = 0f)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.localPosition = pos;
        root.localEulerAngles = new Vector3(0f, yaw, 0f);
        return root;
    }

    static GameObject Model(string name, Transform parent, Vector3 pos, Vector3 euler, float scale = 1f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{name}.fbx");
        var go = Place(prefab, parent, pos);
        go.transform.localEulerAngles = euler;
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    static void Plaque(string title, Transform parent, Vector3 pos, Vector2 size, Color color, float yaw = 0f)
    {
        var go = new GameObject(title, typeof(RectTransform), typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
        var label = go.GetComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = size;
        label.text = title;
        label.fontSize = size.y * 10f;
        label.enableAutoSizing = true;
        label.fontSizeMin = size.y * 4f;
        label.fontSizeMax = label.fontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void BumperArt(Transform root, WesternArt art)
    {
        // Верхняя крышка идёт первой в иерархии: её рендерер вспыхивает от удара.
        Deco(PrimitiveType.Cylinder, "Cap", root, new Vector3(0f, 0.19f, 0f), new Vector3(1.02f, 0.10f, 1.02f), art.Ivory);
        Deco(PrimitiveType.Cylinder, "Light Ring", root, new Vector3(0f, 0.05f, 0f), new Vector3(1.08f, 0.065f, 1.08f), art.Lamp);
        Deco(PrimitiveType.Cylinder, "Rubber Skirt", root, new Vector3(0f, -0.19f, 0f), new Vector3(1f, 0.18f, 1f), art.Copper);
        Deco(PrimitiveType.Cylinder, "Foot", root, new Vector3(0f, -0.41f, 0f), new Vector3(1.09f, 0.075f, 1.09f), art.Dark);
        Model("CopperCactus", root, new Vector3(0f, 0.28f, 0f), Vector3.zero, 0.76f);
    }

    static void FlipperArt(Transform root, bool left, WesternArt art)
    {
        float side = left ? 1f : -1f;
        Deco(PrimitiveType.Cube, "Sidewall", root, new Vector3(side * 0.88f, 0.3f, 0f),
            new Vector3(1.55f, 0.44f, 0.35f), art.Rust);
        Deco(PrimitiveType.Cube, "Ivory Face", root, new Vector3(side * 0.88f, 0.54f, 0f),
            new Vector3(1.55f, 0.08f, 0.32f), art.Ivory);
        foreach (float x in new[] { 0.13f, 1.65f })
        {
            Deco(PrimitiveType.Cylinder, "Rounded End", root, new Vector3(side * x, 0.31f, 0f),
                new Vector3(0.35f, 0.22f, 0.35f), art.Rust);
            Deco(PrimitiveType.Cylinder, "Rounded Face", root, new Vector3(side * x, 0.54f, 0f),
                new Vector3(0.32f, 0.04f, 0.32f), art.Ivory);
        }
        Deco(PrimitiveType.Cylinder, "Bolt", root, new Vector3(side * 0.13f, 0.59f, 0f),
            new Vector3(0.16f, 0.019f, 0.16f), art.Brass);
    }

    static GameObject Tombstone(WesternArt art)
    {
        var root = new GameObject("Target_Tombstone");
        root.AddComponent<BoxCollider>().size = new Vector3(0.55f, 0.8f, 0.3f);
        root.AddComponent<DropTarget>();
        Deco(PrimitiveType.Cube, "Plinth", root.transform, new Vector3(0f, -0.31f, 0f),
            new Vector3(0.61f, 0.18f, 0.34f), art.Dark);
        Deco(PrimitiveType.Cube, "Stone", root.transform, new Vector3(0f, -0.04f, 0f),
            new Vector3(0.55f, 0.51f, 0.28f), art.Stone);
        Deco(PrimitiveType.Cylinder, "Rounded Crest", root.transform, new Vector3(0f, 0.19f, 0f),
            new Vector3(0.55f, 0.14f, 0.55f), art.Stone, new Vector3(90f, 0f, 0f));
        Plaque("RIP", root.transform, new Vector3(0f, 0.12f, -0.147f), new Vector2(0.48f, 0.19f), Paint(0x362123));
        return root;
    }

    static GameObject Slingshot(PhysicsMaterial physics, WesternArt art)
    {
        // Передняя грань треугольника совпадает с рабочей гранью прежнего слингшота.
        const string meshPath = "Assets/Models/SlingshotWedge.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Slingshot Wedge" };
            mesh.vertices = new[]
            {
                new Vector3(-1f, -0.4f, 0.15f), new Vector3(1f, -0.4f, 0.15f), new Vector3(0.10f, -0.4f, -0.95f),
                new Vector3(-1f, 0.4f, 0.15f), new Vector3(1f, 0.4f, 0.15f), new Vector3(0.10f, 0.4f, -0.95f),
            };
            mesh.triangles = new[] { 2, 1, 0, 3, 4, 5, 0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4, 2, 0, 3, 2, 3, 5 };
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, meshPath);
        }

        var root = new GameObject("Slingshot", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        root.GetComponent<MeshFilter>().sharedMesh = mesh;
        root.GetComponent<MeshRenderer>().sharedMaterial = art.Copper;
        var body = root.GetComponent<MeshCollider>();
        body.sharedMesh = mesh;
        body.sharedMaterial = physics;
        var lid = Group("Ivory Lid", root.transform, new Vector3(0f, 0.40f, -0.03f));
        lid.localScale = new Vector3(0.92f, 0.12f, 0.89f);
        lid.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        lid.gameObject.AddComponent<MeshRenderer>().sharedMaterial = art.Ivory;
        foreach (var p in new[] { new Vector3(-0.74f, 0.46f, 0.03f), new Vector3(0.73f, 0.46f, 0.03f), new Vector3(0.1f, 0.46f, -0.68f) })
            Deco(PrimitiveType.Cylinder, "Rivet", root.transform, p, new Vector3(0.105f, 0.025f, 0.105f), art.Brass);
        const float inlayY = 0.454f;
        Tube("Saguaro", root.transform, new Vector3(0.04f, inlayY, -0.57f),
            new Vector3(0.04f, inlayY, -0.055f), 0.045f, art.Teal);
        foreach (float side in new[] { -1f, 1f })
        {
            float elbow = side > 0f ? -0.32f : -0.25f;
            var bend = new Vector3(0.04f + 0.17f * side, inlayY, elbow);
            Tube("Saguaro Arm", root.transform, new Vector3(0.04f, inlayY, elbow), bend, 0.034f, art.Teal);
            Tube("Saguaro Tip", root.transform, bend, bend + Vector3.forward * 0.15f, 0.034f, art.Teal);
        }
        Tube("Active Edge", root.transform, new Vector3(-0.92f, 0.25f, 0.161f), new Vector3(0.92f, 0.25f, 0.161f), 0.045f, art.Red);
        root.AddComponent<Bumper>().kickImpulse = 3.9f;
        return root;
    }

    static GameObject ReboundPost(PhysicsMaterial physics, WesternArt art)
    {
        var root = new GameObject("ReboundPost");
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = Vector3.up * 0.26f;
        collider.radius = 0.21f;
        collider.height = 0.52f;
        collider.sharedMaterial = physics;
        Deco(PrimitiveType.Cylinder, "Cap", root.transform, new Vector3(0f, 0.46f, 0f),
            new Vector3(0.42f, 0.056f, 0.42f), art.Ivory);
        Deco(PrimitiveType.Cylinder, "Rubber", root.transform, new Vector3(0f, 0.25f, 0f),
            new Vector3(0.42f, 0.19f, 0.42f), art.Rust);
        Deco(PrimitiveType.Cylinder, "Copper Button", root.transform, new Vector3(0f, 0.53f, 0f),
            new Vector3(0.19f, 0.027f, 0.19f), art.Lamp);
        root.AddComponent<Bumper>().kickImpulse = 2.5f;
        return root;
    }

    static void WesternGuideWalls(Transform table, WesternArt art, PhysicsMaterial physics)
    {
        // Концы заходят в существующие борта. Игровая сторона скосов направляет шар в открытое поле.
        var guides = Group("Rebound Walls", table);
        RicochetWall(guides, "Cactus Ridge", art, physics,
            new(-5.59f, 0f, 0.01f), new(-4.65f, 0f, -1.12f),
            new(-4.65f, 0f, -2.37f), new(-5.59f, 0f, -3.34f));
        RicochetWall(guides, "Assay Fence", art, physics,
            new(4.41f, 0f, 0.20f), new(3.84f, 0f, 1.05f),
            new(3.84f, 0f, 3.07f), new(4.41f, 0f, 3.94f));
        RicochetWall(guides, "Boot Hill Fence", art, physics,
            new(-5.59f, 0f, 0.59f), new(-4.97f, 0f, 1.32f),
            new(-4.97f, 0f, 2.67f), new(-5.59f, 0f, 3.43f));
    }

    static void RicochetWall(Transform parent, string name, WesternArt art, PhysicsMaterial physics, params Vector3[] path)
    {
        var wall = Group(name, parent);
        for (int i = 1; i < path.Length; i++)
        {
            var delta = path[i] - path[i - 1];
            var center = (path[i] + path[i - 1]) * 0.5f;
            float yaw = Mathf.Atan2(-delta.z, delta.x) * Mathf.Rad2Deg;
            var segment = Prim(PrimitiveType.Cube, "Wooden Guide", wall, center + Vector3.up * 0.24f,
                new Vector3(delta.magnitude + 0.14f, 0.48f, 0.18f), art.Copper, yaw);
            segment.GetComponent<Collider>().sharedMaterial = physics;
            Tube("Brass Edge", wall, path[i - 1] + Vector3.up * 0.52f,
                path[i] + Vector3.up * 0.52f, 0.039f, art.Brass);
            Deco(PrimitiveType.Cylinder, "Rivet", wall, path[i - 1] + Vector3.up * 0.54f,
                new Vector3(0.16f, 0.025f, 0.16f), art.Lamp);
        }
    }

    static void WesternTown(Transform table, WesternArt art, PhysicsMaterial physics)
    {
        var town = Group("Copper Gulch", table);
        var saloon = Group("Dusty Saloon", town, new Vector3(-3.65f, 0f, 8.00f), 7f);
        Model("DustySaloon", saloon, Vector3.zero, Vector3.zero);
        Collider("Foundation", saloon, new Vector3(0f, 0.34f, 0f), new Vector3(2.49f, 0.68f, 0.93f), false);
        Plaque("SALOON", saloon, new Vector3(0f, 1.36f, -0.508f), new Vector2(1.62f, 0.18f), Paint(0x2F201A));
        Point("Porch Light", saloon, new Vector3(0f, 1.0f, -0.6f), Paint(0xFFAD54), 1.35f, 3.2f);

        var office = Group("Assay Office", town, new Vector3(3.75f, 0f, 2.45f), 79f);
        Model("AssayOffice", office, Vector3.zero, Vector3.zero);
        Collider("Foundation", office, new Vector3(0f, 0.34f, 0f), new Vector3(1.98f, 0.68f, 0.92f), false);
        Plaque("ASSAY", office, new Vector3(0f, 1.22f, -0.508f), new Vector2(1.38f, 0.18f), Paint(0x2F201A));
        Point("Window Light", office, new Vector3(0f, 0.75f, -0.55f), Paint(0x46CF94), 0.65f, 2.6f);

        var mine = Group("Copper Mine", town, new Vector3(4.5f, 0.94f, 9.3f), 36f);
        Model("CopperMine", mine, Vector3.zero, Vector3.zero, 0.89f);
        Plaque("MINE", mine, new Vector3(0f, 1.24f, -0.36f), new Vector2(1f, 0.19f), Paint(0x2F201A));
        Deco(PrimitiveType.Cube, "Mine Platform", mine, new Vector3(0f, 0.055f, 0f),
            new Vector3(1.56f, 0.13f, 0.88f), art.Dark);

        var tower = Group("Water Tower", town, new Vector3(-4.54f, 0.99f, 9.55f), -9f);
        Deco(PrimitiveType.Cube, "Tower Platform", tower, new Vector3(0f, 0.04f, 0f),
            new Vector3(0.91f, 0.09f, 0.84f), art.Dark);
        Model("CopperWaterTower", tower, Vector3.up * 0.08f, Vector3.zero, 0.83f);

        var siding = Group("Mine Cart Siding", town, new Vector3(3.97f, 0f, 4.91f));
        Prim(PrimitiveType.Cube, "Rail Bed", siding, new Vector3(0f, 0.26f, 0f),
            new Vector3(0.72f, 0.52f, 1.65f), art.Dark).GetComponent<Collider>().sharedMaterial = physics;
        for (int i = -3; i <= 3; i++)
            Deco(PrimitiveType.Cube, "Railroad Tie", siding, new Vector3(0f, 0.55f, i * 0.22f),
                new Vector3(0.68f, 0.068f, 0.095f), art.Copper);
        foreach (float x in new[] { -0.21f, 0.21f })
            Tube("Rail", siding, new Vector3(x, 0.60f, -0.76f), new Vector3(x, 0.60f, 0.76f), 0.028f, art.Brass);
        Model("CopperMineCart", siding, new Vector3(0f, 0.61f, 0.04f), Vector3.zero, 0.72f);

        Model("CopperCactus", town, new Vector3(-5.27f, 0f, 10.12f), new Vector3(0f, 20f, 0f), 1.4f);
        Model("CopperCactus", town, new Vector3(3.3f, 0f, 10.15f), new Vector3(0f, -10f, 0f), 1.55f);
        Model("CopperCactus", town, new Vector3(-5.06f, 0f, -7.9f), new Vector3(0f, 30f, 0f), 1.35f);
        Model("CopperCactus", town, new Vector3(-5.23f, 0f, 1.87f), new Vector3(0f, 79f, 0f), 1.08f);
        Model("CopperCactus", town, new Vector3(-5.15f, 0f, -1.75f), new Vector3(0f, 36f, 0f), 1.46f);
        Model("CopperCactus", town, new Vector3(-5.26f, 0f, -2.36f), new Vector3(0f, 65f, 0f), 0.78f);
        Model("CopperCactus", town, new Vector3(4.20f, 0f, 0.79f), new Vector3(0f, -52f, 0f), 0.88f);
        Model("CopperCactus", town, new Vector3(3.70f, 0f, -7.68f), new Vector3(0f, -16f, 0f), 1.40f);
        Model("CopperCactus", town, new Vector3(4.01f, 0f, -8.34f), new Vector3(0f, 38f, 0f), 0.79f);
        Point("Sheriff Light", town, new Vector3(XC, 1.55f, 6.55f), Paint(0xFFAF4C), 1.25f, 3.5f);
    }

    static void WesternRails(Transform table, WesternArt art)
    {
        var rails = Group("Lantern Rails", table);
        Rail(rails, "Crown", art, new(-5.47f, 0f, 5.2f), new(-5.45f, 0f, 7.7f), new(-4.84f, 0f, 9.62f),
            new(-3.9f, 0f, 10.42f), new(-2.2f, 0f, 10.53f), new(1.7f, 0f, 10.53f),
            new(3.31f, 0f, 10.39f), new(4.6f, 0f, 9.75f), new(5.43f, 0f, 8.27f), new(5.46f, 0f, 6f));
        Rail(rails, "Shooter Lane", art, new(4.40f, 0f, 7.72f), new(4.40f, 0f, 5.0f), new(4.40f, 0f, 2.7f), new(4.40f, 0f, 0.1f),
            new(4.40f, 0f, -2.65f), new(4.40f, 0f, -5.15f), new(4.40f, 0f, -8.0f), new(4.40f, 0f, -10.35f));
        Rail(rails, "West Return", art, new(-5.47f, 0f, -2.7f), new(-5.46f, 0f, -4.7f),
            new(-5.28f, 0f, -5.43f), new(-4.82f, 0f, -6.03f), new(-3.36f, 0f, -7.26f));
    }

    static void Rail(Transform parent, string name, WesternArt art, params Vector3[] path)
    {
        var rail = Group(name, parent);
        for (int i = 0; i < path.Length; i++)
        {
            Tube("Stanchion", rail, path[i] + Vector3.up * 0.48f, path[i] + Vector3.up * 1.30f, 0.036f, art.Brass);
            if (i == 0) continue;
            Tube("Lower", rail, path[i - 1] + Vector3.up * 0.99f, path[i] + Vector3.up * 0.99f, 0.026f, art.Brass);
            Tube("Upper", rail, path[i - 1] + Vector3.up * 1.26f, path[i] + Vector3.up * 1.26f, 0.026f, art.Lamp);
        }
    }

    static void Tube(string name, Transform parent, Vector3 a, Vector3 b, float radius, Material mat)
    {
        var offset = b - a;
        var segment = Deco(PrimitiveType.Cylinder, name, parent, (a + b) * 0.5f,
            new Vector3(2f * radius, offset.magnitude * 0.5f + 0.008f, 2f * radius), mat);
        segment.transform.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
    }

    static void WesternCabinet(Transform table, WesternArt art)
    {
        var cabinet = Group("Cabinet", table);
        Deco(PrimitiveType.Cube, "Body", cabinet, new Vector3(0f, -1.32f, -0.28f), new Vector3(12.7f, 2.15f, 23.65f), art.Dark);
        foreach (float x in new[] { -6.18f, 6.18f })
        {
            Deco(PrimitiveType.Cube, "Side", cabinet, new Vector3(x, 0.06f, -0.24f), new Vector3(0.42f, 1.82f, 23.5f), art.Dark);
            Deco(PrimitiveType.Cube, "Brass Lip", cabinet, new Vector3(x, 1.01f, -0.24f), new Vector3(0.49f, 0.105f, 23.5f), art.Brass);
            Deco(PrimitiveType.Cube, "Side Inlay", cabinet, new Vector3(x * 1.035f, -0.53f, -0.24f),
                new Vector3(0.045f, 0.15f, 22.8f), art.Rust);
            Plaque("TUMBLEWEED TERROR", cabinet, new Vector3(x * 1.04f, -1.25f, -0.24f),
                new Vector2(16.0f, 1.1f), Paint(0xE5A455), x < 0f ? 90f : -90f);
            foreach (float z in new[] { -10.95f, 10.3f })
                Deco(PrimitiveType.Cube, "Leg", cabinet, new Vector3(x * 0.94f, -3.1f, z),
                    new Vector3(0.28f, 2.5f, 0.34f), art.Copper);
        }
        Deco(PrimitiveType.Cube, "Apron", cabinet, new Vector3(0f, 0.29f, -11.71f), new Vector3(12.8f, 1.43f, 0.49f), art.Dark);
        Deco(PrimitiveType.Cube, "Lockdown Bar", cabinet, new Vector3(0f, 1.015f, -11.71f),
            new Vector3(12.83f, 0.105f, 0.49f), art.Brass);
        foreach (float x in new[] { -0.74f, 0.74f })
        {
            Deco(PrimitiveType.Cube, "Coin Bezel", cabinet, new Vector3(x, -0.45f, -12.11f), new Vector3(0.86f, 0.92f, 0.18f), art.Brass);
            Deco(PrimitiveType.Cube, "Coin Insert", cabinet, new Vector3(x, -0.45f, -12.22f), new Vector3(0.62f, 0.68f, 0.1f), art.Red);
        }
        Tube("Plunger Handle", cabinet, new Vector3(4.96f, 0.26f, -11.93f), new Vector3(4.96f, 0.26f, -12.67f), 0.11f, art.Brass);
        Deco(PrimitiveType.Sphere, "Plunger Grip", cabinet, new Vector3(4.96f, 0.26f, -12.65f), new Vector3(0.5f, 0.48f, 0.42f), art.Dark);
        var marquee = Group("Marquee", cabinet, new Vector3(0f, 1f, 11.20f));
        marquee.localEulerAngles = new Vector3(17f, 0f, 0f);
        Deco(PrimitiveType.Cube, "Frame", marquee, new Vector3(0f, 1.15f, 0f), new Vector3(12.78f, 2.4f, 0.50f), art.Brass);
        Deco(PrimitiveType.Cube, "Panel", marquee, new Vector3(0f, 1.15f, -0.26f), new Vector3(12.2f, 1.94f, 0.10f), art.Rust);
        Plaque("TUMBLEWEED TERROR", marquee, new Vector3(0f, 1.15f, -0.317f), new Vector2(10.88f, 1.40f), Paint(0xFFE0A0));
    }

    static void WesternLighting()
    {
        var sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.transform.eulerAngles = new Vector3(55f, -27f, 0f);
        sun.color = Paint(0xFFE6C4);
        sun.intensity = 1.30f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.61f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Paint(0x998DA7);
        RenderSettings.ambientEquatorColor = Paint(0x66505C);
        RenderSettings.ambientGroundColor = Paint(0x44332F);
        var floor = Surface("Western_Showroom", 0x3B3037, 0.1f);
        Deco(PrimitiveType.Cube, "Showroom Floor", null, new Vector3(0f, -4.45f, 0f), new Vector3(200f, 0.2f, 200f), floor);
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/CopperGulchBloom.asset");
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, "Assets/Settings/CopperGulchBloom.asset");
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.17f);
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        var volume = new GameObject("Playfield Bloom", typeof(Volume)).GetComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    static void ScoreBarrel(Transform canvas, UIManager ui)
    {
        var barrel = new GameObject("Barrel", typeof(RectTransform), typeof(RawImage));
        var frame = (RectTransform)barrel.transform;
        frame.SetParent(canvas, false);
        frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one;
        frame.anchoredPosition = new Vector2(-54f, -48f);
        frame.sizeDelta = new Vector2(348f, 174f);
        var art = barrel.GetComponent<RawImage>();
        art.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/ScoreBarrel.png");
        art.raycastTarget = false;

        var title = Label(frame, "Title", "СЧЁТ", 23f, TextAlignmentOptions.Center,
            Vector2.one * 0.5f, new Vector2(0f, 42f), new Vector2(126f, 32f));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 9f;
        title.color = Paint(0xFFE6A5);
        title.raycastTarget = false;

        var digits = Label(frame, "Score", "<mspace=47>00000</mspace>", 58f, TextAlignmentOptions.Center,
            Vector2.one * 0.5f, new Vector2(0f, -9f), new Vector2(235f, 62f));
        digits.color = Paint(0x31231D);
        digits.fontStyle = FontStyles.Bold;
        digits.textWrappingMode = TextWrappingModes.NoWrap;
        digits.enableAutoSizing = true;
        digits.fontSizeMin = 22f;
        digits.fontSizeMax = 58f;
        digits.raycastTarget = false;
        ui.barrelText = digits;
        ui.barrelReelStep = 47;
    }

    static void Point(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        var light = Group(name, parent, position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }
}
