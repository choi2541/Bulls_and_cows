using System.Linq;
using TMPro;
using UnityEngine;

// 선수 상세: 능력치, 훈련, 합성
public static class CardDetailView
{
    public static GameObject Build(Transform root, PlayerCard c)
    {
        var page = UIKit.Page(root, "CardDetailView");
        UIKit.Background(page, UIKit.BG);
        UIKit.TopBar(page, "선수 정보");
        var d = SaveSystem.Data;

        CardWidget.Build(page, c, 360, 355, 280, 410);

        // 능력 3개 (+ 듀얼)
        int main = c.MainIndex;
        for (int i = 0; i < 3; i++)
        {
            if (c.abilities[i] == AbilityType.None) continue;
            float y = 620 + i * 66;
            AbilityRow(page, c, i, y, i == main);
        }
        if (c.dual)
        {
            UIKit.Label(page, "Dual", "듀얼: " + Names.Ability(c.dualAbility) + "도 레전드로 발동", 360, 818, 640, 36, 24,
                        Names.GradeColor(Grade.Legend));
        }

        // 주 능력 설명
        var box = UIKit.Box(page, "ExplainBox", 360, 915, 640, 120, UIKit.Panel, UIKit.Line);
        string explain = c.MainAbility == AbilityType.None
            ? "능력 없는 연습생이에요. 뽑기로 더 좋은 선수를 모아 교체해요."
            : Names.Ability(c.MainAbility) + " " + Names.GradeName(c.MainGrade) + ": " + AbilityRules.Explain(c.MainAbility, c.MainGrade);
        UIKit.Text(UIKit.Local(box, "Explain", 0, 0, 600, 108), explain, 21, UIKit.White, TextAlignmentOptions.Center, false);

        string entry = EntryText(c);
        UIKit.Label(page, "Info", "훈련 " + c.TrainedTotal + "/" + Balance.MaxTrainTotal + " 사용     " + entry, 360, 1005, 640, 36, 22,
                    UIKit.Dim, TextAlignmentOptions.Center, false);

        UIKit.Btn(page, "Fuse", "합성", 200, 1100, 260, 90, 32, () => OpenFusion(c));
        UIKit.Btn(page, "Back", "목록으로", 520, 1100, 260, 90, 32, () => GameApp.Instance.ShowTab(2));
        return page.gameObject;
    }

    static string EntryText(PlayerCard c)
    {
        var d = SaveSystem.Data;
        int i = d.lineup.IndexOf(c.id);
        if (i >= 0) return "엔트리: " + (i + 1) + "번 타자";
        i = d.bench.IndexOf(c.id);
        if (i >= 0) return "엔트리: 후보";
        i = d.pitchers.IndexOf(c.id);
        if (i >= 0) return "엔트리: " + Team.PitcherRoles[i] + " 투수";
        return "엔트리: 없음";
    }

    static void AbilityRow(Transform page, PlayerCard c, int i, float y, bool isMain)
    {
        Grade g = c.grades[i];
        Color col = Names.GradeColor(g);
        UIKit.Label(page, "AbName" + i, Names.Ability(c.abilities[i]) + (isMain ? "*" : ""), 80, y, 110, 40, 26,
                    isMain ? UIKit.Yellow : UIKit.White);
        for (int k = 0; k < 5; k++)
        {
            float x = 165 + k * 56;
            UIKit.Fill(UIKit.Node(page, "BarBorder", x, y, 48, 30), UIKit.Ink);
            UIKit.Fill(UIKit.Node(page, "Bar", x, y, 42, 24), k <= (int)g ? col : UIKit.LightOff);
        }
        UIKit.Label(page, "AbGrade" + i, Names.GradeName(g), 470, y, 90, 36, 22, col);

        string block = CardOps.TrainBlock(c, i, SaveSystem.Data.coins);
        var b = UIKit.Btn(page, "Train" + i, "훈련 " + Balance.TrainCost + "C", 610, y, 150, 52, 22, () => DoTrain(c, i));
        if (block != null) UIKit.SetStyle(b, false, true);
    }

    static void DoTrain(PlayerCard c, int i)
    {
        var d = SaveSystem.Data;
        string block = CardOps.TrainBlock(c, i, d.coins);
        if (block != null)
        {
            UIKit.Popup(GameApp.Instance.Root, "훈련 불가", block, "확인", null);
            return;
        }
        d.coins -= Balance.TrainCost;
        string msg = CardOps.Train(c, i);
        SaveSystem.Save();
        UIKit.Popup(GameApp.Instance.Root, "훈련 완료!", msg, "확인", () => GameApp.Instance.ShowCardDetail(c));
    }

    // ===== 합성 =====

    static void OpenFusion(PlayerCard c)
    {
        var app = GameApp.Instance;
        var mats = SaveSystem.Data.cards.Where(m => CardOps.FuseBlock(c, m) == null).ToList();
        if (mats.Count == 0)
        {
            string why = CardOps.FuseBlock(c, c);
            if (c.CardGrade == Grade.Legend && c.dual) why = "이미 듀얼 레전드예요";
            else why = "같은 선수(" + c.name + ", " + c.RoleName + ")의 " + Names.GradeName(c.CardGrade) + " 카드가 하나 더 필요해요" +
                       (c.CardGrade == Grade.Legend ? "\n(레전드는 주 능력이 달라야 해요)" : "");
            UIKit.Popup(app.Root, "합성 재료 없음", why, "확인", null);
            return;
        }

        var page = UIKit.Page(app.Root, "FusionPicker");
        UIKit.Background(page, new Color(0, 0, 0, 0.8f), true);
        UIKit.Box(page, "Box", 360, 640, 660, 760, UIKit.Panel, UIKit.Yellow, 6);
        UIKit.Label(page, "Title", "합성 재료 고르기", 360, 300, 600, 50, 36, UIKit.Yellow);
        string odds = c.CardGrade == Grade.Legend
            ? "성공 " + (Balance.FusionGreat + Balance.FusionSuccess) + "%: 듀얼 레전드 / 실패 " + Balance.FusionFail + "% / 하락 나머지"
            : "대성공 " + Balance.FusionGreat + "% / 성공 " + Balance.FusionSuccess + "% / 실패 " + Balance.FusionFail + "% / 하락 나머지";
        UIKit.Label(page, "Odds", odds + "\n재료 카드는 결과와 상관없이 사라져요", 360, 365, 620, 70, 21, UIKit.White,
                    TextAlignmentOptions.Center, false);

        var content = UIKit.Scroll(page, "List", 360, 640, 620, 440, mats.Count * 56 + 8);
        GameObject go = page.gameObject;
        for (int i = 0; i < mats.Count; i++)
        {
            var m = mats[i];
            CardWidget.Row(content, Team.InEntry(m.id) ? "출전" : "", m, 360, 30 + i * 56, 600, 50, false, () =>
            {
                Object.Destroy(go);
                DoFuse(c, m);
            });
        }
        UIKit.Btn(page, "Close", "취소", 360, 940, 240, 76, 28, () => Object.Destroy(go));
    }

    static void DoFuse(PlayerCard c, PlayerCard material)
    {
        var outcome = CardOps.RollOutcome();
        string msg = CardOps.Fuse(c, material, outcome);
        Team.Remove(material);
        SaveSystem.Save();
        string title = outcome == FusionOutcome.Great ? "대성공!!" :
                       outcome == FusionOutcome.Success ? "성공!" :
                       outcome == FusionOutcome.Fail ? "실패..." : "하락...";
        UIKit.Popup(GameApp.Instance.Root, title, msg, "확인", () => GameApp.Instance.ShowCardDetail(c));
    }
}
