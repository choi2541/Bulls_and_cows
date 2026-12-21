using TMPro;
using UnityEngine;

// 경기 결과 화면: 승패, 이닝별 점수표, 보상, 다음 행동
public static class ResultView
{
    public static GameObject Build(Transform root, MatchState s, ResultInfo info)
    {
        var page = UIKit.Page(root, "ResultView");
        UIKit.Background(page, UIKit.BG);
        UIKit.Fill(UIKit.Node(page, "Band", 360, 180, UIKit.W, 360), new Color32(36, 54, 96, 255));

        string title;
        Color color;
        if (info.win) { title = "승리!"; color = UIKit.Yellow; }
        else if (info.draw) { title = "무승부"; color = UIKit.White; }
        else { title = "패배..."; color = UIKit.Red; }

        UIKit.Label(page, "Title", title, 360, 110, 700, 150, 120, color);
        UIKit.Label(page, "Opponent", "vs " + MatchSetup.opponentName, 360, 230, 700, 50, 32, UIKit.White);
        UIKit.Label(page, "Score", "나  " + s.MyScore + "  :  " + s.AiScore + "  AI", 360, 300, 700, 70, 52, UIKit.White);

        // 이닝별 점수표
        int innings = s.Inning;
        UIKit.Box(page, "LineScore", 360, 500, 640, 200, UIKit.Panel, UIKit.Line);
        float left = 130f, right = 610f;
        float colW = (right - left) / (innings + 1);
        int[] mine = s.playerFirst ? s.awayRuns : s.homeRuns;
        int[] ai = s.playerFirst ? s.homeRuns : s.awayRuns;
        for (int i = 0; i <= innings; i++)
        {
            float x = left + colW * (i + 0.5f);
            bool total = i == innings;
            UIKit.Label(page, "H" + i, total ? "R" : (i + 1).ToString(), x, 440, colW, 40, 26, UIKit.Dim);
            UIKit.Label(page, "M" + i, total ? s.MyScore.ToString() : mine[i].ToString(), x, 500, colW, 50, 30,
                        total ? UIKit.Yellow : UIKit.White);
            UIKit.Label(page, "A" + i, total ? s.AiScore.ToString() : ai[i].ToString(), x, 560, colW, 50, 30,
                        total ? UIKit.Yellow : UIKit.White);
        }
        UIKit.Label(page, "MeRow", "나", 90, 500, 80, 50, 30, UIKit.White);
        UIKit.Label(page, "AiRow", "AI", 90, 560, 80, 50, 30, UIKit.White);

        // 보상
        UIKit.Box(page, "Reward", 360, 770, 640, 240, UIKit.Panel, UIKit.Yellow);
        UIKit.Label(page, "RewardTitle", "보상", 360, 685, 600, 44, 30, UIKit.Yellow);
        UIKit.Label(page, "Coins", "코인 +" + info.coins, 360, 745, 600, 60, 44, UIKit.White);
        UIKit.Label(page, "Note", info.note, 360, 805, 600, 40, 26, UIKit.Green);
        var d = SaveSystem.Data;
        UIKit.Label(page, "Total", "보유 코인 " + d.coins + "     전적 " + d.wins + "승 " + d.losses + "패 " + d.draws + "무",
                    360, 855, 600, 40, 22, UIKit.Dim, TextAlignmentOptions.Center, false);

        var app = GameApp.Instance;
        switch (MatchSetup.mode)
        {
            case MatchMode.Story:
                if (info.win)
                {
                    UIKit.Btn(page, "Next", "다음", 360, 1080, 320, 100, 36, () => app.AfterStoryWin(MatchSetup.stageIndex, info.storyComplete));
                }
                else
                {
                    UIKit.Btn(page, "Retry", "다시 도전", 200, 1080, 260, 96, 32, () => app.StartStoryMatch(MatchSetup.stageIndex, false));
                    UIKit.Btn(page, "Map", "대회 지도", 520, 1080, 260, 96, 32, () => app.ShowStoryMap());
                }
                break;

            case MatchMode.Manager:
                UIKit.Btn(page, "Office", info.seasonOver ? "시즌 결과 보기" : "감독실로", 360, 1080, 360, 100, 34, () => app.ShowManager());
                break;

            case MatchMode.Tower:
                if (info.win)
                    UIKit.Btn(page, "Next", "다음 층", 200, 1080, 260, 96, 32, () => app.StartTower(MatchSetup.towerFloor + 1));
                else
                    UIKit.Btn(page, "Retry", "다시 도전", 200, 1080, 260, 96, 32, () => app.StartTower(MatchSetup.towerFloor));
                UIKit.Btn(page, "Home", "홈으로", 520, 1080, 260, 96, 32, () => app.ShowTab(0));
                break;

            default:
                UIKit.Btn(page, "Retry", "다시 하기", 200, 1080, 260, 96, 32, () => app.ShowSelect());
                UIKit.Btn(page, "Home", "홈으로", 520, 1080, 260, 96, 32, () => app.ShowTab(0));
                break;
        }
        return page.gameObject;
    }
}
