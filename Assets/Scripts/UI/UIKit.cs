using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 코드로 UI를 만드는 도구 모음
// 좌표는 기획 이미지(720x1280)와 똑같이 "화면 왼쪽 위 기준, 요소의 가운데 위치"로 넣는다.
public static class UIKit
{
    public static TMP_FontAsset Font;

    // ===== 색 =====
    public static readonly Color BG = new Color32(24, 36, 66, 255);
    public static readonly Color Panel = new Color32(14, 22, 44, 255);
    public static readonly Color Line = new Color32(70, 92, 140, 255);
    public static readonly Color Cream = new Color32(243, 233, 210, 255);
    public static readonly Color Ink = new Color32(30, 30, 40, 255);
    public static readonly Color Yellow = new Color32(245, 197, 24, 255);
    public static readonly Color Green = new Color32(60, 179, 113, 255);
    public static readonly Color Red = new Color32(231, 76, 60, 255);
    public static readonly Color Field = new Color32(46, 125, 50, 255);
    public static readonly Color Field2 = new Color32(56, 142, 60, 255);
    public static readonly Color Dirt = new Color32(181, 121, 62, 255);
    public static readonly Color White = new Color32(240, 240, 240, 255);
    public static readonly Color Dim = new Color32(150, 165, 200, 255);
    public static readonly Color Shadow = new Color32(10, 14, 26, 255);
    public static readonly Color Disabled = new Color32(120, 120, 130, 255);
    public static readonly Color LightOff = new Color32(50, 60, 85, 255);

    public const float W = 720f;
    public const float H = 1280f;

