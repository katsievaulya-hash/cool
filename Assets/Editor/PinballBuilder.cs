using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

// Генератор прототипа из примитивов: материалы, префабы, сцены MainMenu и Table, Build Settings.
// Меню Unity: Pinball → Build Prototype.
// ВНИМАНИЕ: каждый запуск ПЕРЕЗАПИСЫВАЕТ сцены и префабы, которые создаёт (материалы переиспользуются).
// Когда начнёте править сцену руками — больше не запускайте (или удалите этот файл).
public static partial class PinballBuilder
{
    const string MenuScene = "Assets/Scenes/MainMenu.unity";
    const string TableScene = "Assets/Scenes/Table.unity";
    const string TmpSettings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    const float XC = -0.6f; // центр игрового поля по X (справа от него шахта плунжера)

    // Координаты стола: X — влево/вправо, Z — от игрока (-11) к дальнему краю (+11), пол на Y = 0.
    // Элемент слева (x, z) зеркалится вправо в (Mirror(x), z) с поворотом -угол.
    static float Mirror(float x) => 2 * XC - x;

    [MenuItem("Pinball/Build Prototype")]
    public static void Build()
    {
        if (!File.Exists(TmpSettings))
        {
            // Шрифты TextMeshPro импортируются асинхронно — продолжим сборку, когда импорт закончится
            AssetDatabase.importPackageCompleted += OnTmpImported;
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            Debug.Log("Импортирую шрифты TextMeshPro, затем сборка продолжится сама. Если нет — ещё раз Pinball → Build Prototype");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (var dir in new[] { "Scenes", "Prefabs", "Materials", "PhysicsMaterials" })
            Directory.CreateDirectory("Assets/" + dir);
        AssetDatabase.Refresh();

        BuildMenuScene();
        BuildTableScene();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(TableScene, true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("Pinball: прототип собран. Сцены в Assets/Scenes, префабы в Assets/Prefabs.");
    }

    static void OnTmpImported(string package)
    {
        AssetDatabase.importPackageCompleted -= OnTmpImported;
        Build();
    }

    // ---------- Сцена стола ----------

    static void BuildTableScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var art = new WesternArt();
        var mTable = art.Rust;
        var mWall = art.Dark;
        var mBall = Mat("Ball", new Color(0.85f, 0.85f, 0.9f));
        mBall.SetFloat("_Metallic", 0.54f);
        mBall.SetFloat("_Smoothness", 0.86f);
        EditorUtility.SetDirty(mBall);

        var pBall = PhysMat("Ball", 0.3f, 0.1f);
        const float rebound = 0.45f;
        var pBumper = PhysMat("Bumper", rebound, 0.1f);
        pBumper.bounciness = rebound;
        EditorUtility.SetDirty(pBumper);

        // ----- Префабы элементов -----
        var ballGo = Prim(PrimitiveType.Sphere, "Ball", null, Vector3.zero, Vector3.one * 0.5f, mBall);
        ballGo.GetComponent<Collider>().sharedMaterial = pBall;
        var ballRb = ballGo.AddComponent<Rigidbody>();
        ballRb.interpolation = RigidbodyInterpolation.Interpolate;
        ballRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        ballGo.AddComponent<Ball>();
        var ballPrefab = SavePrefab(ballGo, "Ball");

        var flipperL = SavePrefab(Flipper("Flipper_L", true, art), "Flipper_L");
        var flipperR = SavePrefab(Flipper("Flipper_R", false, art), "Flipper_R");

        var bumperGo = Prim(PrimitiveType.Cylinder, "Bumper_Cactus", null, Vector3.zero, new Vector3(1f, 0.5f, 1f), art.Dark);
        Object.DestroyImmediate(bumperGo.GetComponent<Collider>()); // у цилиндра-примитива коллайдер-капсула, нужен цилиндр
        var mc = bumperGo.AddComponent<MeshCollider>();
        mc.sharedMesh = bumperGo.GetComponent<MeshFilter>().sharedMesh;
        mc.sharedMaterial = pBumper;
        Object.DestroyImmediate(bumperGo.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(bumperGo.GetComponent<MeshFilter>());
        BumperArt(bumperGo.transform, art);
        bumperGo.AddComponent<Bumper>();
        var bumperPrefab = SavePrefab(bumperGo, "Bumper_Cactus");

        var slingPrefab = SavePrefab(Slingshot(pBumper, art), "Slingshot");
        var reboundPrefab = SavePrefab(ReboundPost(pBumper, art), "ReboundPost");

        var stonePrefab = SavePrefab(Tombstone(art), "Target_Tombstone");

        var skullPrefab = SavePrefab(Skull(art), "SkullBoss");

        var weedGo = Prim(PrimitiveType.Sphere, "Tumbleweed", null, new Vector3(0f, 0.4f, 0f), Vector3.one * 0.8f, null);
        var weedModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/CopperTumbleweed.fbx");
        // Рендерер остаётся на корне, чтобы OnBecameInvisible приходил прямо в Tumbleweed.
        weedGo.GetComponent<MeshFilter>().sharedMesh = weedModel.GetComponentInChildren<MeshFilter>().sharedMesh;
        weedGo.GetComponent<MeshRenderer>().sharedMaterials = weedModel.GetComponentInChildren<MeshRenderer>().sharedMaterials;
        // Без тени: пока тень объекта может попасть в кадр, Unity считает его видимым, и со стороны света
        // OnBecameInvisible приходил бы намного позже края экрана
        weedGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var weedRb = weedGo.AddComponent<Rigidbody>();
        weedRb.isKinematic = true;
        weedRb.interpolation = RigidbodyInterpolation.Interpolate;
        weedGo.AddComponent<Tumbleweed>();
        var weedPrefab = SavePrefab(weedGo, "Tumbleweed");

        var plungerPrefab = SavePrefab(Plunger(art.Copper, art.Brass), "Plunger");

        // ----- Стол (станет Table.prefab с вложенными префабами) -----
        var table = new GameObject("Table").transform;
        Prim(PrimitiveType.Cube, "Floor", table, new Vector3(0f, -0.5f, 0f), new Vector3(12f, 1f, 23f), mTable);
        Deco(PrimitiveType.Quad, "Copper Gulch Print", table, new Vector3(0f, 0.003f, -0.25f),
            new Vector3(11f, 21.5f, 1f), art.Print, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cube, "Wall_Left", table, new Vector3(-5.75f, 0.5f, 0f), new Vector3(0.5f, 1f, 23f), mWall);
        Prim(PrimitiveType.Cube, "Wall_Right", table, new Vector3(5.75f, 0.5f, 0f), new Vector3(0.5f, 1f, 23f), mWall);
        Prim(PrimitiveType.Cube, "Wall_Top", table, new Vector3(0f, 0.5f, 10.75f), new Vector3(12f, 1f, 0.5f), mWall);
        Prim(PrimitiveType.Cube, "Wall_Bottom", table, new Vector3(0f, 0.5f, -11.25f), new Vector3(12f, 1f, 0.5f), mWall);
        Prim(PrimitiveType.Cube, "Wall_Lane", table, new Vector3(4.4f, 0.5f, -1.575f), new Vector3(0.2f, 1f, 18.85f), mWall);
        // Пологий выход из шахты переводит сильный запуск поперёк верхнего ряда бамперов.
        Prim(PrimitiveType.Cube, "Corner_Right", table, new Vector3(4.13f, 0.5f, 9.55f), new Vector3(3.84f, 1f, 0.3f), mWall, 36f);
        Prim(PrimitiveType.Cube, "Corner_Left", table, new Vector3(-4.5f, 0.5f, 9.5f), new Vector3(2.9f, 1f, 0.3f), mWall, -45f);
        // Направляющие к флипперам
        Prim(PrimitiveType.Cube, "Guide_Left", table, new Vector3(-4.375f, 0.5f, -6.375f), new Vector3(3f, 1f, 0.3f), mWall, 40.9f);
        Prim(PrimitiveType.Cube, "Guide_Right", table, new Vector3(Mirror(-4.375f), 0.5f, -6.375f), new Vector3(3f, 1f, 0.3f), mWall, -40.9f);

        // Невидимое «стекло» сверху: шар не выпрыгнет со стола
        Collider("Glass", table, new Vector3(0f, 1.1f, 0f), new Vector3(12f, 1f, 23f), false);
        Collider("DrainZone", table, new Vector3(XC, 0.5f, -10.2f), new Vector3(9.8f, 1f, 1.2f), true).AddComponent<DrainZone>();

        Place(flipperL, table, new Vector3(-2.9f, 0f, -7.8f), 25f);
        Place(flipperR, table, new Vector3(Mirror(-2.9f), 0f, -7.8f), -25f);
        // Сдвиг внутрь и вверх оставляет обход между треугольником и направляющей для шара Ø 0,5.
        Place(slingPrefab, table, new Vector3(-2.95f, 0.4f, -5.02f), 60f);
        Place(slingPrefab, table, new Vector3(Mirror(-2.95f), 0.4f, -5.02f), -60f);
        Place(bumperPrefab, table, new Vector3(-4.2f, 0.5f, 4.15f), 12f);
        Place(bumperPrefab, table, new Vector3(-2.2f, 0.5f, 4.93f), 100f);
        Place(bumperPrefab, table, new Vector3(2.0f, 0.5f, 5.27f), -20f);
        Place(bumperPrefab, table, new Vector3(2.85f, 0.5f, 8.80f), 55f);
        Place(bumperPrefab, table, new Vector3(2.77f, 0.5f, -2.08f), -45f);
        Place(bumperPrefab, table, new Vector3(-3.2f, 0.5f, -1.86f), -25f);
        Place(bumperPrefab, table, new Vector3(1.5f, 0.5f, 1.86f), 35f);
        Place(reboundPrefab, table, new Vector3(-1.58f, 0f, -2.63f));
        Place(reboundPrefab, table, new Vector3(-0.25f, 0f, -4.10f));

        var skull = Place(skullPrefab, table, new Vector3(XC, 0f, 8f)).GetComponent<SkullBoss>();
        var bank = new GameObject("Tombstones", typeof(TargetBank)).GetComponent<TargetBank>();
        bank.transform.SetParent(table, false);
        bank.transform.localPosition = new Vector3(-3.18f, 0.4f, 0.72f);
        bank.transform.localEulerAngles = new Vector3(0f, -54f, 0f);
        bank.skull = skull;
        for (int i = 0; i < 5; i++)
            Place(stonePrefab, bank.transform, new Vector3((i - 2) * 0.72f, 0f, 0f));

        Place(plungerPrefab, table, new Vector3(5f, 0f, -8.2f));
        var spawner = new GameObject("BallSpawn", typeof(BallSpawner)).GetComponent<BallSpawner>();
        spawner.transform.SetParent(table, false);
        spawner.transform.localPosition = new Vector3(5f, 0.25f, -7.8f);
        spawner.ballPrefab = ballPrefab.GetComponent<Ball>();
        skull.spawner = spawner;

        var weeds = new GameObject("TumbleweedSpawner", typeof(TumbleweedSpawner)).GetComponent<TumbleweedSpawner>();
        weeds.transform.SetParent(table, false);
        weeds.prefab = weedPrefab.GetComponent<Tumbleweed>();

        WesternGuideWalls(table, art, pBumper);
        WesternTown(table, art, pBumper);
        WesternRails(table, art);
        WesternCabinet(table, art);
        PrefabUtility.SaveAsPrefabAssetAndConnect(table.gameObject, "Assets/Prefabs/Table.prefab", InteractionMode.AutomatedAction);

        WesternLighting();
        // ----- Камеры -----
        // «У автомата»: прямо перед столом, с исходным наклоном около 65°.
        var camMachine = Camera.main;
        camMachine.name = "Camera_Machine";
        camMachine.transform.position = new Vector3(0f, 35.5f, -16.6f);
        camMachine.transform.LookAt(new Vector3(0f, 0.15f, 0f));
        camMachine.fieldOfView = 39f;
        camMachine.clearFlags = CameraClearFlags.SolidColor;
        camMachine.backgroundColor = new Color(0.08f, 0.05f, 0.04f);
        var cameraData = camMachine.GetUniversalAdditionalCameraData();
        cameraData.renderPostProcessing = true;
        cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cameraData.antialiasingQuality = AntialiasingQuality.High;

        // «Внутри автомата»: CameraSwitcher в LateUpdate водит её за шаром. Стартует за шаром на плунжере.
        var camInside = Object.Instantiate(camMachine.gameObject);
        camInside.name = "Camera_Inside";
        camInside.transform.SetPositionAndRotation(new Vector3(5f, 3.25f, -12.8f), Quaternion.Euler(25f, 0f, 0f));
        camInside.GetComponent<Camera>().fieldOfView = 60f;

        var cams = new GameObject("Cameras", typeof(CameraSwitcher)).GetComponent<CameraSwitcher>();
        camMachine.transform.SetParent(cams.transform, true);
        camInside.transform.SetParent(cams.transform, true);
        cams.machineCamera = camMachine.gameObject;
        cams.insideCamera = camInside;
        camInside.SetActive(false);

        // ----- GameManager, AudioManager -----
        var gm = Managers(GameState.Playing);
        gm.tableSlope = 13f;
        gm.ballSpawner = spawner;
        gm.tilt = gm.gameObject.AddComponent<TiltController>();

        // ----- UI -----
        var canvas = MakeCanvas();
        var ui = canvas.gameObject.AddComponent<UIManager>();
        ui.hudText = Label(canvas, "HUD", "", 36, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(60, -60), new Vector2(560, 400));
        Label(canvas, "Controls", "A / D — флипперы\nПробел — плунжер (держать)\nQ / E — толкнуть стол\nC — камера, Esc — пауза",
            26, TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(60, 60), new Vector2(600, 200));

        ScoreBarrel(canvas, ui);

        ui.messageText = Label(canvas, "Message", "", 72, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1100, 200));
        ui.messageText.color = new Color(1f, 0.6f, 0.1f);

        // Экран TILT: полупрозрачный, чтобы был виден шар, который ещё катится
        var tilt = Panel(canvas, "TiltPanel");
        tilt.GetComponent<Image>().color = new Color(0.5f, 0f, 0f, 0.3f);
        var tiltTitle = Label(tilt, "Title", "TILT!", 200, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1200, 260));
        tiltTitle.color = new Color(1f, 0.15f, 0.1f);
        Label(tilt, "Hint", "Флипперы отключены до потери шара", 44, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1200, 80));
        ui.tiltPanel = tilt.gameObject;
        tilt.gameObject.SetActive(false);

