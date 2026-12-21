using TMPro;
using UnityEngine;

// 홈 화면: 스토리 / 무한의 탑 / 연습 경기 / 일일 퀘스트
public static class HomeView
{
    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "HomeView");
        UIKit.Background(page, UIKit.BG);
        UIKit.TopBar(page, StoryData.MySchool + " 야구부");
        var d = SaveSystem.Data;

        // 운동장 + 두 주인공
        UIKit.Box(page, "Field", 360, 290, 672, 300, UIKit.Field, UIKit.Line);
        for (int i = 0; i < 14; i += 2)
            UIKit.Fill(UIKit.Node(page, "Stripe", 52 + i * 48, 290, 48, 292), UIKit.Field2);
        UIKit.Diamond(page, "Dirt", 360, 440, 120, UIKit.Dirt);
        UIKit.Fill(UIKit.Node(page, "FieldCover", 360, 502, UIKit.W, 120), UIKit.BG); // 운동장 밖으로 나간 흙 가리기
        UIKit.Person(page, 300, 250, 9, new Color32(40, 90, 170, 255), new Color32(30, 30, 50, 255), new Color32(60, 40, 30, 255));
        UIKit.Person(page, 430, 250, 9, new Color32(40, 90, 170, 255), new Color32(200, 60, 60, 255), new Color32(120, 60, 30, 255));
        string talk = d.storyCleared >= StoryData.Stages.Length ? "\"우승팀다운 모습을 보여주자!\"" : "\"목표는 전국 우승!\"";
        var app = GameApp.Instance;
        if (d.match != null && d.match.active)
        {
            // 저장된 경기가 있으면 대사 대신 이어하기 버튼
            var rb = UIKit.Btn(page, "Resume", "이어하기   " + d.match.Summary(), 360, 182, 640, 64, 24, () => app.ResumeMatch());
            UIKit.SetStyle(rb, true);
        }
        else UIKit.Label(page, "Talk", talk, 360, 180, 640, 40, 26, UIKit.White);

        // 스토리
        UIKit.Btn(page, "Story", "스토리 모드", 205, 520, 250, 84, 30, () => app.StartStory());
        UIKit.Btn(page, "Manager", "감독 모드", 515, 520, 250, 84, 30, () => app.ShowManager());
        var mg = d.manager;
        string mgSub = !mg.active ? "5년 동안 팀 키우기" : (mg.finished ? "5년 완료! " + Manager.EndingTitle() : mg.year + "년차  우승 " + mg.titles + "번");
        UIKit.Label(page, "ManagerSub", mgSub, 515, 584, 300, 32, 20, UIKit.Yellow, TextAlignmentOptions.Center, false);
        string storySub;
        if (!d.prologueSeen) storySub = "프롤로그부터 시작!";
        else if (d.storyCleared >= StoryData.Stages.Length) storySub = "우승 완료! 다시 도전할 수 있어요";
        else
        {
            var st = StoryData.Stages[d.storyCleared];
            storySub = "다음: " + st.round + "  vs " + st.school;
        }
        UIKit.Label(page, "StorySub", storySub, 205, 584, 300, 32, 20, UIKit.Yellow, TextAlignmentOptions.Center, false);

        // 무한의 탑
        UIKit.Btn(page, "Tower", "무한의 탑", 205, 660, 250, 84, 30, () => AskTower(d.towerFloor));
        UIKit.Label(page, "TowerSub", d.towerFloor + "층 도전  (최고 " + d.towerBest + "층)", 205, 724, 300, 32, 20, UIKit.Dim,
                    TextAlignmentOptions.Center, false);

        // 연습 경기
        UIKit.Btn(page, "Practice", "연습 경기", 515, 660, 250, 84, 30, () => app.ShowSelect());
        UIKit.Label(page, "PracticeSub", "능력을 골라서 체험", 515, 724, 300, 32, 20, UIKit.Dim,
                    TextAlignmentOptions.Center, false);

        // 일일 퀘스트
        QuestSystem.Refresh();
        UIKit.Box(page, "Quest", 360, 920, 640, 300, UIKit.Panel, UIKit.Line);
        UIKit.Label(page, "QuestTitle", "일일 퀘스트", 360, 800, 600, 40, 28, UIKit.Yellow);
        for (int i = 0; i < 3; i++)
        {
            int q = i;
            float y = 860 + i * 76;
            int prog = d.questProgress[i];
            UIKit.Label(page, "Q" + i, QuestSystem.Titles[i] + "   " + prog + "/" + QuestSystem.Goals[i], 230, y, 360, 40, 24,
                        UIKit.White, TextAlignmentOptions.Left, false);
            string label = d.questClaimed[i] ? "완료" : "받기 +" + QuestSystem.Rewards[i];
            var b = UIKit.Btn(page, "Claim" + i, label, 560, y, 170, 56, 22, () =>
            {
                QuestSystem.Claim(q);
                app.ShowTab(0);
            });
            UIKit.SetStyle(b, QuestSystem.CanClaim(i), !QuestSystem.CanClaim(i));
        }

        UIKit.TabBar(page, 0);
        return page.gameObject;
    }

    static void AskTower(int floor)
    {
        var s = StoryData.TowerFloor(floor);
        string msg = "상대 등급: " + Names.GradeName(s.minGrade) + " ~ " + Names.GradeName(s.maxGrade) +
                     "\nAI 실력: " + Mathf.RoundToInt(s.smartness * 100) + "점" +
                     "\n\n이기면 코인 +" + Balance.TowerCoins + " (5층마다 +" + Balance.TowerMilestoneCoins + ")";
        UIKit.Popup(GameApp.Instance.Root, "무한의 탑 " + floor + "층", msg, "도전!", () => GameApp.Instance.StartTower(floor), "취소", null);
    }
}