    // ===== 동그라미 이미지 (코드로 생성) =====
    static Sprite circle;
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }
    }

    // ===== 기본 틀 =====

    // 화면 전체를 덮는 빈 영역
    public static RectTransform Page(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    // 기획 이미지 좌표(cx, cy = 가운데, 왼쪽 위 기준)로 놓기
    public static RectTransform Node(Transform parent, string name, float cx, float cy, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(cx - W / 2f, -cy);
        return rt;
    }

    // 부모의 가운데 기준으로 놓기 (x 오른쪽 +, y 위쪽 +)
    public static RectTransform Local(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
        return rt;
    }

    public static Image Fill(RectTransform rt, Color color, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    // 전체 화면 단색 배경
    public static Image Background(Transform parent, Color color, bool blockClicks = false)
    {
        return Fill(Page(parent, "Background"), color, blockClicks);
    }

    // 테두리 있는 상자 (+ 도트 느낌 그림자). 안쪽 영역을 돌려준다.
    public static RectTransform Box(Transform parent, string name, float cx, float cy, float w, float h,
                                    Color fill, Color border, float borderWidth = 4f, bool shadow = false)
    {
        if (shadow) Fill(Node(parent, name + "_Shadow", cx + 6, cy + 6, w, h), Shadow);
        var outer = Node(parent, name, cx, cy, w, h);
        Fill(outer, border);
        var inner = Local(outer, "Inner", 0, 0, w - borderWidth * 2, h - borderWidth * 2);
        Fill(inner, fill);
        return inner;
    }

    // 이미 만든 글자 바꾸기 (언어 설정 반영)
    public static void SetText(TMP_Text t, string text)
    {
        if (t != null) t.text = Loc.Tr(text);
    }

    // 글자
    public static TextMeshProUGUI Text(RectTransform rt, string text, float size, Color color,
                                       TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true)
    {
        // 이미 색(Image)이 칠해진 칸이면, 안쪽에 글자용 칸을 하나 더 만든다 (한 오브젝트엔 그래픽 1개만 가능)
        if (rt.GetComponent<Graphic>() != null)
        {
            var holder = Page(rt, "Text");
            rt = holder;
        }
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) t.font = Font;
        t.text = Loc.Tr(text);
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.richText = true;
        t.raycastTarget = false;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        return t;
    }

    public static TextMeshProUGUI Label(Transform parent, string name, string text, float cx, float cy,
                                        float w, float h, float size, Color color,
                                        TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true)
    {
        return Text(Node(parent, name, cx, cy, w, h), text, size, color, align, bold);
    }

    // 버튼 (크림색 판 + 검은 테두리 + 그림자)
    // 버튼과 그림자는 같은 묶음(부모) 안에 있어서, 숨길 때는 SetVisible을 쓴다.
    public static Button Btn(Transform parent, string name, string label, float cx, float cy, float w, float h,
                             float size, Action onClick)
    {
        var group = Node(parent, name, cx, cy, w, h);
        Fill(Local(group, "Shadow", 6, -6, w, h), Shadow);
        var outer = Local(group, "Button", 0, 0, w, h);
        var border = Fill(outer, Ink, true);
        var face = Fill(Local(outer, "Face", 0, 0, w - 8, h - 8), Cream);
        var txt = Text(Local(outer, "Label", 0, 2, w - 12, h - 8), label, size, Ink);

        var btn = outer.gameObject.AddComponent<Button>();
        btn.targetGraphic = border;
        var cb = btn.colors;
        cb.disabledColor = Color.white; // 비활성 표현은 SetStyle이 직접 한다
        btn.colors = cb;
        // 키보드 엔터가 '마지막에 누른 버튼'을 다시 누르지 않게: 방향키 이동 끄고, 클릭 후 선택 해제
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(() =>
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        });
        if (onClick != null) btn.onClick.AddListener(() => onClick());

        var style = outer.gameObject.AddComponent<ButtonStyle>();
        style.face = face;
        style.label = txt;
        return btn;
    }

    public static void SetVisible(Button b, bool visible)
    {
        b.transform.parent.gameObject.SetActive(visible);
    }

    public static void SetStyle(Button b, bool selected, bool disabled = false)
    {
        var s = b.GetComponent<ButtonStyle>();
        b.interactable = !disabled;
        if (s == null) return;
        s.face.color = disabled ? Disabled : (selected ? Green : Cream);
        s.label.color = selected ? White : Ink;
    }

    public static void SetLabel(Button b, string text)
    {
        var s = b.GetComponent<ButtonStyle>();
        if (s != null) s.label.text = Loc.Tr(text);
    }

    // 동그라미
    public static Image Dot(Transform parent, string name, float cx, float cy, float d, Color color)
    {
        var img = Fill(Node(parent, name, cx, cy, d, d), color);
        img.sprite = Circle;
        return img;
    }

    public static Image DotLocal(Transform parent, string name, float x, float y, float d, Color color)
    {
        var img = Fill(Local(parent, name, x, y, d, d), color);
        img.sprite = Circle;
        return img;
    }

    // 45도 돌린 네모 (야구 베이스, 다이아몬드)
    public static Image Diamond(Transform parent, string name, float cx, float cy, float halfDiagonal, Color color)
    {
        float side = halfDiagonal * 1.41421356f;
        var rt = Node(parent, name, cx, cy, side, side);
        rt.localRotation = Quaternion.Euler(0, 0, 45f);
        return Fill(rt, color);
    }

    public static string Hex(Color c)
    {
        return "#" + ColorUtility.ToHtmlStringRGB(c);
    }

    public static string Colored(string text, Color c)
    {
        return "<color=" + Hex(c) + ">" + text + "</color>";
    }

    // ===== 도트 선수 (블록으로 그림) =====
    // cx = 가운데, top = 맨 위, u = 블록 한 칸 크기. 가로 10칸 x 세로 18칸
    public static void Person(Transform parent, float cx, float top, float u, Color uniform, Color cap, Color hair)
    {
        Color skin = new Color32(240, 200, 160, 255);
        Color pants = new Color32(60, 60, 70, 255);
        Block(parent, cx, top, u, -3, 0, 6, 2, cap);
        Block(parent, cx, top, u, -3, 2, 7, 1, cap);
        Block(parent, cx, top, u, -3, 3, 6, 4, skin);
        Block(parent, cx, top, u, -3, 3, 1, 2, hair);
        Block(parent, cx, top, u, -2, 4, 1, 1, Ink);
        Block(parent, cx, top, u, 1, 4, 1, 1, Ink);
        Block(parent, cx, top, u, -4, 7, 8, 6, uniform);
        Block(parent, cx, top, u, -1, 7, 2, 6, White);
        Block(parent, cx, top, u, -5, 8, 1, 4, skin);
        Block(parent, cx, top, u, 4, 8, 1, 4, skin);
        Block(parent, cx, top, u, -3, 13, 2, 4, pants);
        Block(parent, cx, top, u, 1, 13, 2, 4, pants);
        Block(parent, cx, top, u, -4, 17, 3, 1, Ink);
        Block(parent, cx, top, u, 1, 17, 3, 1, Ink);
    }

    static void Block(Transform parent, float cx, float top, float u, float x, float y, float w, float h, Color c)
    {
        Fill(Node(parent, "Px", cx + (x + w / 2f) * u, top + (y + h / 2f) * u, w * u, h * u), c);
    }

    // ===== 스크롤 목록 =====
    // 돌려주는 content 안에 Node(content, ...)로 넣으면 cy는 목록 맨 위 기준이 된다.
    public static RectTransform Scroll(Transform parent, string name, float cx, float cy, float w, float h, float contentHeight)
    {
        var view = Node(parent, name, cx, cy, w, h);
        Fill(view, new Color(0, 0, 0, 0), true);
        view.gameObject.AddComponent<RectMask2D>();

        var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(view, false);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(w, Mathf.Max(h, contentHeight));
        content.anchoredPosition = Vector2.zero;

        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = content;
        sr.viewport = view;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40f;

        // 내용이 넘치면 오른쪽에 스크롤바 (끌어서 내리거나 마우스 휠로 내린다)
        if (contentHeight > h)
        {
            var track = Node(parent, name + "_Bar", cx + w / 2f + 10, cy, 14, h);
            Fill(track, Ink, true);
            var handle = Local(track, "Handle", 0, 0, 0, 0);
            var handleImg = Fill(handle, Line, true);
            handle.sizeDelta = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = handleImg;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            sr.verticalScrollbar = bar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }
        return content;
    }

    // ===== 위쪽 제목줄 (오른쪽에 코인) =====
    public static TextMeshProUGUI TopBar(Transform parent, string title)
    {
        Box(parent, "TopBar", 360, 55, UIKit.W, 110, Panel, Line);
        Label(parent, "TopTitle", title, 250, 55, 440, 60, 32, White, TextAlignmentOptions.Left);
        Dot(parent, "CoinRing", 540, 55, 36, Ink);
        Dot(parent, "Coin", 540, 55, 30, Yellow);
        Label(parent, "CoinC", "C", 540, 55, 30, 30, 18, Ink);
        return Label(parent, "Coins", SaveSystem.Data.coins.ToString(), 620, 55, 120, 50, 30, Yellow, TextAlignmentOptions.Left);
    }

    // ===== 아래쪽 탭 =====
    public static readonly string[] Tabs = { "홈", "구단", "선수", "뽑기", "설정" };

    public static void TabBar(Transform parent, int active)
    {
        Box(parent, "TabBar", 360, 1220, UIKit.W, 120, Panel, Line);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int tab = i;
            float cx = 72 + i * 144;
            var area = Node(parent, "Tab" + i, cx, 1220, 136, 108);
            var bg = Fill(area, i == active ? (Color)new Color32(36, 54, 96, 255) : new Color(0, 0, 0, 0), true);
            var btn = area.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => GameApp.Instance.ShowTab(tab));
            Color c = i == active ? Yellow : Dim;
            var icon = Node(parent, "TabIcon" + i, cx, 1196, 36, 36);
            Fill(icon, c);
            Fill(Local(icon, "Hole", 0, 0, 26, 26), Panel);
            Label(parent, "TabLabel" + i, Tabs[i], cx, 1248, 136, 36, 24, c);
        }
    }

    // ===== 팝업 =====
    public static RectTransform Popup(Transform parent, string title, string message,
                                      string okLabel, Action onOk, string cancelLabel = null, Action onCancel = null)
    {
        var page = Page(parent, "Popup");
        Background(page, new Color(0, 0, 0, 0.7f), true);
        Box(page, "PopupBox", 360, 640, 600, 460, Panel, Yellow, 6, true);
        Label(page, "PopupTitle", title, 360, 470, 560, 60, 40, Yellow);
        Label(page, "PopupMsg", message, 360, 615, 540, 220, 26, White, TextAlignmentOptions.Center, false);
        GameObject go = page.gameObject;
        if (cancelLabel == null)
        {
            Btn(page, "Ok", okLabel, 360, 790, 260, 80, 30, () => { UnityEngine.Object.Destroy(go); if (onOk != null) onOk(); });
        }
        else
        {
            Btn(page, "Ok", okLabel, 230, 790, 220, 80, 28, () => { UnityEngine.Object.Destroy(go); if (onOk != null) onOk(); });
            Btn(page, "Cancel", cancelLabel, 490, 790, 220, 80, 28, () => { UnityEngine.Object.Destroy(go); if (onCancel != null) onCancel(); });
        }
        return page;
    }
}
