using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 선수 카드 그림 (등급 색 테두리 + 도트 선수 + 이름 + 능력)
public static class CardWidget
{
    static readonly Color MyUniform = new Color32(40, 90, 170, 255);
    static readonly Color AiUniform = new Color32(170, 60, 60, 255);

    public static readonly Color[] RainbowColors =
    {
        new Color32(240, 80, 80, 255), new Color32(250, 160, 60, 255), new Color32(250, 220, 70, 255),
        new Color32(110, 210, 110, 255), new Color32(90, 160, 240, 255), new Color32(170, 110, 230, 255)
    };

    // 무지개 줄무늬 칠하기 (유망주 표시)
    public static void Rainbow(RectTransform rt, float w, float h)
    {
        float sw = w / RainbowColors.Length;
        for (int i = 0; i < RainbowColors.Length; i++)
            UIKit.Fill(UIKit.Local(rt, "Rainbow" + i, -w / 2f + sw * (i + 0.5f), 0, sw, h), RainbowColors[i]);
    }

    public static RectTransform Build(Transform parent, PlayerCard c, float cx, float cy, float w, float h,
                                      bool opponent = false, Action onClick = null)
    {
        Color col = Names.GradeColor(c.CardGrade);
        float big = w / 300f;   // 큰 카드(300px) 대비 비율

        UIKit.Fill(UIKit.Node(parent, "CardShadow", cx + 6, cy + 6, w, h), UIKit.Shadow);
        var root = UIKit.Node(parent, "Card_" + c.name, cx, cy, w, h);
        var frame = UIKit.Fill(root, col, onClick != null);
        UIKit.Fill(UIKit.Local(root, "Inner", 0, 0, w - 10, h - 10), UIKit.Panel);

        float band = Mathf.Max(24f, h * 0.09f);
        var head = UIKit.Local(root, "Head", 0, h / 2f - 5 - band / 2f, w - 10, band);
        UIKit.Fill(head, col);
        if (c.prospect) Rainbow(head, w - 10, band);   // 유망주: 무지개 띠
        string headText = (c.prospect ? "유망주 " : "") + Names.GradeName(c.CardGrade) + (c.dual ? " 듀얼" : "");
        UIKit.Text(head, headText, Mathf.Max(15f, 26f * big), UIKit.Ink);

        // 도트 선수 (카드 기준 위치를 화면 좌표로 바꿔서 그림)
        float u = Mathf.Max(3f, w / 26f);
        float top = cy - h / 2f + 5 + band + h * 0.06f;
        UIKit.Person(parent, cx, top, u, opponent ? AiUniform : MyUniform, c.isPitcher ? new Color32(30, 30, 50, 255) : (Color)new Color32(200, 60, 60, 255), new Color32(60, 40, 30, 255));

        float nameSize = Mathf.Max(16f, 30f * big);
        UIKit.Label(parent, "Name", c.name, cx, cy + h / 2f - h * 0.2f, w - 12, nameSize * 1.4f, nameSize, UIKit.White);
        string ability = c.MainAbility == AbilityType.None ? "일반" : Names.Ability(c.MainAbility);
        if (c.dual) ability += "+" + Names.Ability(c.dualAbility);
        float abSize = Mathf.Max(14f, 24f * big);
        UIKit.Label(parent, "Ability", c.RoleName + " " + ability, cx, cy + h / 2f - h * 0.09f, w - 12, abSize * 1.4f, abSize, col,
                    TextAlignmentOptions.Center, false);

        if (onClick != null)
        {
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = frame;
            btn.onClick.AddListener(() => onClick());
        }
        return root;
    }

    // 목록용 한 줄 (번호/이름/등급/능력)
    public static Button Row(Transform parent, string left, PlayerCard c, float cx, float cy, float w, float h,
                             bool highlight, Action onClick)
    {
        Color col = Names.GradeColor(c.CardGrade);
        var outer = UIKit.Node(parent, "Row_" + c.name, cx, cy, w, h);
        var border = UIKit.Fill(outer, highlight ? UIKit.Yellow : col, true);
        UIKit.Fill(UIKit.Local(outer, "Inner", 0, 0, w - 6, h - 6), highlight ? (Color)new Color32(36, 54, 96, 255) : UIKit.Panel);

        float x0 = -w / 2f;
        float size = Mathf.Min(24f, h * 0.48f);
        UIKit.Text(UIKit.Local(outer, "Left", x0 + w * 0.09f, 0, w * 0.16f, h), left, size, UIKit.Yellow);
        UIKit.Text(UIKit.Local(outer, "Name", x0 + w * 0.32f, 0, w * 0.28f, h), c.name, size, UIKit.White);
        UIKit.Text(UIKit.Local(outer, "Grade", x0 + w * 0.56f, 0, w * 0.2f, h), (c.prospect ? "유망 " : "") + Names.GradeName(c.CardGrade) + (c.dual ? "*" : ""), size,
                   c.prospect ? RainbowColors[5] : col);
        string ab = c.MainAbility == AbilityType.None ? "일반" : Names.Ability(c.MainAbility);
        if (c.dual) ab += "+" + Names.Ability(c.dualAbility);
        UIKit.Text(UIKit.Local(outer, "Ability", x0 + w * 0.82f, 0, w * 0.3f, h), ab, size, UIKit.White,
                   TextAlignmentOptions.Center, false);

        var btn = outer.gameObject.AddComponent<Button>();
        btn.targetGraphic = border;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        if (onClick != null) btn.onClick.AddListener(() => onClick());
        return btn;
    }
}
