using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 대화 화면: 화면을 누르면 다음 대사, 끝나면 onDone
public class DialogueView : MonoBehaviour
{
    Line[] lines;
    Action onDone;
    int index;
    TextMeshProUGUI speaker, body;
    GameObject nameBox;
    bool finished;

    public static GameObject Build(Transform root, Line[] lines, Action onDone)
    {
        var page = UIKit.Page(root, "DialogueView");
        page.gameObject.AddComponent<DialogueView>().Init(page, lines, onDone);
        return page.gameObject;
    }

    void Init(RectTransform page, Line[] lines, Action onDone)
    {
        this.lines = lines;
        this.onDone = onDone;

        // 배경: 하늘, 학교 건물, 운동장
        UIKit.Background(page, new Color32(120, 170, 220, 255));
        UIKit.Fill(UIKit.Node(page, "Ground", 360, 640, UIKit.W, 240), new Color32(170, 140, 110, 255));
        UIKit.Box(page, "School", 360, 320, 560, 400, new Color32(215, 205, 190, 255), UIKit.Ink);
        for (int c = 0; c < 4; c++)
            for (int r = 0; r < 2; r++)
                UIKit.Box(page, "Window", 170 + c * 127, 230 + r * 160, 96, 120, new Color32(150, 200, 240, 255), UIKit.Ink);
        UIKit.Label(page, "SchoolName", StoryData.MySchool, 360, 140, 300, 50, 34, UIKit.Ink);

        UIKit.Person(page, 250, 470, 12, new Color32(40, 90, 170, 255), new Color32(30, 30, 50, 255), new Color32(60, 40, 30, 255));
        UIKit.Person(page, 470, 470, 12, new Color32(240, 240, 240, 255), new Color32(200, 60, 60, 255), new Color32(120, 60, 30, 255));

        // 대사창
        UIKit.Box(page, "TextBox", 360, 960, 672, 340, UIKit.Panel, UIKit.Yellow, 6);
        var nb = UIKit.Node(page, "NameBox", 140, 780, 220, 50);
        UIKit.Fill(nb, UIKit.Yellow);
        nameBox = nb.gameObject;
        speaker = UIKit.Text(nb, "", 26, UIKit.Ink);
        body = UIKit.Label(page, "Body", "", 360, 960, 610, 280, 32, UIKit.White, TextAlignmentOptions.TopLeft, false);
        UIKit.Label(page, "Next", "누르면 다음", 600, 1105, 200, 30, 20, UIKit.Yellow);

        // 화면 아무 데나 누르면 다음
        var tap = UIKit.Page(page, "Tap");
        var img = UIKit.Fill(tap, new Color(0, 0, 0, 0), true);
        var btn = tap.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(Next);

        UIKit.Btn(page, "Skip", "건너뛰기", 600, 1210, 180, 64, 24, Finish);

        index = -1;
        Next();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Next();
    }

    void Next()
    {
        if (finished) return;
        index++;
        if (index >= lines.Length) { Finish(); return; }
        var l = lines[index];
        nameBox.SetActive(!string.IsNullOrEmpty(l.speaker));
        UIKit.SetText(speaker, l.speaker);
        UIKit.SetText(body, l.text);
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        if (onDone != null) onDone();
    }
}
