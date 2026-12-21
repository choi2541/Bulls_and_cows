using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 경기 준비 화면: 타자 능력 / 투수 능력 / 공격 순서를 하나씩 고른다
// 같은 버튼을 다시 누르면 선택 취소, 셋 다 골라야 "플레이 볼!!"이 눌린다.
public class SelectView : MonoBehaviour
{
    class Group
    {
        public List<Button> buttons = new List<Button>();
        public string[] descriptions;
        public TextMeshProUGUI desc;
        public int selected = -1;
    }

    static readonly AbilityType[] BatterOptions = { AbilityType.None, AbilityType.Contact, AbilityType.Power, AbilityType.Speed };
    static readonly AbilityType[] PitcherOptions = { AbilityType.None, AbilityType.Velocity, AbilityType.Control, AbilityType.Movement };

    readonly List<Group> groups = new List<Group>();
    Button playButton;

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "SelectView");
        page.gameObject.AddComponent<SelectView>().Init(page);
        return page.gameObject;
    }

    void Init(RectTransform page)
    {
        UIKit.Background(page, UIKit.BG);
        var head = UIKit.Box(page, "Header", 360, 87, 672, 126, UIKit.Panel, UIKit.Line);
        UIKit.Text(head, "연습 경기", 52, UIKit.Yellow);

        AddGroup(page, "내 타자 능력 (주전)", new[] { "일반", "컨택", "파워", "주루" }, new[]
        {
            "능력 없음",
            "첫 추리 뒤 정답 숫자 하나를 자리까지 공개",
            "4S 홈런 확률 +18%, 대신 커트 불가",
            "번트 가능, 안타 때 50% 확률로 2루까지"
        }, 230);

        AddGroup(page, "내 투수 능력", new[] { "일반", "구속", "제구", "구위" }, new[]
        {
            "능력 없음",
            "(올스타) AI 타자가 생각할 틈이 없어 덜 똑똑해짐",
            "(주전) 한 경기 3타석, 비밀 숫자에 같은 숫자 한 쌍",
            "(주전) AI 안타 확률 -16%, 커트당하면 회복"
        }, 470);

        AddGroup(page, "공격 순서", new[] { "선공", "후공" }, new[]
        {
            "1회 초, 내가 먼저 공격",
            "1회 초 수비부터, 말에 공격"
        }, 710);

        UIKit.Label(page, "Notice", "셋 다 골라야 시작할 수 있어요", 360, 940, 700, 40, 24, UIKit.Dim,
                    TextAlignmentOptions.Center, false);
        playButton = UIKit.Btn(page, "Play", "플레이 볼!!", 360, 1050, 400, 110, 46, OnPlay);
        UIKit.Btn(page, "Back", "홈으로", 360, 1196, 220, 70, 24, () => GameApp.Instance.ShowTab(0));

        Refresh();
    }

    void AddGroup(RectTransform page, string title, string[] labels, string[] descriptions, float y)
    {
        var g = new Group();
        g.descriptions = descriptions;
        int index = groups.Count;
        groups.Add(g);

        UIKit.Label(page, title, title, 360, y, 600, 50, 34, UIKit.White);

        float bw = labels.Length > 3 ? 150f : 180f, gap = labels.Length > 3 ? 18f : 30f;
        float total = labels.Length * bw + (labels.Length - 1) * gap;
        float x0 = 360 - total / 2f + bw / 2f;
        for (int i = 0; i < labels.Length; i++)
        {
            int option = i;
            g.buttons.Add(UIKit.Btn(page, labels[i], labels[i], x0 + i * (bw + gap), y + 90, bw, 84, 30,
                                    () => OnPick(index, option)));
        }
        g.desc = UIKit.Label(page, title + "_Desc", "", 360, y + 166, 680, 40, 22, UIKit.Dim,
                             TextAlignmentOptions.Center, false);
    }

    void OnPick(int group, int option)
    {
        var g = groups[group];
        g.selected = g.selected == option ? -1 : option; // 같은 버튼 다시 누르면 취소
        Refresh();
    }

    void Refresh()
    {
        bool allChosen = true;
        foreach (var g in groups)
        {
            for (int i = 0; i < g.buttons.Count; i++)
                UIKit.SetStyle(g.buttons[i], i == g.selected);
            UIKit.SetText(g.desc, g.selected >= 0 ? g.descriptions[g.selected] : "");
            if (g.selected < 0) allChosen = false;
        }
        UIKit.SetStyle(playButton, false, !allChosen);
    }

    void OnPlay()
    {
        foreach (var g in groups) if (g.selected < 0) return;
        MatchSetup.PreparePractice(BatterOptions[groups[0].selected], PitcherOptions[groups[1].selected],
                                   groups[2].selected == 0);
        GameApp.Instance.ShowMatch();
    }
}
