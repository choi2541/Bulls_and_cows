using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

// 뽑기 탭: 일반 팩 / 고급 팩, 한 장씩 뒤집히는 개봉 연출
public class GachaView : MonoBehaviour
{
    RectTransform page;
    TextMeshProUGUI coinText;

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "GachaView");
        page.gameObject.AddComponent<GachaView>().Init(page);
        return page.gameObject;
    }

    void Init(RectTransform p)
    {
        page = p;
        UIKit.Background(page, UIKit.BG);
        coinText = UIKit.TopBar(page, "뽑기");

        PackBox(270, "일반 팩", Balance.PackCost, Balance.PackOdds, "", false);
        PackBox(610, "고급 팩", Balance.PremiumPackCost, Balance.PremiumPackOdds, "주전 이상 1장 보장!", true);

        var d = SaveSystem.Data;
        UIKit.Label(page, "Owned", "보유 선수 " + d.cards.Count + "명\n같은 선수 같은 등급 카드가 모이면 합성할 수 있어요",
                    360, 880, 640, 80, 22, UIKit.Dim, TextAlignmentOptions.Center, false);
        UIKit.TabBar(page, 3);
    }

    void PackBox(float y, string title, int cost, float[] odds, string extra, bool premium)
    {
        Color border = premium ? Names.GradeColor(Grade.Legend) : UIKit.Line;
        UIKit.Box(page, title, 360, y, 640, 300, UIKit.Panel, border, premium ? 6 : 4);
        UIKit.Label(page, title + "T", title, 360, y - 110, 600, 50, 40, premium ? Names.GradeColor(Grade.Legend) : UIKit.White);
        UIKit.Label(page, title + "C", "카드 " + Balance.CardsPerPack + "장  /  " + cost + "코인", 360, y - 62, 600, 36, 26, UIKit.Yellow);

        string line1 = "", line2 = "";
        for (int i = 0; i < odds.Length; i++)
        {
            if (odds[i] <= 0) continue;
            string part = Names.GradeName((Grade)i) + " " + odds[i] + "%   ";
            if (i < 3) line1 += part; else line2 += part;
        }
        UIKit.Label(page, title + "O", line1.TrimEnd() + "\n" + line2.TrimEnd(), 360, y - 6, 600, 64, 22, UIKit.Dim,
                    TextAlignmentOptions.Center, false);
        if (extra != "") UIKit.Label(page, title + "E", extra, 360, y + 42, 600, 32, 22, UIKit.Green);

        var b = UIKit.Btn(page, title + "Buy", "뽑기!", 360, y + 98, 260, 70, 30, () => Buy(premium));
        if (SaveSystem.Data.coins < cost) UIKit.SetStyle(b, false, true);
    }

    void Buy(bool premium)
    {
        var d = SaveSystem.Data;
        int cost = premium ? Balance.PremiumPackCost : Balance.PackCost;
        if (d.coins < cost)
        {
            UIKit.Popup(GameApp.Instance.Root, "코인 부족", "코인이 " + cost + "개 필요해요\n스토리, 무한의 탑, 퀘스트로 모아보세요", "확인", null);
            return;
        }
        d.coins -= cost;
        var cards = CardFactory.OpenPack(premium);
        d.cards.AddRange(cards);
        Team.Validate(d);
        SaveSystem.Save();
        UIKit.SetText(coinText, d.coins.ToString());
        StartCoroutine(Reveal(cards, premium));
    }

    IEnumerator Reveal(List<PlayerCard> cards, bool premium)
    {
        var overlay = UIKit.Page(page, "Reveal");
        UIKit.Background(overlay, new Color(0, 0, 0, 0.85f), true);
        UIKit.Label(overlay, "Title", cards.Count + "장 획득!", 360, 160, 600, 60, 40, UIKit.Yellow);

        const float cw = 120f, ch = 190f, gap = 14f;
        float x0 = 360 - (5 * cw + 4 * gap) / 2f + cw / 2f;
        for (int i = 0; i < cards.Count; i++)
        {
            int r = i / 5, c = i % 5;
            CardWidget.Build(overlay, cards[i], x0 + c * (cw + gap), 330 + r * (ch + 40), cw, ch);
            yield return new WaitForSeconds(0.12f);
        }

        var best = cards.OrderByDescending(c => (int)c.CardGrade).First();
        if (best.CardGrade >= Grade.Starter)
        {
            Color col = Names.GradeColor(best.CardGrade);
            UIKit.Box(overlay, "Best", 360, 820, 600, 190, UIKit.Panel, col, 6);
            UIKit.Label(overlay, "BestT", Names.GradeName(best.CardGrade) + " 등장!", 360, 770, 560, 60, 44, col);
            UIKit.Label(overlay, "BestN", best.name + " (" + best.RoleName + ")  주 능력: " + Names.Ability(best.MainAbility), 360, 830, 560, 40, 26, UIKit.White);
            UIKit.Label(overlay, "BestS", "부 능력: " + SubText(best), 360, 875, 560, 36, 22, UIKit.Dim, TextAlignmentOptions.Center, false);
        }

        GameObject go = overlay.gameObject;
        int cost = premium ? Balance.PremiumPackCost : Balance.PackCost;
        var again = UIKit.Btn(overlay, "Again", "한 번 더", 200, 1010, 260, 90, 32, () =>
        {
            Destroy(go);
            Buy(premium);
        });
        if (SaveSystem.Data.coins < cost) UIKit.SetStyle(again, false, true);
        UIKit.Btn(overlay, "Close", "닫기", 520, 1010, 260, 90, 32, () => GameApp.Instance.ShowTab(3));
    }

    static string SubText(PlayerCard c)
    {
        var parts = new List<string>();
        for (int i = 0; i < 3; i++)
            if (i != c.MainIndex && c.abilities[i] != AbilityType.None)
                parts.Add(Names.Ability(c.abilities[i]) + " " + Names.GradeName(c.grades[i]));
        return string.Join(" / ", parts.ToArray());
    }
}
