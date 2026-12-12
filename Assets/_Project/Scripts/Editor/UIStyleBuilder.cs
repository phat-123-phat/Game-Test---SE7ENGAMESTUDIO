using System;
using System.IO;
using SevenGame.Gameplay;
using SevenGame.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SevenGame.EditorTools
{
    /// <summary>
    /// Dựng lại UI của scene Game cho đẹp: bảng hướng dẫn có hình phím / chuột, nút Reset có icon,
    /// icon tương tác, bảng thua / thắng dạng thẻ. Sprite được vẽ bằng code (SDF) nên không cần asset ngoài.
    /// Menu: Tools > SevenGame > Build Styled UI.
    /// </summary>
    public static class UIStyleBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/UI";
        private const string FontDir = ArtDir + "/Fonts";

        // Bảng màu
        private static readonly Color PanelBg = new Color(0.06f, 0.07f, 0.10f, 0.78f);
        private static readonly Color CardBg = new Color(0.08f, 0.09f, 0.12f, 0.96f);
        private static readonly Color TextMain = new Color(0.95f, 0.95f, 0.97f, 1f);
        private static readonly Color TextDim = new Color(0.72f, 0.75f, 0.82f, 1f);
        private static readonly Color Accent = new Color(1f, 0.70f, 0.15f, 1f);
        private static readonly Color Danger = new Color(0.93f, 0.27f, 0.23f, 1f);
        private static readonly Color Success = new Color(0.30f, 0.85f, 0.45f, 1f);
        private static readonly Color KeyFace = new Color(0.93f, 0.94f, 0.97f, 1f);
        private static readonly Color KeyText = new Color(0.12f, 0.13f, 0.17f, 1f);

        private static Sprite sRound, sKey, sCircle, sRing, sMouseLeft, sMouseWheel, sRestart;
        private static Font fBold, fBlack;

        [MenuItem("Tools/SevenGame/Build Styled UI")]
        public static void Build()
        {
            EnsureAssets();

            var canvas = GameObject.Find("UI");
            if (canvas == null) { Debug.LogError("Không tìm thấy Canvas 'UI'."); return; }
            var gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();

            Kill(canvas.transform, "Controls");
            Kill(canvas.transform, "ControlsPanel");
            Kill(canvas.transform, "ObjectivePanel");

            BuildControls(canvas.transform);
            BuildObjective(canvas.transform);
            BuildResetButton(canvas.transform.Find("ResetButton"), gm);
            BuildInteractIcon(canvas.transform.Find("InteractIcon"));
            BuildResultPanel(canvas.transform.Find("DeathPanel"), gm, Danger, "GAME OVER", "Watch out for traps and lava.", "TRY AGAIN");
            BuildResultPanel(canvas.transform.Find("WinPanel"), gm, Success, "ESCAPED!", "You made it out of the school.", "PLAY AGAIN");

            // Thứ tự vẽ: HUD dưới, bảng kết quả trên cùng.
            canvas.transform.Find("DeathPanel").SetAsLastSibling();
            canvas.transform.Find("WinPanel").SetAsLastSibling();

            EditorSceneManager.MarkSceneDirty(canvas.scene);
            Debug.Log("Styled UI built.");
        }

        // ───────────────────────── Bảng hướng dẫn ─────────────────────────

        private static void BuildControls(Transform canvas)
        {
            const float w = 470f, pad = 18f, titleH = 40f, wasdH = 104f, rowH = 58f;
            int rows = 3;
            float h = pad + titleH + wasdH + rowH * rows + pad - 6f;

            var panel = Img(canvas, "ControlsPanel", sRound, PanelBg);
            Place(panel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(w, h));
            panel.type = Image.Type.Sliced;

            float y = -pad;
            var title = Txt(panel.transform, "Title", "CONTROLS", fBlack, 24, Accent, TextAnchor.MiddleLeft);
            PlaceTL(title.rectTransform, new Vector2(pad + 4, y), new Vector2(w - pad * 2, titleH - 8));
            var line = Img(panel.transform, "Divider", null, new Color(1, 1, 1, 0.12f));
            PlaceTL(line.rectTransform, new Vector2(pad, y - titleH + 6), new Vector2(w - pad * 2, 2));
            y -= titleH;

            // WASD
            const float k = 44f, gap = 4f, cx = 92f;
            float top = y - 6f;
            Key(panel.transform, "W", new Vector2(cx - k / 2, top), new Vector2(k, k));
            Key(panel.transform, "A", new Vector2(cx - k / 2 - k - gap, top - k - gap), new Vector2(k, k));
            Key(panel.transform, "S", new Vector2(cx - k / 2, top - k - gap), new Vector2(k, k));
            Key(panel.transform, "D", new Vector2(cx - k / 2 + k + gap, top - k - gap), new Vector2(k, k));
            Label(panel.transform, "Move", y, wasdH);
            y -= wasdH;

            // Space
            Key(panel.transform, "SPACE", new Vector2(cx - 70, y - 7), new Vector2(140, 44), 18);
            Label(panel.transform, "Jump", y, rowH);
            y -= rowH;

            MouseRow(panel.transform, sMouseLeft, "Hold + drag", "Rotate camera", y, rowH, cx);
            y -= rowH;
            MouseRow(panel.transform, sMouseLeft, "Click icon", "Interact (doors, buttons)", y, rowH, cx);
        }

        private static void MouseRow(Transform panel, Sprite icon, string action, string desc, float y, float rowH, float cx)
        {
            var img = Img(panel, "Mouse_" + action, icon, Color.white);
            img.preserveAspect = true;
            PlaceTL(img.rectTransform, new Vector2(cx - 22, y - 2), new Vector2(44, 56));

            var a = Txt(panel, "Action", action, fBold, 15, Accent, TextAnchor.MiddleLeft);
            PlaceTL(a.rectTransform, new Vector2(184, y - 6), new Vector2(270, 20));
            var d = Txt(panel, "Desc", desc, fBold, 21, TextMain, TextAnchor.MiddleLeft);
            PlaceTL(d.rectTransform, new Vector2(184, y - 25), new Vector2(270, 28));
        }

        private static void Label(Transform panel, string text, float y, float h)
        {
            var t = Txt(panel, "Label_" + text, text, fBold, 22, TextMain, TextAnchor.MiddleLeft);
            PlaceTL(t.rectTransform, new Vector2(184, y), new Vector2(270, h));
        }

        private static void Key(Transform parent, string letter, Vector2 topLeft, Vector2 size, int fontSize = 22)
        {
            var key = Img(parent, "Key_" + letter, sKey, KeyFace);
            key.type = Image.Type.Sliced;
            PlaceTL(key.rectTransform, topLeft, size);
            var t = Txt(key.transform, "Letter", letter, fBlack, fontSize, KeyText, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, new Vector4(0, 5, 0, 0)); // chừa viền dưới của phím
            UnityEngine.Object.DestroyImmediate(t.GetComponent<Shadow>());
        }

        // ───────────────────────── Nhiệm vụ ─────────────────────────
        // Thanh gọn chỉ có nội dung nhiệm vụ; lúc vào game có hiệu ứng hiện ra (ObjectiveIntro).

        private static void BuildObjective(Transform canvas)
        {
            const string text = "Escape from the school.";
            var panel = Img(canvas, "ObjectivePanel", sRound, PanelBg);
            panel.type = Image.Type.Sliced;
            Place(panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(330, 56));

            var bar = Img(panel.transform, "Accent", sRound, Accent);
            bar.type = Image.Type.Sliced;
            PlaceTL(bar.rectTransform, new Vector2(14, -14), new Vector2(5, 28));

            var d = Txt(panel.transform, "Text", text, fBold, 22, TextMain, TextAnchor.MiddleLeft);
            PlaceTL(d.rectTransform, new Vector2(32, 0), new Vector2(290, 56));

            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<ObjectiveIntro>();
        }

        // ───────────────────────── Nút Reset ─────────────────────────
        // Nền tối như các bảng, icon nằm trên một "phím" sáng giống phím trong bảng CONTROLS.

        private static void BuildResetButton(Transform t, GameManager gm)
        {
            ClearChildren(t);
            var img = t.GetComponent<Image>();
            img.sprite = sRound; img.type = Image.Type.Sliced;
            var rt = (RectTransform)t;
            rt.sizeDelta = new Vector2(186, 68);
            rt.anchoredPosition = new Vector2(-24, -24);

            var key = Img(t, "Key", sKey, KeyFace);
            key.type = Image.Type.Sliced; key.raycastTarget = false;
            PlaceTL(key.rectTransform, new Vector2(12, -12), new Vector2(46, 46));
            var icon = Img(key.transform, "Icon", sRestart, KeyText);
            icon.raycastTarget = false;
            Stretch(icon.rectTransform, new Vector4(10, 13, 10, 7));

            var label = Txt(t, "Label", "RESET", fBlack, 26, TextMain, TextAnchor.MiddleLeft);
            PlaceTL(label.rectTransform, new Vector2(74, 0), new Vector2(100, 68));

            StyleButton(t.GetComponent<Button>(), img, PanelBg);
            Rebind(t.GetComponent<Button>(), gm);
        }

        // ───────────────────────── Icon tương tác ─────────────────────────
        // Vòng tròn tối viền cam, giữa là hình chuột trái (nút trái tô cam như trong bảng CONTROLS).

        private static void BuildInteractIcon(Transform t)
        {
            ClearChildren(t);
            var rt = (RectTransform)t;
            rt.sizeDelta = new Vector2(92, 92);
            var img = t.GetComponent<Image>();
            img.sprite = sCircle; img.type = Image.Type.Simple;

            var ring = Img(t, "Ring", sRing, Accent);
            Stretch(ring.rectTransform, new Vector4(-4, -4, -4, -4));
            ring.raycastTarget = false;

            var glyph = Img(t, "Glyph", sMouseLeft, Color.white);
            glyph.preserveAspect = true; glyph.raycastTarget = false;
            PlaceCenter(glyph.rectTransform, Vector2.zero, new Vector2(42, 54));

            StyleButton(t.GetComponent<Button>(), img, new Color(0.06f, 0.07f, 0.10f, 0.88f));
        }

        // ───────────────────────── Bảng thua / thắng ─────────────────────────
        // Kiểu "dải ngang" của game: màn hình tối lại, một dải tối chạy ngang qua giữa màn hình
        // với viền màu, chữ lớn đập vào, rồi mới hiện dòng phụ và nút. Hiệu ứng do ResultBanner chạy.

        private static void BuildResultPanel(Transform t, GameManager gm, Color accent, string title, string subtitle, string buttonText)
        {
            ClearChildren(t);
            foreach (var old in t.GetComponents<ResultBanner>()) UnityEngine.Object.DestroyImmediate(old);
            var root = t.GetComponent<Image>();
            root.sprite = null;
            root.color = new Color(0, 0, 0, 0); // vẫn chặn click xuống thế giới phía sau

            // Nền tối toàn màn hình, ngả theo màu chủ đạo.
            var dim = Img(t, "Dim", null, new Color(accent.r * 0.08f, accent.g * 0.08f, accent.b * 0.08f, 0.6f));
            Stretch(dim.rectTransform, Vector4.zero);
            dim.raycastTarget = false;
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();

            // Dải ngang.
            var band = Img(t, "Band", null, new Color(0.02f, 0.02f, 0.03f, 0.88f));
            var brt = band.rectTransform;
            brt.anchorMin = new Vector2(0, 0.5f); brt.anchorMax = new Vector2(1, 0.5f); brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0, 40); brt.sizeDelta = new Vector2(0, 250);
            band.raycastTarget = false;
            foreach (float edge in new[] { 1f, 0f })
            {
                var line = Img(band.transform, edge > 0 ? "LineTop" : "LineBottom", null, accent);
                var lrt = line.rectTransform;
                lrt.anchorMin = new Vector2(0, edge); lrt.anchorMax = new Vector2(1, edge); lrt.pivot = new Vector2(0.5f, edge);
                lrt.anchoredPosition = Vector2.zero; lrt.sizeDelta = new Vector2(0, 4);
                line.raycastTarget = false;
            }

            // Chữ lớn.
            var titleGo = new GameObject("TitleGroup", typeof(RectTransform), typeof(CanvasGroup));
            titleGo.transform.SetParent(band.transform, false);
            var trt = (RectTransform)titleGo.transform;
            PlaceCenter(trt, new Vector2(0, 26), new Vector2(1600, 140));
            var tt = Txt(titleGo.transform, "Title", title, fBlack, 118, accent, TextAnchor.MiddleCenter);
            Stretch(tt.rectTransform, Vector4.zero);
            var sh = tt.GetComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(0, -5);

            // Dòng phụ + nút: hiện sau.
            var detGo = new GameObject("Details", typeof(RectTransform), typeof(CanvasGroup));
            detGo.transform.SetParent(t, false);
            Stretch((RectTransform)detGo.transform, Vector4.zero);

            var st = Txt(detGo.transform, "Subtitle", subtitle, fBold, 28, TextDim, TextAnchor.MiddleCenter);
            PlaceCenter(st.rectTransform, new Vector2(0, -38), new Vector2(1200, 40));

            var btnGo = new GameObject("PlayAgainButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(detGo.transform, false);
            var bimg = btnGo.GetComponent<Image>();
            bimg.sprite = sKey; bimg.type = Image.Type.Sliced;
            PlaceCenter((RectTransform)btnGo.transform, new Vector2(0, -170), new Vector2(290, 70));

            var icon = Img(btnGo.transform, "Icon", sRestart, KeyText);
            icon.raycastTarget = false;
            PlaceTL(icon.rectTransform, new Vector2(38, -16), new Vector2(34, 34));
            var bl = Txt(btnGo.transform, "Label", buttonText, fBlack, 28, KeyText, TextAnchor.MiddleCenter);
            Stretch(bl.rectTransform, new Vector4(56, 5, 0, 0));
            UnityEngine.Object.DestroyImmediate(bl.GetComponent<Shadow>());

            var btn = btnGo.GetComponent<Button>();
            StyleButton(btn, bimg, KeyFace);
            Rebind(btn, gm);

            var anim = t.gameObject.AddComponent<ResultBanner>();
            var so = new SerializedObject(anim);
            so.FindProperty("overlay").objectReferenceValue = dimGroup;
            so.FindProperty("band").objectReferenceValue = brt;
            so.FindProperty("title").objectReferenceValue = trt;
            so.FindProperty("titleGroup").objectReferenceValue = titleGo.GetComponent<CanvasGroup>();
            so.FindProperty("details").objectReferenceValue = detGo.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────── Tiện ích UI ─────────────────────────

        private static void StyleButton(Button b, Image target, Color baseColor)
        {
            b.targetGraphic = target;
            target.color = baseColor;
            var c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            c.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            c.selectedColor = Color.white;
            c.colorMultiplier = 1.2f;
            c.fadeDuration = 0.08f;
            b.colors = c;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav; // tránh Space "bấm" nút đang chọn
        }

        private static void Rebind(Button b, GameManager gm)
        {
            if (gm == null) return;
            for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(b.onClick, i);
            UnityEventTools.AddPersistentListener(b.onClick, gm.ResetScene);
        }

        private static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = color;
            return img;
        }

        private static Text Txt(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private static void Place(Image img, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = img.rectTransform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static void PlaceTL(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static void PlaceCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        /// <param name="inset">trái, dưới, phải, trên</param>
        private static void Stretch(RectTransform rt, Vector4 inset)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset.x, inset.y); rt.offsetMax = new Vector2(-inset.z, -inset.w);
        }

        private static void Kill(Transform parent, string name)
        {
            var c = parent.Find(name);
            if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        // ───────────────────────── Asset: font + sprite vẽ bằng SDF ─────────────────────────

        private static void EnsureAssets()
        {
            Directory.CreateDirectory(FontDir);
            fBold = CopyFont("Roboto-Bold.ttf");
            fBlack = CopyFont("Roboto-Black.ttf");

            sRound = MakeSprite("UI_RoundRect", 64, 64, 22, (x, y) => Fill(SdRoundBox(x, y, 31, 31, 18)), Color.white);
            sKey = MakeSprite("UI_Keycap", 64, 64, 20, Keycap, Color.white);
            sCircle = MakeSprite("UI_Circle", 128, 128, 0, (x, y) => Fill(Mathf.Sqrt(x * x + y * y) - 62), Color.white);
            sRing = MakeSprite("UI_Ring", 128, 128, 0, (x, y) => Fill(Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 58) - 4), Color.white);
            sMouseLeft = MakeSpriteRGBA("UI_MouseLeft", 96, 128, (x, y) => Mouse(x, y, true, false));
            sMouseWheel = MakeSpriteRGBA("UI_MouseWheel", 96, 128, (x, y) => Mouse(x, y, false, true));
            sRestart = MakeSprite("UI_Restart", 128, 128, 0, Restart, Color.white);
            AssetDatabase.SaveAssets();
        }

        private static Font CopyFont(string file)
        {
            string dst = FontDir + "/" + file;
            if (!File.Exists(dst))
            {
                string src = Path.GetFullPath("Packages/com.unity.searcher/Editor/Resources/FlatSkin/Font/" + file);
                File.Copy(src, dst);
                AssetDatabase.ImportAsset(dst);
            }
            return AssetDatabase.LoadAssetAtPath<Font>(dst);
        }

        // Toạ độ (x, y) tính từ tâm ảnh, đơn vị pixel, y hướng lên.
        private static float SdRoundBox(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
            float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        private static float Fill(float sd) => Mathf.Clamp01(0.5f - sd); // khử răng cưa 1px

        private static Color Keycap(float x, float y)
        {
            float a = Fill(SdRoundBox(x, y, 31, 31, 14));
            // Viền dưới tối hơn tạo cảm giác phím nổi.
            float face = Fill(SdRoundBox(x, y - 3, 30, 28, 12));
            float shade = Mathf.Lerp(0.62f, 1f, face);
            return new Color(shade, shade, shade, a);
        }

        private static Color Mouse(float x, float y, bool left, bool wheel)
        {
            Color outline = Color.white, hi = new Color(1f, 0.70f, 0.15f, 1f);
            float body = SdRoundBox(x, y, 40, 58, 36);
            float stroke = Fill(Mathf.Abs(body) - 3.5f);
            const float split = 14f;
            bool inside = body < -3.5f;

            float divider = 0;
            if (inside && y > split) divider = Fill(Mathf.Abs(x) - 2.5f);
            if (inside) divider = Mathf.Max(divider, Fill(Mathf.Abs(y - split) - 2.5f));

            float wheelSd = SdRoundBox(x, y - 34, 9, 16, 9);
            float wheelA = Fill(wheelSd);

            Color c = new Color(0, 0, 0, 0);
            if (left && inside && x < -2.5f && y > split + 2.5f && wheelSd > 2f) c = hi; // nút trái
            if (wheel) c = Blend(c, hi, wheelA);                                         // con lăn
            else c = Blend(c, outline, Fill(Mathf.Abs(wheelSd) - 2f) * (left ? 0 : 1));
            c = Blend(c, outline, Mathf.Max(stroke, divider));
            if (left) c = Blend(c, outline, Fill(Mathf.Abs(wheelSd) - 2f) * (x > -3 ? 1 : 0));
            return c;
        }

        private static Color Restart(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ang = Mathf.Atan2(y, x) * Mathf.Rad2Deg; // -180..180
            float ring = Fill(Mathf.Abs(r - 40) - 7);
            if (ang > 20 && ang < 75) ring = 0; // khe hở của mũi tên
            // Đầu mũi tên tại góc 75°, chỉ theo chiều kim đồng hồ.
            float a0 = 75 * Mathf.Deg2Rad;
            Vector2 c = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 40;
            Vector2 tangent = new Vector2(Mathf.Sin(a0), -Mathf.Cos(a0)); // hướng cw
            Vector2 normal = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
            Vector2 tip = c + tangent * 22, b1 = c + normal * 20 - tangent * 4, b2 = c - normal * 20 - tangent * 4;
            float tri = Fill(SdTriangle(new Vector2(x, y), tip, b1, b2));
            return new Color(1, 1, 1, Mathf.Max(ring, tri));
        }

        private static float SdTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(SdSeg(p, a, b), Mathf.Min(SdSeg(p, b, c), SdSeg(p, c, a)));
            float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        }

        private static float SdSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static Color Blend(Color under, Color over, float a)
        {
            float outA = a + under.a * (1 - a);
            if (outA <= 0.0001f) return new Color(0, 0, 0, 0);
            Color c = (over * a + under * under.a * (1 - a)) / outA;
            c.a = outA;
            return c;
        }

        private static Sprite MakeSprite(string name, int w, int h, int border, Func<float, float, float> alpha, Color color)
            => MakeSpriteRGBA(name, w, h, (x, y) => new Color(color.r, color.g, color.b, alpha(x, y)), border);

        private static Sprite MakeSprite(string name, int w, int h, int border, Func<float, float, Color> pixel, Color _)
            => MakeSpriteRGBA(name, w, h, pixel, border);

        private static Sprite MakeSpriteRGBA(string name, int w, int h, Func<float, float, Color> pixel, int border = 0)
        {
            string path = ArtDir + "/" + name + ".png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int py = 0; py < h; py++)
                for (int px = 0; px < w; px++)
                    tex.SetPixel(px, py, pixel(px + 0.5f - w * 0.5f, py + 0.5f - h * 0.5f));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.spriteBorder = new Vector4(border, border, border, border);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
