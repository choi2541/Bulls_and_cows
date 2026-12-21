using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

// 감독 모드: 감독실 (주간 행동, 다음 경기, 시즌 끝, 엔딩)
public static class ManagerView
{
    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "ManagerView");
        UIKit.Background(page, UIKit.BG);
        UIKit.TopBar(page, "감독실");
        var m = Manager.M;

        if (!m.active) BuildIntro(page);
        else if (m.finished) BuildEnding(page);
        else if (m.seasonOver) BuildSeasonEnd(page);
        else BuildOffice(page);
        return page.gameObject;
    }

    // ===== 처음 =====
    static void BuildIntro(RectTransform page)
    {
        var app = GameApp.Instance;
        UIKit.Label(page, "Title", "감독 모드", 360, 240, 600, 70, 54, UIKit.Yellow);
        string info =
            "새싹고 야구부 감독이 되어 5년 동안 팀을 이끌어요\n\n" +
            "- 해마다 전국 대회 7경기 (지면 그 해 끝)\n" +
            "- 경기 사이에 훈련, 휴식, 스카우트, 연습 경기\n" +
            "- 3학년은 졸업하고 신입생이 들어와요\n" +
            "- 스카우트로 무지개 유망주를 찾아보세요\n" +
            "- 뽑기 카드와는 따로인 학교 선수단이에요";
        UIKit.Box(page, "InfoBox", 360, 560, 640, 400, UIKit.Panel, UIKit.Line);
        UIKit.Label(page, "Info", info, 360, 560, 600, 370, 24, UIKit.White, TextAlignmentOptions.Center, false);
        UIKit.Btn(page, "Start", "감독 시작!", 360, 860, 420, 100, 38, () =>
        {
            Manager.NewGame();
            app.ShowManager();
        });
        UIKit.Btn(page, "Home", "홈으로", 360, 1000, 300, 80, 28, () => app.ShowTab(0));
    }

    // ===== 감독실 =====
    static void BuildOffice(RectTransform page)
    {
        var app = GameApp.Instance;
        var m = Manager.M;
        var st = Manager.CurrentStage();

        UIKit.Box(page, "Header", 360, 195, 640, 130, UIKit.Panel, UIKit.Yellow);
        UIKit.Label(page, "Year", StoryData.MySchool + " 야구부   감독 " + m.year + "년차 / " + Manager.Years, 360, 160, 600, 44, 30, UIKit.Yellow);
        UIKit.Label(page, "Record", "우승 " + m.titles + "번   통산 " + m.totalWins + "승   선수 " + m.cards.Count + "명", 360, 210, 600, 36, 22, UIKit.White);
        UIKit.Label(page, "Prospect", "스카우트 유망주 확률 " + Mathf.RoundToInt(Manager.ProspectChance) + "%", 360, 244, 600, 30, 20, UIKit.Dim);

        // 팀 컨디션
        UIKit.Label(page, "CondLabel", "팀 컨디션 " + m.condition, 150, 300, 220, 36, 24, UIKit.White, TextAlignmentOptions.Left, false);
        UIKit.Fill(UIKit.Node(page, "CondBar", 470, 300, 400, 26), UIKit.Ink);
        Color cc = m.condition >= 60 ? UIKitColors.Good : (m.condition >= 30 ? UIKitColors.Warn : UIKitColors.Bad);
        float cw = 392f * m.condition / 100f;
        if (cw > 1f) UIKit.Fill(UIKit.Node(page, "CondFill", 274 + cw / 2f, 300, cw, 18), cc);

        // 주간 행동
        UIKit.Label(page, "ActTitle", "이번 주 행동  (" + m.actionsLeft + "/" + Manager.ActionsPerWeek + " 남음)", 360, 358, 600, 36, 26, UIKit.Yellow);
        Action(page, "Train", "훈련", "경험치 +, 컨디션 -" + Manager.TrainCost, 200, 420, () => Show(Manager.Train()));
        Action(page, "Rest", "휴식", "컨디션 +" + Manager.RestGain, 520, 420, () => Show(Manager.Rest()));
        Action(page, "Scout", "스카우트", "중학교 방문", 200, 530, OpenScout);
        Action(page, "Practice", "연습 경기", "코인 + 경험치", 520, 530, () => Show(Manager.Practice()));

        // 다음 경기
        var nb = UIKit.Btn(page, "Match", "경기 시작: " + st.round + " vs " + st.school, 360, 660, 640, 90, 30, () =>
        {
            if (m.actionsLeft > 0)
                UIKit.Popup(app.Root, "행동이 남았어요", "이번 주 행동이 " + m.actionsLeft + "번 남았어요.\n그래도 경기를 시작할까요?", "시작",
                            () => app.StartManagerMatch(), "취소", null);
            else app.StartManagerMatch();
        });
        UIKit.SetStyle(nb, m.actionsLeft == 0);
        UIKit.Label(page, "Tip", st.concept + "  /  " + st.tip, 360, 730, 640, 56, 19, UIKit.Dim, TextAlignmentOptions.Center, false);

        UIKit.Btn(page, "Lineup", "선수단 편성", 200, 815, 300, 72, 26, () => app.ShowManagerLineup());
        UIKit.Btn(page, "Home", "홈으로", 520, 815, 300, 72, 26, () => app.ShowTab(0));

        // 소식
        UIKit.Box(page, "News", 360, 1020, 640, 260, UIKit.Panel, UIKit.Line);
        UIKit.Label(page, "NewsTitle", "최근 소식", 360, 918, 600, 36, 24, UIKit.Yellow);
        string news = string.Join("\n", m.news.Take(5).ToArray());
        UIKit.Label(page, "NewsText", news, 360, 1040, 600, 200, 21, UIKit.White, TextAlignmentOptions.Top, false);
    }

    static void Action(RectTransform page, string name, string label, string sub, float x, float y, System.Action onClick)
    {
        bool can = Manager.CanAct;
        var b = UIKit.Btn(page, name, label, x, y, 300, 70, 28, () =>
        {
            if (!Manager.CanAct)
            {
                UIKit.Popup(GameApp.Instance.Root, "행동 끝", "이번 주 행동을 다 썼어요.\n경기를 시작하세요!", "확인", null);
                return;
            }
            onClick();
        });
        if (!can) UIKit.SetStyle(b, false, true);
        UIKit.Label(page, name + "Sub", sub, x, y + 48, 300, 26, 18, UIKit.Dim);
    }

    static void Show(string msg)
    {
        var app = GameApp.Instance;
        UIKit.Popup(app.Root, "감독 일지", msg, "확인", () => app.ShowManager());
    }

    // ===== 스카우트 =====
    static void OpenScout()
    {
        var app = GameApp.Instance;
        string block = Manager.ScoutBlock();
        if (block != null) { UIKit.Popup(app.Root, "스카우트 불가", block, "확인", null); return; }

        Manager.UseScoutAction();
        var cands = Manager.ScoutCandidates();
        var page = UIKit.Page(app.Root, "ScoutPopup");
        GameObject go = page.gameObject;
        UIKit.Background(page, new Color(0, 0, 0, 0.85f), true);
        UIKit.Box(page, "Box", 360, 640, 680, 720, UIKit.Panel, UIKit.Yellow, 6, true);
        UIKit.Label(page, "Title", cands[0].school + " 방문", 360, 330, 620, 56, 40, UIKit.Yellow);
        UIKit.Label(page, "Sub", "한 명을 데려올 수 있어요 (1학년으로 입학)", 360, 382, 620, 34, 22, UIKit.White);

        bool anyProspect = cands.Any(c => c.card.prospect);
        if (anyProspect)
        {
            var band = UIKit.Node(page, "Band", 360, 425, 620, 30);
            CardWidget.Rainbow(band, 620, 30);
            UIKit.Text(band, "무지개 유망주 발견!", 22, UIKit.Ink);
        }

        for (int i = 0; i < cands.Count; i++)
        {
            var c = cands[i].card;
            CardWidget.Build(page, c, 150 + i * 210, 610, 180, 270, false, () =>
            {
                Object.Destroy(go);
                Manager.Recruit(c);
                Show((c.prospect ? "무지개 유망주 " : "") + c.name + " (" + c.RoleName + ") 영입!\n" +
                     (c.prospect ? "훈련하면 레전드까지 클 수 있어요" : "열심히 키워봐요"));
            });
        }
        UIKit.Label(page, "Hint", "카드를 누르면 영입", 360, 775, 620, 30, 20, UIKit.Dim);
        UIKit.Btn(page, "Skip", "아무도 안 데려가기", 360, 880, 360, 76, 26, () =>
        {
            Object.Destroy(go);
            app.ShowManager();
        });
    }

    // ===== 시즌 끝 =====
    static void BuildSeasonEnd(RectTransform page)
    {
        var app = GameApp.Instance;
        var m = Manager.M;
        int wins = m.seasonBest.Count > 0 ? m.seasonBest[m.seasonBest.Count - 1] : 0;
        bool champ = wins >= StoryData.Stages.Length;

        UIKit.Label(page, "Title", m.year + "년차 시즌 종료", 360, 220, 600, 60, 44, UIKit.Yellow);
        string result = champ ? "전국 우승!!" : StoryData.Stages[Mathf.Clamp(wins, 0, StoryData.Stages.Length - 1)].round + " 탈락";
        UIKit.Label(page, "Result", result, 360, 320, 600, 80, 60, champ ? UIKit.Yellow : UIKit.White);
        UIKit.Label(page, "Wins", "이번 대회 " + wins + "승", 360, 400, 600, 40, 28, UIKit.Dim);

        var seniors = m.cards.Where(c => c.schoolYear >= 3).Select(c => c.name).ToArray();
        UIKit.Box(page, "GradBox", 360, 610, 640, 260, UIKit.Panel, UIKit.Line);
        UIKit.Label(page, "GradTitle", "졸업하는 3학년 (" + seniors.Length + "명)", 360, 510, 600, 36, 26, UIKit.Yellow);
        UIKit.Label(page, "GradNames", seniors.Length == 0 ? "없음" : string.Join("  ", seniors), 360, 630, 600, 180, 24, UIKit.White,
                    TextAlignmentOptions.Center, false);

        string next = m.year >= Manager.Years ? "졸업식 후 감독 생활 마무리" : "졸업식 후 " + (m.year + 1) + "년차 시작";
        UIKit.Btn(page, "Graduate", "졸업식", 360, 850, 420, 96, 36, () =>
        {
            List<string> grads, fresh;
            Manager.Graduate(out grads, out fresh);
            UIKit.Popup(app.Root, "졸업식", "졸업: " + grads.Count + "명\n신입생: " + string.Join(", ", fresh.ToArray()), "확인", () => app.ShowManager());
        });
        UIKit.Label(page, "Next", next, 360, 920, 600, 32, 22, UIKit.Dim);
    }

    // ===== 엔딩 =====
    static void BuildEnding(RectTransform page)
    {
        var app = GameApp.Instance;
        UIKit.Label(page, "Title", "감독 생활 5년", 360, 220, 600, 60, 40, UIKit.White);
        UIKit.Label(page, "Rank", Manager.EndingTitle(), 360, 320, 640, 90, 64, UIKit.Yellow);
        UIKit.Box(page, "Box", 360, 520, 640, 220, UIKit.Panel, UIKit.Yellow);
        UIKit.Label(page, "Text", Manager.EndingText(), 360, 520, 600, 200, 26, UIKit.White, TextAlignmentOptions.Center, false);

        UIKit.Btn(page, "Tower", "무한의 탑 도전", 360, 760, 460, 90, 32, () => app.ShowTab(0));
        UIKit.Btn(page, "New", "새 감독 생활 시작", 360, 880, 460, 90, 32, () =>
        {
            UIKit.Popup(app.Root, "새로 시작", "지금 학교 선수단이 사라지고\n1년차부터 다시 시작해요. 괜찮아요?", "시작", () =>
            {
                Manager.NewGame();
                app.ShowManager();
            }, "취소", null);
        });
        UIKit.Btn(page, "Home", "홈으로", 360, 1000, 300, 80, 28, () => app.ShowTab(0));
    }
}