        var pause = Panel(canvas, "PausePanel");
        Label(pause, "Title", "ПАУЗА", 90, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1000, 160));
        ui.resumeButton = MakeButton(pause, "Продолжить", new Vector2(0, 60));
        var restart1 = MakeButton(pause, "Заново", new Vector2(0, -60));
        var menu1 = MakeButton(pause, "В меню", new Vector2(0, -180));
        ui.pausePanel = pause.gameObject;

        var end = Panel(canvas, "EndPanel");
        ui.endTitle = Label(end, "Title", "", 64, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1200, 420));
        var restart2 = MakeButton(end, "Заново", new Vector2(0, -120));
        var menu2 = MakeButton(end, "В меню", new Vector2(0, -240));
        ui.endPanel = end.gameObject;

        ui.restartButtons = new[] { restart1, restart2 };
        ui.menuButtons = new[] { menu1, menu2 };
        pause.gameObject.SetActive(false);
        end.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, TableScene);
    }

    static GameObject Flipper(string name, bool left, WesternArt art)
    {
        // Корень = ось вращения. Лопатка торчит вправо (левый флиппер) или влево (правый).
        var root = new GameObject(name);
        Collider("Paddle", root.transform, new Vector3(left ? 0.9f : -0.9f, 0.3f, 0f), new Vector3(1.8f, 0.5f, 0.35f), false);
        FlipperArt(root.transform, left, art);

        var rb = root.AddComponent<Rigidbody>();
        rb.useGravity = false; // «наклон» стола сделан гравитацией, она бы проворачивала флиппер на оси
        // Constraints не ставим: FreezePosition держит центр масс, а он в 0.9 от оси — сустав и заморозка рвут флиппер
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; // ловит быстрый поворот

        // Ось в корне. Положительный угол сустава = взмах: вид сверху левый поднимается против часовой, правый по часовой.
        var hinge = root.AddComponent<HingeJoint>();
        hinge.axis = new Vector3(0f, left ? -1f : 1f, 0f);
        hinge.useSpring = true;
        hinge.spring = new JointSpring { spring = 24000f, damper = 255f };
        hinge.useLimits = true;
        hinge.limits = new JointLimits { min = 0f, max = 50f };

        var fc = root.AddComponent<FlipperController>();
        fc.keys = left
            ? new[] { KeyCode.A, KeyCode.LeftArrow, KeyCode.LeftShift }
            : new[] { KeyCode.D, KeyCode.RightArrow, KeyCode.RightShift };
        return root;
    }

    static GameObject Skull(WesternArt art)
    {
        // Корень: триггер пасти. Невидимый упор закрывает вход, а челюсть поворачивается в модели.
        var root = new GameObject("SkullBoss");
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.5f, -1f);
        trigger.size = new Vector3(1f, 1f, 0.5f);

        Collider("Head", root.transform, new Vector3(0f, 0.5f, 1f), new Vector3(2.4f, 1f, 3f), false);
        var face = Model("CopperSheriff", root.transform, new Vector3(0f, 0.03f, -0.08f), new Vector3(12f, 0f, 0f), 1.12f);
        Deco(PrimitiveType.Cylinder, "Brass Gate Ring", root.transform, new Vector3(0f, 0.006f, -0.61f), new Vector3(2.42f, 0.003f, 2.69f), art.Brass);
        Deco(PrimitiveType.Cylinder, "Gate Inlay", root.transform, new Vector3(0f, 0.010f, -0.61f), new Vector3(2.28f, 0.003f, 2.54f), art.Teal);
        var jaw = Collider("Jaw", root.transform, new Vector3(0f, 0.5f, -1f), new Vector3(1.4f, 1f, 0.9f), false);
        var eject = new GameObject("EjectPoint").transform;
        eject.SetParent(root.transform, false);
        eject.localPosition = new Vector3(0f, 0.25f, -2.2f);

        var boss = root.AddComponent<SkullBoss>();
        boss.jaw = jaw;
        boss.visualJaw = face.transform.Find("Lower Jaw Pivot");
        boss.ejectPoint = eject;
        return root;
    }

    static GameObject Plunger(Material stopperMat, Material rodMat)
    {
        // Корень: триггер-зона, где стоит шар перед запуском. Упор — твёрдый, шток — только картинка.
        var root = new GameObject("Plunger");
        var zone = root.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = new Vector3(0f, 0.5f, 0f);
        zone.size = new Vector3(1f, 1f, 1.2f);

        Prim(PrimitiveType.Cube, "Stopper", root.transform, new Vector3(0f, 0.3f, -0.75f), new Vector3(0.9f, 0.6f, 0.3f), stopperMat);
        var rod = Prim(PrimitiveType.Cube, "Rod", root.transform, new Vector3(0f, 0.3f, -1.4f), new Vector3(0.3f, 0.3f, 1f), rodMat);
        Object.DestroyImmediate(rod.GetComponent<Collider>());

        root.AddComponent<Plunger>().rod = rod.transform;
        return root;
    }

    // ---------- Сцена меню ----------

    static void BuildMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = new Color(0.12f, 0.06f, 0.04f);

        Managers(GameState.Menu);
        var canvas = MakeCanvas();
        var ui = canvas.gameObject.AddComponent<UIManager>();
        var c = new Vector2(0.5f, 0.5f);
        var title = Label(canvas, "Title", "TUMBLEWEED TERROR", 110, TextAlignmentOptions.Center, c, new Vector2(0, 260), new Vector2(1600, 160));
        title.color = new Color(1f, 0.6f, 0.1f);
        Label(canvas, "Subtitle", "пинбол по мотивам Gravity Falls · прототип", 40, TextAlignmentOptions.Center, c, new Vector2(0, 160), new Vector2(1600, 80));
        ui.highScoreText = Label(canvas, "HighScore", "Рекорд: 0", 44, TextAlignmentOptions.Center, c, new Vector2(0, 60), new Vector2(1000, 80));
        ui.playButton = MakeButton(canvas, "Играть", new Vector2(0, -100));
        ui.quitButton = MakeButton(canvas, "Выход", new Vector2(0, -220));

        EditorSceneManager.SaveScene(scene, MenuScene);
    }

    // GameManager и AudioManager стоят в каждой сцене (как два autoload-узла в Godot, только по сцене)
    static GameManager Managers(GameState startState)
    {
        var gm = new GameObject("GameManager", typeof(GameManager)).GetComponent<GameManager>();
        gm.startState = startState;
        var audio = new GameObject("AudioManager", typeof(AudioManager)).GetComponent<AudioManager>();
        audio.launch = Clip("launch.wav");
        audio.bumper = Clip("bumper.wav");
        audio.drain = Clip("drain.wav");
        audio.music = Clip("music_western.mp3");
        return gm;
    }

    static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + file);

    // ---------- Помощники ----------

    static Material Mat(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = color;
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static PhysicsMaterial PhysMat(string name, float bounciness, float friction)
    {
        string path = $"Assets/PhysicsMaterials/{name}.physicMaterial";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (m == null)
        {
            m = new PhysicsMaterial(name)
            {
                bounciness = bounciness,
                dynamicFriction = friction,
                staticFriction = friction,
                bounceCombine = PhysicsMaterialCombine.Maximum,
            };
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, float yRot = 0f)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject Collider(string name, Transform parent, Vector3 pos, Vector3 size, bool trigger)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
        box.isTrigger = trigger;
        return go;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"Assets/Prefabs/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, float yRot = 0f)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
        return go;
    }

    static Transform MakeCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return go.transform;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        return t;
    }

    static Button MakeButton(Transform parent, string label, Vector2 pos)
    {
        var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.85f, 0.45f, 0.1f);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(420, 90);
        var t = Label(go.transform, "Text", label, 40, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, rt.sizeDelta);
        t.color = Color.black;
        return go.GetComponent<Button>();
    }

    static Transform Panel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        return go.transform;
    }
}
