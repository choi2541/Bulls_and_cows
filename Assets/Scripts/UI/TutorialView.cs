using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 튜토리얼: 감독님 설명을 들으며 직접 해본다
// 1) 규칙 설명 → 2) 직접 추리 (정답 맞힐 때까지) → 3) 야구로 바뀌는 규칙
// 4) 수비: 내 숫자를 숨기고 AI가 맞히는 걸 본다 → 5) 능력/상성 → 끝
public class TutorialView : MonoBehaviour
{
    const string Coach = "감독님";
    const string Answer = "3748";       // 튜토리얼 정답 (항상 같음)

    enum Step { Talk, Guess, Secret, Watch, Done }
    Step step;

    TextMeshProUGUI speakerText, bodyText, statusText, logText;
    readonly TextMeshProUGUI[] digitTexts = new TextMeshProUGUI[4];
    Button nextButton;
    RectTransform padPanel;

    readonly Queue<string> lines = new Queue<string>();
    Action afterTalk;
    string input = "";
    int tries;
    bool explainedSB, explainedZero;
    readonly List<string> log = new List<string>();
    PitcherTurn aiTurn;

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "TutorialView");
        page.gameObject.AddComponent<TutorialView>().Init(page);
        return page.gameObject;
    }

    void Init(RectTransform page)
    {
        UIKit.Background(page, UIKit.BG);
        UIKit.Label(page, "Title", "튜토리얼", 260, 60, 400, 50, 36, UIKit.Yellow, TextAlignmentOptions.Left, false);
        UIKit.Btn(page, "Skip", "건너뛰기", 620, 60, 150, 50, 22, Finish);

        // 감독님 말풍선
        UIKit.Box(page, "TalkBox", 360, 250, 672, 250, UIKit.Panel, UIKit.Yellow);
        UIKit.Person(page, 90, 160, 6, new Color32(40, 90, 170, 255), new Color32(30, 30, 50, 255), new Color32(120, 120, 120, 255));
        speakerText = UIKit.Label(page, "Speaker", Coach, 270, 152, 200, 36, 26, UIKit.Yellow, TextAlignmentOptions.Left, false);
        bodyText = UIKit.Label(page, "Body", "", 410, 290, 560, 170, 24, UIKit.White, TextAlignmentOptions.TopLeft, false);

        // 숫자 칸
        for (int i = 0; i < 4; i++)
        {
            float cx = 186 + i * 116;
            UIKit.Fill(UIKit.Node(page, "DigitBorder", cx, 470, 96, 110), UIKit.Line);
            UIKit.Fill(UIKit.Node(page, "DigitFace", cx, 470, 88, 102), UIKit.Panel);
            digitTexts[i] = UIKit.Label(page, "Digit" + i, "", cx, 470, 88, 102, 64, UIKit.White);
        }
        statusText = UIKit.Label(page, "Status", "", 360, 560, 660, 40, 24, UIKit.Yellow, TextAlignmentOptions.Center, false);

        // 기록
        UIKit.Box(page, "LogBox", 360, 690, 640, 190, UIKit.Panel, UIKit.Line);
        logText = UIKit.Label(page, "Log", "", 360, 690, 600, 170, 24, UIKit.White, TextAlignmentOptions.Top, false);

        // 숫자 패드
        padPanel = UIKit.Page(page, "Pad");
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "OK" };
        for (int i = 0; i < keys.Length; i++)
        {
            int r = i / 3, c = i % 3;
            string k = keys[i];
            UIKit.Btn(padPanel, "Key" + k, k, 210 + c * 150, 840 + r * 72, 130, 60, 28, () => OnKey(k));
        }

        nextButton = UIKit.Btn(page, "Next", "다음", 360, 1190, 300, 80, 32, NextLine);

        Talk(Intro, StartGuess);
    }

    // ===== 대사 =====

    static readonly string[] Intro =
    {
        "숫자야구 야구부에 온 걸 환영한다! 나는 감독이다.",
        "상대 투수는 4자리 숫자를 숨기고 있다. 숫자는 0~9, 같은 숫자는 안 쓴다.",
        "너는 그 숫자를 추리해서 친다. 숫자와 자리가 맞으면 스트라이크(S), 숫자만 맞으면 볼(B)이다.",
        "예를 들어 정답이 1234일 때 1325를 내면? 1은 자리까지 맞으니 1S, 3과 2는 숫자만 맞으니 2B. 그래서 1S 2B다.",
        "백 번 듣는 것보다 한 번 해보는 게 낫지. 직접 맞혀봐라!"
    };

    static readonly string[] BaseballRules =
    {
        "잘했다! 이제 이게 어떻게 야구가 되는지 알려주마.",
        "실제 경기에서는 한 타석에 5번까지 추리할 수 있다. 시간 제한도 있지.",
        "2S 이상 맞히면 공을 맞힌 거다. 3S는 장타, 4S는 홈런! 빨리 맞힐수록 멀리 날아간다.",
        "1S는 커트(파울), 볼만 나오면 볼, 아무것도 안 맞으면 스트라이크다.",
        "스트라이크 3개면 삼진, 5번 모두 볼이면 볼넷이다. 2S 3B 풀카운트면 운명의 룰렛을 돌린다!",
        "이번엔 수비다. 수비할 땐 네가 숫자를 숨기고, 상대 타자(AI)가 맞힌다."
    };

    static readonly string[] AbilityRulesTalk =
    {
        "AI가 2S 이상 맞히면 안타를 맞는 거다. 그러니까 추리하기 어려운 숫자를 골라야 한다.",
        "마지막으로 선수 능력이다. 타자는 컨택, 파워, 주루. 투수는 구속, 제구, 구위.",
        "능력은 가위바위보다. 파워와 구위는 보, 컨택과 제구는 바위, 주루와 구속은 가위.",
        "상성에서 지면 능력이 2단계 약해진다. 상대를 보고 라인업과 투수를 바꿔라!",
        "투수는 던질수록 지치고, 맞으면 멘탈이 흔들린다. 위험하면 투수 교체 버튼을 눌러라.",
        "이제 준비는 끝났다. 스토리 모드나 감독 모드에서 실전을 치러보자!"
    };

    void Talk(string[] text, Action then)
    {
        step = Step.Talk;
        lines.Clear();
        foreach (var l in text) lines.Enqueue(l);
        afterTalk = then;
        NextLine();
    }

    void Say(string s)
    {
        UIKit.SetText(bodyText, s);
    }

    void NextLine()
    {
        if (step != Step.Talk) return;
        if (lines.Count > 0)
        {
            Say(lines.Dequeue());
            Refresh();
            return;
        }
        var a = afterTalk;
        afterTalk = null;
        if (a != null) a();
        Refresh();
    }

    // ===== 2) 직접 추리 =====

    void StartGuess()
    {
        step = Step.Guess;
        input = "";
        log.Clear();
        Say("아무 4자리 숫자나 넣고 OK를 눌러봐라. (키보드로도 돼)");
        UIKit.SetText(statusText, "정답을 추리하세요");
    }

    void SubmitGuess()
    {
        if (input.Length < 4) { UIKit.SetText(statusText, UIKit.Colored("4자리를 입력하세요!", UIKit.Red)); return; }
        tries++;
        int s, b;
        Rules.CalcSB(input, Answer, out s, out b);
        log.Add(input + "   [" + s + "S " + b + "B]");
        string guess = input;
        input = "";

        if (s == 4)
        {
            UIKit.SetText(statusText, UIKit.Colored("4S! 홈런!!!", UIKit.Yellow));
            Talk(BaseballRules, StartSecret);
            return;
        }

        string msg;
        if (s == 0 && b == 0)
        {
            msg = explainedZero
                ? "0S 0B. 이 숫자들은 다 빼면 된다."
                : "0S 0B! 정답에 이 4개 숫자가 하나도 없다는 뜻이다. 이것도 아주 좋은 정보야!";
            explainedZero = true;
        }
        else if (!explainedSB)
        {
            msg = s + "S " + b + "B! 자리까지 맞은 숫자가 " + s + "개, 숫자만 맞은 게 " + b + "개라는 뜻이다.";
            explainedSB = true;
        }
        else msg = s + "S " + b + "B. 좋아, 범위를 좁혀가라!";

        if (tries == 3) msg += "\n힌트: 정답의 첫 자리는 3이다.";
        else if (tries == 5) msg += "\n힌트: 두 번째 자리는 7이다.";
        else if (tries == 7) msg += "\n힌트: 정답은 3 7 _ 8 이다. 남은 건 하나!";
        else if (tries >= 9) msg += "\n정답은 3748이다. 한번 넣어봐라!";
        Say(msg);
        UIKit.SetText(statusText, guess + "   " + s + "S " + b + "B");
    }

    // ===== 4) 수비 =====

    void StartSecret()
    {
        step = Step.Secret;
        input = "";
        log.Clear();
        var trainee = CardFactory.Trainee(false);
        aiTurn = new PitcherTurn(trainee, CardFactory.Trainee(true), 0.5f, false);
        Say("숨길 4자리 숫자를 정하고 OK를 눌러라. 같은 숫자는 안 된다.");
        UIKit.SetText(statusText, "내 비밀 숫자를 정하세요");
    }

    void SubmitSecret()
    {
        string err = aiTurn.TrySetSecret(input);
        if (err != null) { UIKit.SetText(statusText, UIKit.Colored(err, UIKit.Red)); return; }
        step = Step.Watch;
        Say("좋아. 이제 AI 타자가 어떻게 추리하는지 지켜봐라.");
        UIKit.SetText(statusText, "AI가 추리 중...");
        StartCoroutine(Watch());
    }

    IEnumerator Watch()
    {
        while (!aiTurn.Over && !aiTurn.AwaitingRoulette)
        {
            yield return new WaitForSeconds(1.2f);
            aiTurn.Step();
            log.Clear();
            log.AddRange(aiTurn.Log);
            Refresh();
        }
        if (aiTurn.AwaitingRoulette) aiTurn.FinishRoulette(UnityEngine.Random.Range(0, aiTurn.Wheel.Count));
        log.Clear();
        log.AddRange(aiTurn.Log);
        UIKit.SetText(statusText, UIKit.Colored(aiTurn.ResultText, aiTurn.Result == ResultKind.Out ? UIKit.Green : UIKit.Red));
        Refresh();
        yield return new WaitForSeconds(1.5f);
        Talk(AbilityRulesTalk, Finish);
    }

    // ===== 입력 =====

    void Update()
    {
        if (step == Step.Talk)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) NextLine();
            return;
        }
        for (int i = 0; i <= 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) OnKey(i.ToString());
        if (Input.GetKeyDown(KeyCode.Backspace)) OnKey("<");
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) OnKey("OK");
    }

    void OnKey(string k)
    {
        if (step != Step.Guess && step != Step.Secret) return;
        if (k == "<") { if (input.Length > 0) input = input.Substring(0, input.Length - 1); }
        else if (k == "OK")
        {
            if (step == Step.Guess) SubmitGuess();
            else SubmitSecret();
        }
        else if (input.Length < 4)
        {
            if (input.Contains(k)) { UIKit.SetText(statusText, UIKit.Colored("같은 숫자는 쓸 수 없어요!", UIKit.Red)); return; }
            input += k;
        }
        Refresh();
    }

    void Refresh()
    {
        string shown = step == Step.Watch ? aiTurn.Secret : input;
        for (int i = 0; i < 4; i++)
            UIKit.SetText(digitTexts[i], shown != null && i < shown.Length ? shown[i].ToString() : "");

        int from = Mathf.Max(0, log.Count - 5);
        UIKit.SetText(logText, string.Join("\n", log.GetRange(from, log.Count - from).ToArray()));

        bool typing = step == Step.Guess || step == Step.Secret;
        padPanel.gameObject.SetActive(typing);
        UIKit.SetVisible(nextButton, step == Step.Talk);
    }

    void Finish()
    {
        StopAllCoroutines();
        SaveSystem.Data.tutorialDone = true;
        SaveSystem.Save();
        GameApp.Instance.ShowTab(0);
    }
}
