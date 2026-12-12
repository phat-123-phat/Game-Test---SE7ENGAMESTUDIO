using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SevenGame.EditorTools
{
    /// <summary>
    /// Chép clip Mixamo (cùng khung xương Rigify với model) thành .anim Generic:
    /// không retarget Humanoid nên xương/bàn chân giữ đúng như trên Mixamo.
    /// - Đổi path cho khớp hierarchy của Char9_Mixamo.fbx.
    /// - Bỏ curve của chính gốc armature (giữ tư thế bind của model).
    /// - Khoá vị trí ngang của xương hông (spine) để anim chạy tại chỗ.
    /// </summary>
    public static class Char9ClipBaker
    {
        private const string Dir = "Assets/_Project/Art/Characters/Char9/";
        private const string AnimDir = Dir + "Animations/";
        private const string ModelPath = Dir + "Char9_Mixamo.fbx";
        private static readonly string[] Names = { "Idle", "Running", "Jumping", "Death" };

        [MenuItem("Tools/SE7EN/Bake Char9 Clips")]
        public static void Bake()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            string prefix = FindArmaturePath(model);
            var armParent = model.transform.Find(prefix).parent;
            ParentScale = armParent.lossyScale.y;
            Quaternion armBindRot = model.transform.Find(prefix).localRotation;
            if (Quaternion.Angle(armParent.rotation, Quaternion.identity) > 0.5f)
                Debug.LogWarning("[Char9ClipBaker] Node cha của armature có xoay, vị trí hông có thể lệch.");
            restIdle = null;
            restIdle = ReadRest(AnimDir + "Char9@Idle.fbx");

            foreach (var n in Names)
            {
                string src = AnimDir + "Char9@" + n + ".fbx";
                var imp = (ModelImporter)AssetImporter.GetAtPath(src);
                if (imp.animationType != ModelImporterAnimationType.Generic)
                {
                    imp.animationType = ModelImporterAnimationType.Generic;
                    imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                    imp.motionNodeName = "";
                    imp.SaveAndReimport();
                }

                var fbxClip = AssetDatabase.LoadAllAssetsAtPath(src).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                var clip = new AnimationClip { name = "Char9_" + n, frameRate = fbxClip.frameRate };

                foreach (var b in AnimationUtility.GetCurveBindings(fbxClip))
                {
                    var curve = AnimationUtility.GetEditorCurve(fbxClip, b);
                    var nb = b;
                    if (string.IsNullOrEmpty(b.path))
                    {
                        // Mixamo đặt chuyển động hông lên chính gốc armature.
                        if (b.propertyName.StartsWith("m_LocalScale")) continue;
                        if (b.propertyName.StartsWith("m_LocalRotation")) continue; // xử lý riêng bên dưới
                        nb.path = prefix;
                        if (b.propertyName.StartsWith("m_LocalPosition"))
                        {
                            // Gốc anim nằm ở không gian mét, armature của model nằm dưới node scale ~100.
                            char axis = b.propertyName[b.propertyName.Length - 1];
                            float rest = RestOffset(axis);
                            // Nhảy: độ cao do vật lý CharacterController lo, anim chỉ giữ tư thế.
                            bool inPlace = n == "Jumping" || (n != "Death" && axis != HeightAxis);
                            var keys = curve.keys;
                            for (int k = 0; k < keys.Length; k++)
                            {
                                float v = inPlace ? 0f : (keys[k].value - rest) / ParentScale;
                                keys[k].value = v;
                                keys[k].inTangent = inPlace ? 0f : keys[k].inTangent / ParentScale;
                                keys[k].outTangent = inPlace ? 0f : keys[k].outTangent / ParentScale;
                            }
                            curve.keys = keys;
                        }
                    }
                    else nb.path = prefix + "/" + b.path;
                    AnimationUtility.SetEditorCurve(clip, nb, curve);
                }

                StraightenRootRotation(fbxClip, clip, prefix, armBindRot);

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = n == "Idle" || n == "Running";
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                string dst = AnimDir + "Char9_" + n + ".anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
                if (existing != null) { EditorUtility.CopySerialized(clip, existing); EditorUtility.SetDirty(existing); }
                else AssetDatabase.CreateAsset(clip, dst);
            }
            BakeStillPose(Load("Jumping"), JumpPoseTime, AnimDir + "Char9_JumpPose.anim");
            BakeInteract(model, AnimDir + "Char9_Interact.anim");
            AssetDatabase.SaveAssets();
            Debug.Log("[Char9ClipBaker] Baked " + Names.Length + " clips, prefix=" + prefix);
        }

        // Một số clip Mixamo (Idle, Jumping) quay lệch hướng: bỏ phần xoay ngang (yaw) ở khung đầu
        // để mọi clip cùng nhìn thẳng về phía trước của nhân vật, giữ nguyên nghiêng/lắc.
        private static void StraightenRootRotation(AnimationClip src, AnimationClip dst, string path, Quaternion bind)
        {
            AnimationCurve C(string p) => AnimationUtility.GetEditorCurve(src, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalRotation." + p));
            var cx = C("x"); var cy = C("y"); var cz = C("z"); var cw = C("w");
            if (cx == null) return;
            Quaternion Q(float t) => new Quaternion(cx.Evaluate(t), cy.Evaluate(t), cz.Evaluate(t), cw.Evaluate(t)).normalized;

            float yaw0 = (Q(0f) * Quaternion.Inverse(bind)).eulerAngles.y;
            var fix = Quaternion.Euler(0f, -yaw0, 0f);

            var times = new SortedSet<float>(cx.keys.Select(k => k.time));
            var nx = new AnimationCurve(); var ny = new AnimationCurve(); var nz = new AnimationCurve(); var nw = new AnimationCurve();
            Quaternion prev = Quaternion.identity; bool first = true;
            foreach (var t in times)
            {
                var q = fix * Q(t);
                if (!first && Quaternion.Dot(prev, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                prev = q; first = false;
                nx.AddKey(t, q.x); ny.AddKey(t, q.y); nz.AddKey(t, q.z); nw.AddKey(t, q.w);
            }
            foreach (var (axis, cu) in new[] { ("x", nx), ("y", ny), ("z", nz), ("w", nw) })
            {
                for (int i = 0; i < cu.length; i++) AnimationUtility.SetKeyBroken(cu, i, false);
                for (int i = 0; i < cu.length; i++) cu.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(dst, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + axis), cu);
            }
        }

        /// <summary>Thời điểm (giây) trong clip Jumping lấy làm pose nhảy tĩnh: đỉnh cú nhảy.</summary>
        public const float JumpPoseTime = 0.85f;
        private static readonly HashSet<string> SpineBones = new HashSet<string> { "spine.001", "spine.002", "spine.003", "spine.004" };
        private const float SpineStraighten = 0.7f;

        private static float Eval(AnimationClip c, string path, string axis, float t)
        {
            var cu = AnimationUtility.GetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + axis));
            return cu != null ? cu.Evaluate(t) : 0f;
        }

        // Chụp 1 khung của clip thành clip tĩnh (mọi curve là hằng số).
        private static void BakeStillPose(AnimationClip src, float time, string dst)
        {
            var pose = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(dst), frameRate = src.frameRate };
            var idle = Load("Idle");
            var handled = new HashSet<string>();
            foreach (var b in AnimationUtility.GetCurveBindings(src))
            {
                // Thân Char9 là các khối cứng: gập cột sống mạnh sẽ hở khe ở lưng.
                // Kéo xoay các đốt sống về gần tư thế đứng thẳng của Idle.
                string bone = b.path.Substring(b.path.LastIndexOf('/') + 1);
                if (idle != null && SpineBones.Contains(bone) && b.propertyName.StartsWith("m_LocalRotation"))
                {
                    if (!handled.Add(b.path)) continue;
                    Quaternion QAt(AnimationClip c, float t) => new Quaternion(
                        Eval(c, b.path, "x", t), Eval(c, b.path, "y", t), Eval(c, b.path, "z", t), Eval(c, b.path, "w", t));
                    var q = Quaternion.Slerp(QAt(src, time), QAt(idle, 0f), SpineStraighten);
                    foreach (var (axis, v) in new[] { ("x", q.x), ("y", q.y), ("z", q.z), ("w", q.w) })
                        AnimationUtility.SetEditorCurve(pose, EditorCurveBinding.FloatCurve(b.path, typeof(Transform), "m_LocalRotation." + axis),
                            AnimationCurve.Constant(0f, 1f / src.frameRate, v));
                    continue;
                }
                float val = AnimationUtility.GetEditorCurve(src, b).Evaluate(time);
                AnimationUtility.SetEditorCurve(pose, b, AnimationCurve.Constant(0f, 1f / src.frameRate, val));
            }
            var s = AnimationUtility.GetAnimationClipSettings(pose);
            s.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(pose, s);
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
            if (existing != null) { EditorUtility.CopySerialized(pose, existing); EditorUtility.SetDirty(existing); }
            else AssetDatabase.CreateAsset(pose, dst);
        }

        /// <summary>Độ dài anim ấn nút (giây) và các mốc: vươn tay, giữ (ấn), thu về.</summary>
        public const float InteractLength = 0.8f;
        private const float ReachEnd = 0.3f, HoldEnd = 0.5f;

        // Anim ấn nút dựng từ tư thế Idle: tay phải duỗi thẳng ra trước ngang ngực rồi thu về.
        private static void BakeInteract(GameObject modelAsset, string dst)
        {
            var idle = Load("Idle");
            var go = Object.Instantiate(modelAsset);
            try
            {
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                idle.SampleAnimation(go, 0f);
                var all = go.GetComponentsInChildren<Transform>();
                Transform Bone(string name) => all.First(t => t.name == name);
                var upper = Bone("upper_arm.R"); var fore = Bone("forearm.R"); var hand = Bone("hand.R");

                var restLocal = new Dictionary<Transform, Quaternion> { { upper, upper.localRotation }, { fore, fore.localRotation } };
                Vector3 target = (go.transform.forward - 0.2f * Vector3.up + 0.1f * go.transform.right).normalized;
                upper.rotation = Quaternion.FromToRotation(fore.position - upper.position, target) * upper.rotation;
                fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, target) * fore.rotation;
                var reachLocal = new Dictionary<Transform, Quaternion> { { upper, upper.localRotation }, { fore, fore.localRotation } };

                var clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(dst), frameRate = 30f };
                // Các xương khác: giữ nguyên khung đầu của Idle.
                foreach (var b in AnimationUtility.GetCurveBindings(idle))
                {
                    float v = AnimationUtility.GetEditorCurve(idle, b).Evaluate(0f);
                    AnimationUtility.SetEditorCurve(clip, b, AnimationCurve.Constant(0f, InteractLength, v));
                }
                foreach (var bone in new[] { upper, fore })
                {
                    string path = AnimationUtility.CalculateTransformPath(bone, go.transform);
                    var cu = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                    for (float t = 0f; t <= InteractLength + 1e-4f; t += 1f / 30f)
                    {
                        float w = t < ReachEnd ? Mathf.SmoothStep(0f, 1f, t / ReachEnd)
                                : t < HoldEnd ? 1f
                                : 1f - Mathf.SmoothStep(0f, 1f, (t - HoldEnd) / (InteractLength - HoldEnd));
                        var q = Quaternion.Slerp(restLocal[bone], reachLocal[bone], w);
                        cu[0].AddKey(t, q.x); cu[1].AddKey(t, q.y); cu[2].AddKey(t, q.z); cu[3].AddKey(t, q.w);
                    }
                    string[] ax = { "x", "y", "z", "w" };
                    for (int i = 0; i < 4; i++)
                        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + ax[i]), cu[i]);
                }
                var s = AnimationUtility.GetAnimationClipSettings(clip);
                s.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(clip, s);
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
                if (existing != null) { EditorUtility.CopySerialized(clip, existing); EditorUtility.SetDirty(existing); }
                else AssetDatabase.CreateAsset(clip, dst);
            }
            finally { Object.DestroyImmediate(go); }
        }

        private const char HeightAxis = 'y';
        private static float ParentScale = 100f;
        private static Vector3? restIdle;

        // Vị trí gốc armature ở khung đầu của Idle = tư thế đứng chuẩn.
        private static Vector3 ReadRest(string path)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (imp.animationType != ModelImporterAnimationType.Generic)
            {
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                imp.motionNodeName = "";
                imp.SaveAndReimport();
            }
            var c = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(x => !x.name.StartsWith("__"));
            float Get(string p) { var cu = AnimationUtility.GetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Transform), p)); return cu != null ? cu.Evaluate(0) : 0f; }
            return new Vector3(Get("m_LocalPosition.x"), Get("m_LocalPosition.y"), Get("m_LocalPosition.z"));
        }

        private static float RestOffset(char axis)
        {
            var r = restIdle ?? Vector3.zero;
            return axis == 'x' ? r.x : axis == 'y' ? r.y : r.z;
        }

        public static AnimationClip Load(string n) => AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "Char9_" + n + ".anim");

        private static string FindArmaturePath(GameObject model)
        {
            var spine = model.GetComponentsInChildren<Transform>().First(t => t.name == "spine");
            return AnimationUtility.CalculateTransformPath(spine.parent, model.transform);
        }

        // Anim không In Place: xương hông trôi theo một trục. Ghim trục trôi về giá trị đầu.
        private static void FlattenHipDrift(AnimationClip clip, string hipPath)
        {
            foreach (var axis in new[] { "x", "y", "z" })
            {
                var b = EditorCurveBinding.FloatCurve(hipPath, typeof(Transform), "m_LocalPosition." + axis);
                var c = AnimationUtility.GetEditorCurve(clip, b);
                if (c == null || c.length < 2) continue;
                float drift = Mathf.Abs(c.keys[c.length - 1].value - c.keys[0].value);
                float range = c.keys.Max(k => k.value) - c.keys.Min(k => k.value);
                if (drift > 0.5f * range && drift > 1e-4f)
                {
                    float v0 = c.keys[0].value;
                    AnimationUtility.SetEditorCurve(clip, b, AnimationCurve.Constant(0, clip.length, v0));
                }
            }
        }
    }
}
