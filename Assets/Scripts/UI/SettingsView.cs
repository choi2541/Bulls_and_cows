using TMPro;
using UnityEngine;

// 설정 탭
public static class SettingsView
{
    public const string Version = "v0.6 프로토타입";

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "SettingsView");
        UIKit.Background(page, UIKit.BG);
        UIKit.TopBar(page, "설정");
        var d = SaveSystem.Data;
        var app = GameApp.Instance;

        var t = UIKit.Btn(page, "Matchup", "타석 상성 화면: " + (d.showMatchup ? "켜짐" : "꺼짐"), 360, 175, 520, 70, 26, () =>
        {
            d.showMatchup = !d.showMatchup;
            SaveSystem.Save();
            app.ShowTab(4);
        });
        UIKit.SetStyle(t, d.showMatchup);

        UIKit.Btn(page, "Prologue", "프롤로그 다시 보기", 360, 260, 520, 70, 26,
                  () => app.ShowDialogue(StoryData.Prologue, () => app.ShowTab(4)));

        UIKit.Btn(page, "Title", "타이틀 화면으로", 360, 345, 520, 70, 26, () => app.ShowTitle());

        UIKit.Btn(page, "Reset", "데이터 초기화", 360, 430, 520, 70, 26, () =>
        {
            UIKit.Popup(app.Root, "데이터 초기화", "코인, 선수, 스토리 진행이 전부 사라져요.\n(저장 슬롯은 그대로 남아요)\n정말 초기화할까요?", "초기화", () =>
            {
                SaveSystem.ResetAll();
                app.ShowTitle();
            }, "취소", null);
        });

        // ===== 저장 슬롯 =====
        UIKit.Label(page, "SlotTitle", "저장 슬롯  (게임 진행은 항상 자동 저장돼요)", 360, 518, 660, 36, 22, UIKit.Yellow);
        SlotRow(page, SaveSystem.AutoSlot, 578);
        for (int i = 0; i < SaveSystem.SlotCount; i++) SlotRow(page, i, 668 + i * 90);

        // ===== 기록 =====
        UIKit.Box(page, "Info", 360, 1025, 640, 210, UIKit.Panel, UIKit.Line);
        string info =
            "전적  " + d.wins + "승 " + d.losses + "패 " + d.draws + "무\n" +
            "스토리  " + d.storyCleared + " / " + StoryData.Stages.Length + " 경기 클리어\n" +
            "무한의 탑  최고 " + d.towerBest + "층\n" +
            "보유 선수  " + d.cards.Count + "명     코인  " + d.coins + "\n" +
            "숫자야구 " + Version;
        UIKit.Label(page, "InfoText", info, 360, 1025, 600, 196, 23, UIKit.White, TextAlignmentOptions.Center, false);

        UIKit.TabBar(page, 4);
        return page.gameObject;
    }

    static void SlotRow(Transform page, int i, float y)
    {
        var app = GameApp.Instance;
        var slot = SaveSystem.PeekSlot(i);
        bool auto = i == SaveSystem.AutoSlot;
        string name = auto ? "자동 저장" : "슬롯 " + (i + 1);

        UIKit.Box(page, "Slot" + i, 360, y, 660, 80, UIKit.Panel, slot != null ? (auto ? UIKit.Green : UIKit.Line) : UIKit.Ink);
        string text = slot == null
            ? name + "   비어 있음" + (auto ? " (경기가 끝나면 생겨요)" : "")
            : name + "   " + slot.savedAt + "\n코인 " + slot.coins + "  선수 " + slot.cards.Count + "명  스토리 " +
              slot.storyCleared + "/" + StoryData.Stages.Length + "  탑 " + slot.towerBest + "층";
        UIKit.Label(page, "SlotText" + i, text, 220, y, 380, 80, 20, slot != null ? UIKit.White : UIKit.Dim,
                    TextAlignmentOptions.Left, false);

        if (auto)
            UIKit.Label(page, "AutoInfo", "경기 끝, 게임 끌 때", 495, y, 120, 60, 16, UIKit.Dim, TextAlignmentOptions.Center, false);
        else UIKit.Btn(page, "SlotSave" + i, "저장", 495, y, 110, 56, 22, () =>
        {
            if (slot == null) DoSave(i);
            else UIKit.Popup(app.Root, "슬롯 " + (i + 1) + " 덮어쓰기", "이미 저장된 내용이 있어요.\n지금 진행으로 덮어쓸까요?", "덮어쓰기",
                             () => DoSave(i), "취소", null);
        });

        var load = UIKit.Btn(page, "SlotLoad" + i, "불러오기", 620, y, 120, 56, 22, () =>
        {
            UIKit.Popup(app.Root, name + " 불러오기", "지금 진행이 " + name + " 내용으로 바뀌어요.\n(지금 진행은 저장해 두지 않으면 사라져요)\n불러올까요?",
                        "불러오기", () =>
                        {
                            bool ok = SaveSystem.LoadSlot(i);
                            QuestSystem.Refresh();
                            UIKit.Popup(app.Root, ok ? "불러오기 완료" : "불러오기 실패",
                                        ok ? name + "에서 불러왔어요" : "슬롯 파일을 읽을 수 없어요", "확인", () => app.ShowTab(4));
                        }, "취소", null);
        });
        if (slot == null) UIKit.SetStyle(load, false, true);
    }

    static void DoSave(int i)
    {
        bool ok = SaveSystem.SaveSlot(i);
        UIKit.Popup(GameApp.Instance.Root, ok ? "저장 완료" : "저장 실패",
                    ok ? "슬롯 " + (i + 1) + "에 저장했어요" : "파일을 저장할 수 없어요", "확인", () => GameApp.Instance.ShowTab(4));
    }
}
