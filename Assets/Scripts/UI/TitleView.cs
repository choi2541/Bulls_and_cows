using UnityEngine;

// 타이틀 화면
public static class TitleView
{
    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "TitleView");
        UIKit.Background(page, UIKit.BG);

        // 줄무늬 배경
        for (float y = 0; y < UIKit.H; y += 64)
            UIKit.Fill(UIKit.Node(page, "Stripe", 360, y + 16, UIKit.W, 32), new Color32(28, 41, 74, 255));

        // 아래쪽 야구장
        UIKit.Diamond(page, "Field", 360, 1300, 400, UIKit.Field);
        UIKit.Diamond(page, "Infield", 360, 1310, 230, UIKit.Dirt);

        // 야구공
        UIKit.Dot(page, "BallShadow", 370, 410, 240, UIKit.Shadow);
        UIKit.Dot(page, "BallBorder", 360, 400, 240, UIKit.Ink);
        UIKit.Dot(page, "Ball", 360, 400, 228, UIKit.White);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = -3; k <= 3; k++)
            {
                float y = 400 + k * 26;
                float x = 360 + side * (70 - Mathf.Abs(k) * 6);
                var st = UIKit.Node(page, "Stitch", x, y, 22, 6);
                st.localRotation = Quaternion.Euler(0, 0, side * -30f);
                UIKit.Fill(st, UIKit.Red);
            }
        }

        UIKit.Label(page, "Title", "숫자야구", 360, 620, 700, 140, 110, UIKit.Yellow);
        UIKit.Label(page, "Sub", "4자리 숫자를 추리해서 안타를 쳐라!", 360, 712, 700, 50, 30, UIKit.White,
                    TMPro.TextAlignmentOptions.Center, false);

        UIKit.Btn(page, "Start", "시작하기", 360, 860, 320, 96, 40, () =>
        {
            if (!SaveSystem.Data.tutorialDone) GameApp.Instance.ShowTutorial();   // 처음이면 튜토리얼부터
            else GameApp.Instance.ShowTab(0);
        });

        var d = SaveSystem.Data;
        UIKit.Label(page, "Record", "보유 코인 " + d.coins + "     전적 " + d.wins + "승 " + d.losses + "패 " + d.draws + "무",
                    360, 1236, 700, 40, 22, UIKit.Cream, TMPro.TextAlignmentOptions.Center, false);

        return page.gameObject;
    }
}
