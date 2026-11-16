using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 선수 탭: 보유 카드 목록 (누르면 상세 → 훈련/합성)
public static class CardsView
{
    static int role; // 0 전체, 1 타자, 2 투수
    static readonly CardFilter filter = new CardFilter();

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "CardsView");
        UIKit.Background(page, UIKit.BG);
        var all = SaveSystem.Data.cards;
        UIKit.TopBar(page, "선수 (" + all.Count + "명)");

        string[] names = { "전체", "타자", "투수" };
        for (int i = 0; i < 3; i++)
        {
            int r = i;
            var b = UIKit.Btn(page, "Role" + i, names[i], 140 + i * 220, 145, 200, 50, 24, () =>
            {
                role = r;
                GameApp.Instance.ShowTab(2);
            });
            UIKit.SetStyle(b, role == i);
        }

        var abilities = role == 1 ? CardFilter.BatterAbilities : (role == 2 ? CardFilter.PitcherAbilities : CardFilter.AllAbilities);
        filter.BuildBar(page, 205, abilities, false, () => GameApp.Instance.ShowTab(2));

        var cards = filter.Apply(all.Where(c => role == 0 || c.isPitcher == (role == 2)));
        if (cards.Count == 0)
        {
            UIKit.Label(page, "None", "조건에 맞는 선수가 없어요", 360, 600, 640, 40, 24, UIKit.Dim);
            UIKit.TabBar(page, 2);
            return page.gameObject;
        }

        const float cw = 150f, ch = 220f, stepX = 164f, stepY = 236f;
        int rows = (cards.Count + 3) / 4;
        var content = UIKit.Scroll(page, "Grid", 350, 695, 660, 900, rows * stepY + 20);
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            int r = i / 4, col = i % 4;
            float cx = 114 + col * stepX, cy = 124 + r * stepY;
            CardWidget.Build(content, c, cx, cy, cw, ch, false, () => GameApp.Instance.ShowCardDetail(c));
            if (Team.InEntry(c.id))
            {
                var tag = UIKit.Node(content, "Entry", cx + cw / 2f - 26, cy - ch / 2f - 4, 48, 26);
                UIKit.Fill(tag, UIKit.Yellow);
                UIKit.Text(tag, "출전", 16, UIKit.Ink);
            }
        }

        UIKit.TabBar(page, 2);
        return page.gameObject;
    }
}
