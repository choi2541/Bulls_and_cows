using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 구단 탭: 타선 / 후보 / 투수 짜기
// 아래 목록의 선수를 위 자리로 끌어다 놓는다. (선수 누르고 → 자리 누르기도 가능)
public static class LineupView
{
    static int mode;                    // 0 타선, 1 후보, 2 투수
    static string pickedCard;           // 목록에서 누른 선수
    static int pickedSlot = -1;         // 위에서 누른 자리
    static readonly CardFilter filter = new CardFilter();
    public static bool managerMode;     // 감독 모드 학교 선수단 편성 중

    static readonly string[] ModeNames = { "타선 짜기", "후보 짜기", "투수 짜기" };
    static readonly string[] PitcherSlotNames = { "1회 선발", "2회 중계", "3회~ 마무리" };

    static SlotKind Kind { get { return mode == 0 ? SlotKind.Lineup : (mode == 1 ? SlotKind.Bench : SlotKind.Pitcher); } }

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "LineupView");
        UIKit.Background(page, UIKit.BG);
        UIKit.TopBar(page, managerMode ? "학교 선수단 편성" : "구단 편성");

        // 모드 버튼
        for (int i = 0; i < 3; i++)
        {
            int m = i;
            var b = UIKit.Btn(page, "Mode" + i, ModeNames[i], 130 + i * 230, 150, 210, 60, 26, () =>
            {
                mode = m;
                ClearPick();
                Refresh();
            });
            UIKit.SetStyle(b, mode == i);
        }

        BuildSlots(page);

        UIKit.Label(page, "Hint", "선수를 끌어서 위 자리에 놓으세요\n(선수 누르고 자리 누르기도 돼요)", 250, 585, 440, 60, 20, UIKit.Dim,
                    TextAlignmentOptions.Center, false);
        UIKit.Btn(page, "Auto", "자동 편성", 600, 585, 190, 56, 24, () =>
        {
            Team.AutoLineup();
            SaveSystem.Save();
            ClearPick();
            Refresh();
        });

        bool pitcher = mode == 2;
        filter.BuildBar(page, 650, pitcher ? CardFilter.PitcherAbilities : CardFilter.BatterAbilities, true, Refresh);
        BuildPool(page, pitcher);

        if (managerMode)
            UIKit.Btn(page, "Back", "감독실로", 360, 1215, 400, 80, 30, () => GameApp.Instance.ShowManager());
        else UIKit.TabBar(page, 1);
        return page.gameObject;
    }

    static void Refresh()
    {
        if (managerMode) GameApp.Instance.ShowManagerLineup();
        else GameApp.Instance.ShowTab(1);
    }
    static void ClearPick() { pickedCard = null; pickedSlot = -1; }

    // ===== 위: 자리 =====

    static void BuildSlots(Transform page)
    {
        var cards = Team.Cards(Kind);
        if (mode == 0)
        {
            // 타선 9자리: 3 x 3
            for (int i = 0; i < cards.Count && i < Team.LineupSize; i++)
            {
                float cx = 130 + (i % 3) * 230, cy = 255 + (i / 3) * 112;
                Slot(page, i, (i + 1) + "번 " + Team.Positions[i], cards[i], cx, cy, 210, 100);
            }
        }
        else
        {
            for (int i = 0; i < cards.Count && i < 3; i++)
            {
                string label = mode == 1 ? "후보 " + (i + 1) : PitcherSlotNames[i];
                Slot(page, i, label, cards[i], 130 + i * 230, 300, 210, 150);
            }
            string info = mode == 1
                ? "후보는 타선에 빈자리가 생기면 들어갈 선수예요"
                : "1회는 선발, 2회는 중계, 3회부터는 마무리가 던져요";
            UIKit.Label(page, "ModeInfo", info, 360, 450, 640, 40, 22, UIKit.Dim, TextAlignmentOptions.Center, false);
        }
    }

    static void Slot(Transform page, int index, string label, PlayerCard c, float cx, float cy, float w, float h)
    {
        bool sel = pickedSlot == index;
        Color col = Names.GradeColor(c.CardGrade);
        var outer = UIKit.Node(page, "Slot" + index, cx, cy, w, h);
        var border = UIKit.Fill(outer, sel ? UIKit.Yellow : col, true);
        UIKit.Fill(UIKit.Local(outer, "Inner", 0, 0, w - 8, h - 8), sel ? (Color)new Color32(36, 54, 96, 255) : UIKit.Panel);

        float top = h / 2f;
        UIKit.Text(UIKit.Local(outer, "Label", 0, top - 20, w - 12, 28), label, 20, UIKit.Yellow);
        UIKit.Text(UIKit.Local(outer, "Name", 0, 0, w - 12, 36), c.name, 28, UIKit.White);
        string ab = c.MainAbility == AbilityType.None ? "일반" : Names.Ability(c.MainAbility);
        if (c.dual) ab += "+" + Names.Ability(c.dualAbility);
        UIKit.Text(UIKit.Local(outer, "Sub", 0, -top + 20, w - 12, 28), Names.GradeName(c.CardGrade) + "  " + ab, 19, col,
                   TextAlignmentOptions.Center, false);

        var btn = outer.gameObject.AddComponent<Button>();
        btn.targetGraphic = border;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(() =>
        {
            if (pickedCard != null) { Put(index, pickedCard); return; }
            pickedSlot = pickedSlot == index ? -1 : index;
            Refresh();
        });

        // 자리끼리도 끌어서 순서를 바꿀 수 있다
        outer.gameObject.AddComponent<DragItem>().cardId = c.id;
        outer.gameObject.AddComponent<DropSlot>().onDrop = id => Put(index, id);
    }

    static void Put(int index, string cardId)
    {
        Team.Assign(Kind, index, cardId);
        SaveSystem.Save();
        ClearPick();
        Refresh();
    }

    // ===== 아래: 선수 목록 =====

    static void BuildPool(Transform page, bool pitcher)
    {
        var list = filter.Apply(Team.Owned(pitcher));
        UIKit.Label(page, "PoolTitle", (pitcher ? "투수 " : "타자 ") + list.Count + "명", 360, 700, 300, 30, 22, UIKit.Yellow);

        if (list.Count == 0)
        {
            UIKit.Label(page, "None", "조건에 맞는 선수가 없어요", 360, 900, 640, 40, 22, UIKit.Dim,
                        TextAlignmentOptions.Center, false);
            return;
        }

        const float rowH = 54f;
        var content = UIKit.Scroll(page, "Pool", 350, 935, 660, 420, list.Count * rowH + 8);
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            bool sel = pickedCard == c.id;
            var b = CardWidget.Row(content, WhereIs(c.id), c, 360, 30 + i * rowH, 640, 48, sel, () =>
            {
                if (pickedSlot >= 0) { Put(pickedSlot, c.id); return; }
                pickedCard = pickedCard == c.id ? null : c.id;
                Refresh();
            });
            b.gameObject.AddComponent<DragItem>().cardId = c.id;
        }
    }

    // 이 선수가 지금 어디에 있나 (목록 왼쪽에 표시)
    static string WhereIs(string id)
    {
        string w = Where(id);
        if (!managerMode) return w;
        var c = Team.Find(id);
        string year = c != null && c.schoolYear > 0 ? c.schoolYear + "학년" : "";
        return w == "" ? year : w + " " + year;
    }

    static string Where(string id)
    {
        TeamData d = managerMode ? (TeamData)Manager.M : SaveSystem.Data;
        int i = d.lineup.IndexOf(id);
        if (i >= 0) return (i + 1) + "번";
        if (d.bench.Contains(id)) return "후보";
        i = d.pitchers.IndexOf(id);
        if (i >= 0) return Team.PitcherRoles[i];
        return "";
    }
}
