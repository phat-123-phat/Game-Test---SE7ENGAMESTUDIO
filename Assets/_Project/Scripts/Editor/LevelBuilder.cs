#if UNITY_EDITOR
using SevenGame.CameraSystem;
using SevenGame.Gameplay;
using SevenGame.Interaction;
using SevenGame.Player;
using SevenGame.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SevenGame.EditorTools
{
    /// <summary>
    /// Dựng lại toàn bộ level từ 2 model phòng: Tools > SE7EN > Build Level.
    /// Chạy lại nhiều lần được (xoá phần gameplay cũ rồi dựng mới).
    /// </summary>
    public static class LevelBuilder
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Game.unity";
        private const string Room1Path = Root + "Art/Environment/MapSchool/1.fbx";
        private const string Room2Path = Root + "Art/Environment/MapSchool/2.fbx";
        private const string Char9Path = Root + "Art/Characters/Char9/Char9_Mixamo.fbx"; // Char9 đã rig lại bằng Mixamo (xương khớp anim)
        private const string ControllerPath = Root + "Art/Characters/Char9/Animations/Char9.controller";
        private const string GameplayMatFolder = Root + "Art/Gameplay/Materials";

        // Kích thước nhân vật (đơn vị của map) để chui vừa ống thông gió cao ~2.7.
        private const float CharacterHeight = 2.1f;
        private static readonly Vector3 SpawnPosition = new Vector3(0f, 0.65f, 5.8f);

        [MenuItem("Tools/SE7EN/Build Level")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);

            foreach (var name in new[] { "Environment", "Gameplay", "Player", "UI", "EventSystem", "GameManager" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }

            var env = new GameObject("Environment");
            var room1 = SpawnRoom(Room1Path, "Room1", env.transform);
            var room2 = SpawnRoom(Room2Path, "Room2", env.transform);

            var gameplay = new GameObject("Gameplay");
            BuildDoors(room1, room2, gameplay.transform);
            BuildPlatformsAndButton(room2, gameplay.transform);
            BuildTraps(gameplay.transform);
            BuildGoal(gameplay.transform);

            var player = BuildPlayer();
            var cam = SetupCamera(player.transform);
            var gm = BuildUI(player, cam);
            SetupLighting();
            PlayerSettings.runInBackground = true;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            SavePrefabs(player);
            Debug.Log("[LevelBuilder] Level built.");
        }

        // ---------------------------------------------------------------- Map
        private static GameObject SpawnRoom(string path, string name, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            // Unpack để tách được cửa / platform ra khỏi model.
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                mf.gameObject.isStatic = true;
                if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>();
            }
            // Trần nhà không đổ bóng để trong phòng không bị tối.
            foreach (var n in new[] { "Cube_375", "Cube_384" })
            {
                var t = FindChild(go.transform, n);
                if (t != null) t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return go;
        }

        // ---------------------------------------------------------------- Doors
        private static void BuildDoors(GameObject room1, GameObject room2, Transform parent)
        {
            var doors = new GameObject("Doors").transform;
            doors.SetParent(parent);

            // Cửa vào ống thông gió phòng 1 (tường bắc, mở vào trong ống).
            MakeDoor(FindChild(room1.transform, "Cube_004"), doors, "Door_Room1_VentEntrance",
                hingeEdge: new Vector3(0f, 1f, 0f), openEuler: new Vector3(90f, 0f, 0f));
            // Cửa cuối ống phòng 1, thông sang phòng 2: bản lề bên, mở ra áp sát tường phòng 2
            // (nếu lật lên sẽ thành tấm ngang che camera).
            MakeDoor(FindChild(room1.transform, "Cube_004_1.001"), doors, "Door_Room1_VentExit",
                hingeEdge: new Vector3(0f, 0f, -1f), openEuler: new Vector3(0f, 165f, 0f));
            // Cửa vào ống thông gió phòng 2.
            MakeDoor(FindChild(room2.transform, "Cube_8.058"), doors, "Door_Room2_VentEntrance",
                hingeEdge: new Vector3(0f, 1f, 0f), openEuler: new Vector3(0f, 0f, -90f));
            // Cửa cuối ống thông gió phòng 2 (đích).
            MakeDoor(FindChild(room2.transform, "Cube_8.059"), doors, "Door_Room2_VentEnd",
                hingeEdge: new Vector3(0f, 1f, 0f), openEuler: new Vector3(0f, 0f, -90f));
        }

        private static void MakeDoor(Transform mesh, Transform parent, string name, Vector3 hingeEdge, Vector3 openEuler)
        {
            if (mesh == null) { Debug.LogError("[LevelBuilder] Missing door mesh for " + name); return; }
            var b = mesh.GetComponent<Renderer>().bounds;

            // Pivot đặt ở mép bản lề (mép trên).
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent);
            pivot.position = b.center + Vector3.Scale(b.extents, hingeEdge);
            mesh.gameObject.isStatic = false;
            mesh.SetParent(pivot, true);

            var point = new GameObject("InteractPoint").transform;
            point.SetParent(pivot.parent);
            point.position = b.center;
            pivot.name = name;
            point.name = name + "_InteractPoint";

            var door = pivot.gameObject.AddComponent<Door>();
            door.SetInteractPoint(point);
            var so = new SerializedObject(door);
            so.FindProperty("openEuler").vector3Value = openEuler;
            so.FindProperty("interactRange").floatValue = 2.4f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Platforms + button
        private static void BuildPlatformsAndButton(GameObject room2, Transform parent)
        {
            var root = new GameObject("Platforms").transform;
            root.SetParent(parent);

            var names = new[] { "Cube_8.062", "Cube_8.063", "Cube_8.064" };
            var platforms = new ExtendablePlatform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var mesh = FindChild(room2.transform, names[i]);
                var b = mesh.GetComponent<Renderer>().bounds;
                var pivot = new GameObject("Platform_" + (i + 1)).transform;
                pivot.SetParent(root);
                // Mép dính tường nằm ở phía -Z (tường nam phòng 2).
                pivot.position = new Vector3(b.center.x, b.center.y, b.min.z);
                mesh.gameObject.isStatic = false;
                mesh.SetParent(pivot, true);
                platforms[i] = pivot.gameObject.AddComponent<ExtendablePlatform>();
            }

            // Nút bấm: Cube_8.060 là nút, Cube_8.061 là đế.
            var buttonMesh = FindChild(room2.transform, "Cube_8.060");
            var baseMesh = FindChild(room2.transform, "Cube_8.061");
            buttonMesh.gameObject.isStatic = false;

            var buttonRoot = new GameObject("PlatformButton");
            buttonRoot.transform.SetParent(parent);
            buttonRoot.transform.position = baseMesh.GetComponent<Renderer>().bounds.center;
            var button = buttonRoot.AddComponent<PlatformButton>();
            button.SetPlatforms(platforms);
            button.SetPressVisual(buttonMesh, new Vector3(0f, 0f, -0.1f));

            var red = GetMaterial("Button_Red", new Color(0.9f, 0.15f, 0.1f), 1.5f);
            var r = buttonMesh.GetComponent<Renderer>();
            r.sharedMaterial = red;
            button.SetIndicator(r);

            var so = new SerializedObject(button);
            so.FindProperty("interactRange").floatValue = 2.6f;
            so.FindProperty("iconOffset").vector3Value = new Vector3(0f, 0.6f, 0.3f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Traps + kill zones
        private static void BuildTraps(Transform parent)
        {
            var root = new GameObject("Traps").transform;
            root.SetParent(parent);
            var spikeMat = GetMaterial("Trap_Spike", new Color(0.85f, 0.1f, 0.1f), 0.6f);

            // Bẫy gai trên nóc tủ đồ thứ 2 phòng 2 (chừa lối đi phía tường).
            MakeSpikes(root, "Spikes_Locker", new Vector3(31.6f, 9.12f, -7.6f), new Vector2(2.0f, 4.2f), spikeMat);
            // Bẫy gai trên mặt bàn lớn phòng 2, chừa lối đi bên phải.
            MakeSpikes(root, "Spikes_Table", new Vector3(31.0f, 9.12f, 3.6f), new Vector2(3.6f, 3.4f), spikeMat);

            // Bẫy di chuyển trên tấm phủ bàn: thanh gai chạy qua lại.
            var mover = MakeSpikes(root, "MovingTrap_Cover", new Vector3(24.8f, 11.05f, 11.0f), new Vector2(1.9f, 1.0f), spikeMat);
            var mt = mover.AddComponent<MovingTrap>();
            var so = new SerializedObject(mt);
            so.FindProperty("offset").vector3Value = new Vector3(0f, 0f, 7.5f);
            so.FindProperty("period").floatValue = 3.2f;
            so.FindProperty("spinSpeed").vector3Value = Vector3.zero;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Đáy vực phòng 2: chạm sàn = chết.
            var pit = new GameObject("KillZone_Room2Pit");
            pit.transform.SetParent(root);
            pit.transform.position = new Vector3(27.1f, 1.6f, 0f);
            var box = pit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(19.4f, 1.6f, 39f);
            pit.AddComponent<KillZone>();

            // Lưới an toàn nếu rơi ra ngoài map.
            var outOfWorld = new GameObject("KillZone_OutOfWorld");
            outOfWorld.transform.SetParent(root);
            outOfWorld.transform.position = new Vector3(15f, -15f, 0f);
            var box2 = outOfWorld.AddComponent<BoxCollider>();
            box2.isTrigger = true;
            box2.size = new Vector3(300f, 2f, 300f);
            outOfWorld.AddComponent<KillZone>();
        }

        /// <summary>Tạo cụm gai: tấm đế + các kim tự tháp nhỏ, trigger bao quanh.</summary>
        private static GameObject MakeSpikes(Transform parent, string name, Vector3 baseCenter, Vector2 size, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = baseCenter;

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Base";
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(size.x, 0.08f, size.y);
            plate.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            plate.GetComponent<Renderer>().sharedMaterial = mat;

            const float step = 0.5f;
            int nx = Mathf.Max(1, Mathf.FloorToInt(size.x / step));
            int nz = Mathf.Max(1, Mathf.FloorToInt(size.y / step));
            for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = "Spike";
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.transform.SetParent(root.transform, false);
                s.transform.localPosition = new Vector3((x + 0.5f) * step - nx * step * 0.5f, 0.2f, (z + 0.5f) * step - nz * step * 0.5f);
                s.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                s.transform.localScale = Vector3.one * 0.26f;
                s.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.3f, 0f);
            trigger.size = new Vector3(size.x, 0.6f, size.y);
            root.AddComponent<KillZone>();
            return root;
        }

        private static void BuildGoal(Transform parent)
        {
            // Ngay sau cửa cuối ống thông gió phòng 2: chỉ chạm được khi cửa đã mở.
            var goal = new GameObject("Goal_VentEnd");
            goal.transform.SetParent(parent);
            goal.transform.position = new Vector3(1.0f, 7.8f, 22.3f);
            var box = goal.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.0f, 2.6f, 2.6f);
            goal.AddComponent<GoalTrigger>();
        }

        // ---------------------------------------------------------------- Player
        private static GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = SpawnPosition;
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = CharacterHeight;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, CharacterHeight * 0.5f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Char9Path));
            model.name = "Char9";
            model.transform.SetParent(player.transform, false);

            // Scale theo bounds thực tế để cao đúng CharacterHeight, chân chạm đất.
            var b = GetBounds(model);
            float scale = CharacterHeight / b.size.y;
            model.transform.localScale = Vector3.one * scale;
            b = GetBounds(model);
            // Rig Generic (anim chép nguyên xương): đặt đáy mesh tư thế bind chạm đáy capsule.
            model.transform.localPosition = new Vector3(0f, player.transform.position.y - b.min.y, 0f);
            GroundOnIdlePose(model, player.transform.position.y - cc.skinWidth);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = GetOrCreateAnimatorController();

            var pa = model.AddComponent<PlayerAnimator>();
            var paSo = new SerializedObject(pa);
            paSo.FindProperty("animator").objectReferenceValue = animator;
            paSo.ApplyModifiedPropertiesWithoutUndo();

            var pc = player.AddComponent<PlayerController>();
            var pcSo = new SerializedObject(pc);
            pcSo.FindProperty("playerAnimator").objectReferenceValue = pa;
            pcSo.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<PlayerInteractor>();
            return player;
        }

        // Tư thế Idle khác tư thế bind: lấy mesh thật ở khung đầu Idle để chân chạm đúng đáy capsule.
        private static void GroundOnIdlePose(GameObject model, float groundY)
        {
            var idle = Char9ClipBaker.Load("Idle");
            var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (idle == null || smr == null) return;
            idle.SampleAnimation(model, 0f);
            var mesh = new Mesh();
            smr.BakeMesh(mesh, true);
            float minY = float.MaxValue;
            foreach (var v in mesh.vertices) minY = Mathf.Min(minY, smr.transform.TransformPoint(v).y);
            Object.DestroyImmediate(mesh);
            model.transform.position += Vector3.up * (groundY - minY);
        }

        private static AnimatorController GetOrCreateAnimatorController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing; // giữ nguyên nếu bạn đã gắn clip

            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            var sm = ac.layers[0].stateMachine;

            // Locomotion: Blend Tree Idle (0) -> Run (1) theo Speed. Clip để trống, gắn sau.
            var locomotion = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(null, 0f);
            tree.AddChild(null, 1f);
            sm.defaultState = locomotion;

            var jump = sm.AddState("Jump", new Vector3(300, 120, 0));
            var interact = sm.AddState("Interact", new Vector3(300, 220, 0));
            var death = sm.AddState("Death", new Vector3(300, 320, 0));

            var toJump = sm.AddAnyStateTransition(jump);
            toJump.AddCondition(AnimatorConditionMode.If, 0, "Airborne");
            toJump.canTransitionToSelf = false;
            toJump.duration = 0.1f;

            var jumpToLoco = jump.AddTransition(locomotion);
            jumpToLoco.AddCondition(AnimatorConditionMode.IfNot, 0, "Airborne");
            jumpToLoco.hasExitTime = false;
            jumpToLoco.duration = 0.12f;

            var toInteract = sm.AddAnyStateTransition(interact);
            toInteract.AddCondition(AnimatorConditionMode.If, 0, "Interact");
            toInteract.canTransitionToSelf = false;
            toInteract.duration = 0.1f;

            var interactToLoco = interact.AddTransition(locomotion);
            interactToLoco.hasExitTime = true;
            interactToLoco.exitTime = 0.9f;
            interactToLoco.duration = 0.15f;

            // Death: vào từ bất kỳ đâu, không có đường ra.
            var toDeath = sm.AddAnyStateTransition(death);
            toDeath.AddCondition(AnimatorConditionMode.If, 0, "Death");
            toDeath.canTransitionToSelf = false;
            toDeath.duration = 0.1f;

            AssetDatabase.SaveAssets();
            return ac;
        }

        // ---------------------------------------------------------------- Camera
        private static Camera SetupCamera(Transform player)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            // Camera kiểu Roblox: FOV 70, nhìn hơi chúc xuống, tâm ngắm ở đầu nhân vật.
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            var camData = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (camData == null) camData = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High;
            var tpc = cam.GetComponent<ThirdPersonCamera>() ?? cam.gameObject.AddComponent<ThirdPersonCamera>();
            tpc.Target = player;
            var so = new SerializedObject(tpc);
            so.FindProperty("targetOffset").vector3Value = new Vector3(0f, CharacterHeight * 0.85f, 0f);
            so.FindProperty("distance").floatValue = CharacterHeight * 2.6f;
            so.FindProperty("minDistance").floatValue = CharacterHeight * 1.2f;
            so.FindProperty("maxDistance").floatValue = CharacterHeight * 6f;
            so.FindProperty("pitch").floatValue = 18f;
            so.FindProperty("yaw").floatValue = 180f;
            so.ApplyModifiedPropertiesWithoutUndo();

            cam.transform.position = player.position + new Vector3(0f, 3f, 5f);
            cam.transform.LookAt(player.position + Vector3.up * 1.5f);

            var pcSo = new SerializedObject(player.GetComponent<PlayerController>());
            pcSo.FindProperty("cameraTransform").objectReferenceValue = cam.transform;
            pcSo.ApplyModifiedPropertiesWithoutUndo();
            return cam;
        }

        // ---------------------------------------------------------------- UI
        private static GameManager BuildUI(GameObject player, Camera cam)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var ui = new GameObject("UI", typeof(RectTransform));
            var canvas = ui.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            ui.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            // Hướng dẫn điều khiển.
            var help = MakeText(ui.transform, "Controls", font,
                "WASD: Move   Space: Jump   Hold Left Mouse: Rotate camera   Scroll: Zoom\nClick the icon near doors / buttons to interact",
                24, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.85f));
            SetRect(help.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 25), new Vector2(1100, 80));

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();

            // Nút Reset luôn hiện.
            var reset = MakeButton(ui.transform, "ResetButton", font, "Reset", new Color(0.85f, 0.25f, 0.2f));
            SetRect((RectTransform)reset.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(200, 70));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(reset.onClick, gm.ResetScene);

            // Icon tương tác.
            var iconRoot = new GameObject("InteractIcon", typeof(RectTransform));
            iconRoot.transform.SetParent(ui.transform, false);
            var iconRect = (RectTransform)iconRoot.transform;
            iconRect.sizeDelta = new Vector2(96, 96);
            var iconImg = iconRoot.AddComponent<Image>();
            iconImg.sprite = knob;
            iconImg.color = new Color(1f, 0.82f, 0.2f);
            var iconBtn = iconRoot.AddComponent<Button>();
            var colors = iconBtn.colors;
            colors.highlightedColor = new Color(1f, 1f, 0.7f);
            colors.pressedColor = new Color(0.8f, 0.6f, 0.1f);
            iconBtn.colors = colors;
            var mark = MakeText(iconRoot.transform, "Label", font, "!", 60, TextAnchor.MiddleCenter, new Color(0.15f, 0.1f, 0.05f));
            mark.fontStyle = FontStyle.Bold;
            mark.raycastTarget = false;
            SetRect(mark.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var hint = MakeText(iconRoot.transform, "Hint", font, "Click", 24, TextAnchor.MiddleCenter, Color.white);
            hint.raycastTarget = false;
            SetRect(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(160, 34));

            var iconUi = ui.AddComponent<InteractionIconUI>();
            var iso = new SerializedObject(iconUi);
            iso.FindProperty("interactor").objectReferenceValue = player.GetComponent<PlayerInteractor>();
            iso.FindProperty("button").objectReferenceValue = iconBtn;
            iso.FindProperty("iconRect").objectReferenceValue = iconRect;
            iso.FindProperty("worldCamera").objectReferenceValue = cam;
            iso.ApplyModifiedPropertiesWithoutUndo();

            // Bảng thua / thắng.
            var death = MakePanel(ui.transform, "DeathPanel", font, "YOU DIED", new Color(0.9f, 0.2f, 0.2f), gm);
            var win = MakePanel(ui.transform, "WinPanel", font, "MISSION COMPLETE!", new Color(0.3f, 1f, 0.4f), gm);
            reset.transform.SetAsLastSibling();

            var gso = new SerializedObject(gm);
            gso.FindProperty("deathPanel").objectReferenceValue = death;
            gso.FindProperty("winPanel").objectReferenceValue = win;
            gso.ApplyModifiedPropertiesWithoutUndo();
            return gm;
        }

        private static GameObject MakePanel(Transform parent, string name, Font font, string title, Color titleColor, GameManager gm)
        {
            var panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            SetRect((RectTransform)panel.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            panel.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);

            var t = MakeText(panel.transform, "Title", font, title, 110, TextAnchor.MiddleCenter, titleColor);
            t.fontStyle = FontStyle.Bold;
            SetRect(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1400, 160));

            var again = MakeButton(panel.transform, "PlayAgainButton", font, "Play again", new Color(0.2f, 0.5f, 0.9f));
            SetRect((RectTransform)again.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(320, 90));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(again.onClick, gm.ResetScene);
            panel.SetActive(false);
            return panel;
        }

        private static Button MakeButton(Transform parent, string name, Font font, string label, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = color;
            var btn = go.AddComponent<Button>();
            var txt = MakeText(go.transform, "Label", font, label, 34, TextAnchor.MiddleCenter, Color.white);
            txt.fontStyle = FontStyle.Bold;
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return btn;
        }

        private static Text MakeText(Transform parent, string name, Font font, string content, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            go.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
            return t;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // ---------------------------------------------------------------- Misc
        /// <summary>
        /// Ánh sáng kiểu Roblox: nắng ấm, bóng mềm, ambient trời/đất sáng để trong phòng không bị tối.
        /// </summary>
        private static void SetupLighting()
        {
            // Theo hướng dẫn "Enhancing indoor environments" của Roblox: Ambient ấm (83,70,57)
            // thay cho xám lạnh mặc định, sáng bằng exposure thay vì tăng Brightness.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.80f, 0.82f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(83f / 255f, 70f / 255f, 57f / 255f) * 1.9f;
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.31f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.9f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 160f;

            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.intensity = 1.35f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.75f;
                sun.shadowNormalBias = 0.3f;
            }

            SetupGraphics();
            AddRoomLights();
        }

        /// <summary>
        /// Đèn trong phòng kiểu Roblox: PointLight ấm (255,202,156) làm sáng không gian kín,
        /// SpotLight ấm (255,238,202) rọi xuống khu vực chơi chính.
        /// </summary>
        private static void AddRoomLights()
        {
            var old = GameObject.Find("RoomLights");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("RoomLights").transform;
            var warm = new Color(255f / 255f, 202f / 255f, 156f / 255f);
            var lamp = new Color(255f / 255f, 238f / 255f, 202f / 255f);

            // Phòng 1 (lớp học).
            MakeLight(root, "R1_Fill_Front", LightType.Point, new Vector3(0f, 7.5f, 3f), warm, 1.6f, 16f);
            MakeLight(root, "R1_Fill_Back", LightType.Point, new Vector3(10f, 7.5f, -4f), warm, 1.6f, 16f);
            // Ống thông gió: ánh sáng lạnh mờ cho cảm giác đường hầm.
            MakeLight(root, "Vent1_Light", LightType.Point, new Vector3(14f, 7.6f, -11f), new Color(0.75f, 0.85f, 1f), 1.2f, 7f);
            MakeLight(root, "Vent2_Light_A", LightType.Point, new Vector3(16f, 8.5f, 14f), new Color(0.75f, 0.85f, 1f), 1.2f, 7f);
            MakeLight(root, "Vent2_Light_B", LightType.Point, new Vector3(4f, 8.5f, 22f), new Color(1f, 0.9f, 0.55f), 1.8f, 7f);

            // Phòng 2 (đồ vật khổng lồ): spotlight rọi xuống đường đi, point light lấp tối.
            MakeLight(root, "R2_Spot_Platforms", LightType.Spot, new Vector3(26f, 19f, -14f), lamp, 4f, 30f, 70f);
            MakeLight(root, "R2_Spot_Table", LightType.Spot, new Vector3(33f, 19f, 2f), lamp, 4f, 30f, 70f);
            MakeLight(root, "R2_Spot_Cover", LightType.Spot, new Vector3(26f, 19f, 14f), lamp, 4f, 30f, 70f);
            MakeLight(root, "R2_Fill", LightType.Point, new Vector3(27f, 12f, 0f), warm, 2f, 28f);
        }

        private static void MakeLight(Transform parent, string name, LightType type, Vector3 pos, Color color, float intensity, float range, float spotAngle = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = type == LightType.Spot ? LightShadows.Soft : LightShadows.None;
            if (type == LightType.Spot)
            {
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                l.spotAngle = spotAngle;
                l.innerSpotAngle = spotAngle * 0.6f;
            }
        }

        /// <summary>Chất lượng bóng + hậu kỳ: Bloom nhẹ, tonemapping, tăng màu, vignette, SSAO.</summary>
        private static void SetupGraphics()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = 60f;
                urp.shadowCascadeCount = 4;
                var so = new SerializedObject(urp);
                var soft = so.FindProperty("m_SoftShadowsSupported");
                if (soft != null) soft.boolValue = true;
                var softQ = so.FindProperty("m_SoftShadowQuality");
                if (softQ != null) softQ.intValue = 3; // High
                var res = so.FindProperty("m_MainLightShadowmapResolution");
                if (res != null) res.intValue = 4096;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);

                // SSAO cho góc phòng, chân bàn có khối.
                var rendererData = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
                if (rendererData != null && !rendererData.rendererFeatures.Exists(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion"))
                {
                    var ssaoType = typeof(UnityEngine.Rendering.Universal.UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                    var ssao = (UnityEngine.Rendering.Universal.ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
                    ssao.name = "SSAO";
                    AssetDatabase.AddObjectToAsset(ssao, rendererData);
                    rendererData.rendererFeatures.Add(ssao);
                    var rso = new SerializedObject(rendererData);
                    var map = rso.FindProperty("m_RendererFeatureMap");
                    map.arraySize++;
                    map.GetArrayElementAtIndex(map.arraySize - 1).longValue =
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long id) ? id : 0;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(rendererData);
                }
            }

            // Hậu kỳ trên Global Volume.
            var volume = Object.FindAnyObjectByType<Volume>();
            if (volume == null)
            {
                volume = new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal = true;
            }
            const string profilePath = Root + "Settings/GamePostProcess.asset";
            if (!AssetDatabase.IsValidFolder(Root + "Settings")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            volume.sharedProfile = profile;

            var tone = GetOverride<UnityEngine.Rendering.Universal.Tonemapping>(profile);
            tone.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.Neutral);

            var color = GetOverride<UnityEngine.Rendering.Universal.ColorAdjustments>(profile);
            // Roblox mẫu: ExposureCompensation 0.5, ColorCorrection Contrast 0.05, Saturation 0.1
            // (thang Roblox -1..1 → thang URP -100..100).
            color.postExposure.Override(0.3f); // 0.5 như mẫu Roblox hơi chói vì đã có thêm đèn phòng
            color.contrast.Override(5f);
            color.saturation.Override(10f);

            var bloom = GetOverride<UnityEngine.Rendering.Universal.Bloom>(profile);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);

            var vignette = GetOverride<UnityEngine.Rendering.Universal.Vignette>(profile);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.5f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static T GetOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T comp))
            {
                comp = profile.Add<T>(true);
                comp.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            comp.active = true;
            return comp;
        }

        private static void SavePrefabs(GameObject player)
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(player, Root + "Prefabs/Characters/Player.prefab", InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(player.scene);
        }

        private static Material GetMaterial(string name, Color color, float emission)
        {
            if (!AssetDatabase.IsValidFolder(Root + "Art/Gameplay")) AssetDatabase.CreateFolder(Root + "Art", "Gameplay");
            if (!AssetDatabase.IsValidFolder(GameplayMatFolder)) AssetDatabase.CreateFolder(Root + "Art/Gameplay", "Materials");
            string path = GameplayMatFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Bounds GetBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
#endif
