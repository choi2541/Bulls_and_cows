using TMPro;
using UnityEngine;

// 토너먼트 지도: 예선 1 (아래) → 결승 (위)
public static class StoryMapView
{
    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "StoryMapView");
        UIKit.Background(page, UIKit.BG);
        UIKit.TopBar(page, "전국 고교 대회");
        var d = SaveSystem.Data;
        var stages = StoryData.Stages;
        int n = stages.Length;

        for (int k = 0; k < n; k++)
        {
            int i = n - 1 - k;                // 위에서부터 결승
            var st = stages[i];
            float y = 175 + k * 132;
            bool cleared = i < d.storyCleared;
            bool now = i == d.storyCleared;
            Color col = now ? UIKit.Yellow : (cleared ? UIKit.Green : new Color32(70, 80, 110, 255));

            if (k < n - 1)
            {
                bool lit = i - 1 < d.storyCleared;
                UIKit.Fill(UIKit.Node(page, "Link", 360, y + 66, 8, 36), lit ? UIKit.Green : UIKit.Line);
            }

            var inner = UIKit.Box(page, "Stage" + i, 360, y, 540, 96, now ? (Color)new Color32(36, 54, 96, 255) : UIKit.Panel, col, now ? 6 : 4);
            UIKit.Label(page, "Round" + i, st.round, 150, y, 110, 40, 26, col);
            UIKit.Label(page, "School" + i, st.school, 380, y - 14, 300, 40, 30, cleared || now ? UIKit.White : UIKit.Dim);
            UIKit.Label(page, "Concept" + i, st.concept, 380, y + 22, 300, 30, 20, UIKit.Dim, TextAlignmentOptions.Center, false);
            UIKit.Label(page, "Mark" + i, cleared ? "클리어" : (now ? "도전!" : "잠김"), 580, y, 90, 30, 20, col);

            if (cleared || now)
            {
                int index = i;
                var btn = inner.gameObject.AddComponent<UnityEngine.UI.Button>();
                var img = inner.GetComponent<UnityEngine.UI.Image>();
                img.raycastTarget = true;
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => AskStage(index));
            }
        }

        string bottom = d.storyCleared >= n ? "우승! 야구부는 계속된다!" : "우승하면 야구부 존속!";
        UIKit.Label(page, "Goal", bottom, 360, 1105, 600, 40, 26, UIKit.Yellow);
        UIKit.TabBar(page, 0);
        return page.gameObject;
    }

    static void AskStage(int i)
    {
        var st = StoryData.Stages[i];
        var app = GameApp.Instance;
        string msg = st.school + "  (" + st.concept + ")\n\n" + st.tip +
                     "\n\n상대 등급: " + Names.GradeName(st.minGrade) + " ~ " + Names.GradeName(st.maxGrade) +
                     "\n라인업은 구단 탭에서 바꿀 수 있어요";
        UIKit.Popup(app.Root, st.round, msg, "경기 시작", () => app.StartStoryMatch(i, true), "라인업", () => app.ShowTab(1));
    }
}
