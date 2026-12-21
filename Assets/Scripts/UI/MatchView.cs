using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 경기 화면: 공격(내가 타자) / 수비(내가 투수) / 공수교대 / 운명의 룰렛
// 규칙 계산은 MatchState, BatterTurn, PitcherTurn이 하고, 여기서는 화면과 흐름만 담당한다.
public class MatchView : MonoBehaviour
{
    enum Phase { Busy, Batting, PitchInput }

    MatchState state;
    BatterTurn bat;
    PitcherTurn pit;
    Phase phase = Phase.Busy;
    string input = "";
    int myIdx, aiIdx, myHits;                                                   // 타순, 내 안타 수
    readonly Dictionary<string, int> controlUsed = new Dictionary<string, int>(); // 제구 투수별 같은 숫자 쓴 횟수
    Button buntButton;
    RectTransform matchupOverlay;
    bool skipWait;

    // 투수 컨디션 / 교체
    int myPitcherIdx, aiPitcherIdx;
    readonly Dictionary<string, PitcherCondition> cond = new Dictionary<string, PitcherCondition>();
    TextMeshProUGUI condText;
    Button changePitcherButton;

    // 일시 정지
    RectTransform pauseOverlay;
    Button matchupToggle;
    bool paused;

    // 공통
    TextMeshProUGUI inningText, scoreText, matchupText;
    readonly Image[] baseImgs = new Image[3];
    readonly Image[] ballDots = new Image[Balance.WalkBalls - 1];
    readonly Image[] strikeDots = new Image[2];
    readonly Image[] outDots = new Image[2];
    Button padButton, clearButton, okButton;
    RectTransform padPanel;

    // 공격
    RectTransform batPanel;
    TextMeshProUGUI timerText, hintText, batLog, batStatus;
    DigitRow batDigits;

    // 수비
    RectTransform pitPanel;
    TextMeshProUGUI pitStatus, pitLog, pitCount;
    DigitRow pitDigits;

    // 공수교대 / 시작 화면
    RectTransform changeOverlay;
    TextMeshProUGUI changeTop, changeMain, changeSub;

    // 룰렛
    RectTransform rouletteOverlay, wheel;
    TextMeshProUGUI rouletteNotes, rouletteResult;

    class DigitRow
    {
        public TextMeshProUGUI[] texts = new TextMeshProUGUI[4];
        public Image[] faces = new Image[4];
        public GameObject[] cursors = new GameObject[4];
    }

    public static GameObject Build(Transform root)
    {
        var page = UIKit.Page(root, "MatchView");
        page.gameObject.AddComponent<MatchView>().Init(page);
        return page.gameObject;
    }

    // =========================================================
    // 화면 만들기
    // =========================================================

    void Init(RectTransform page)
    {
        UIKit.Background(page, UIKit.BG);
        BuildScoreboard(page);
        BuildField(page);
        BuildCount(page);
        BuildBatPanel(page);
        BuildPitchPanel(page);
        BuildButtons(page);
        BuildPad(page);
        BuildChangeOverlay(page);
        BuildMatchupOverlay(page);
        BuildRouletteOverlay(page);
        BuildPauseOverlay(page);   // 맨 마지막에 만들어야 다른 화면보다 위에 뜬다

        BuildPitcherInfo(page);
        foreach (var pc in MatchSetup.myPitchers)
        {
            var c0 = Cond(pc);
            c0.stamina = MatchSetup.MyStartStamina;
            c0.mental = MatchSetup.MyStartMental;
        }
        foreach (var pc in MatchSetup.aiPitchers) Cond(pc);

        var r = MatchSetup.resume;
        MatchSetup.resume = null;
        if (r != null && r.active)
        {
            // 이어하기: 저장된 타석부터 다시
            state = MatchState.Restore(r);
            myIdx = r.myIdx;
            aiIdx = r.aiIdx;
            myHits = r.myHits;
            for (int i = 0; i < r.controlIds.Count && i < r.controlCounts.Count; i++) controlUsed[r.controlIds[i]] = r.controlCounts[i];
            myPitcherIdx = Mathf.Clamp(r.myPitcherIdx, 0, MatchSetup.myPitchers.Count - 1);
            aiPitcherIdx = Mathf.Clamp(r.aiPitcherIdx, 0, MatchSetup.aiPitchers.Count - 1);
            if (r.conditions != null) foreach (var c in r.conditions) if (c != null && c.id != null) cond[c.id] = c;
            StartCoroutine(ResumeBall());
        }
        else
        {
            state = new MatchState(MatchSetup.playerAttacksFirst);
            StartCoroutine(PlayBall());
        }
    }

    void BuildScoreboard(RectTransform page)
    {
        UIKit.Box(page, "Scoreboard", 360, 110, 672, 172, UIKit.Panel, UIKit.Line);
        inningText = UIKit.Label(page, "Inning", "", 330, 58, 440, 40, 28, UIKit.Dim);
        UIKit.Btn(page, "Pause", "일시정지", 628, 58, 116, 46, 20, TogglePause);
        scoreText = UIKit.Label(page, "Score", "", 360, 110, 640, 64, 52, UIKit.Yellow);
        matchupText = UIKit.Label(page, "Matchup", "", 360, 164, 660, 36, 24, UIKit.White,
                                  TextAlignmentOptions.Center, false);
    }

    void BuildField(RectTransform page)
    {
        UIKit.Box(page, "FieldBox", 360, 388, 672, 344, UIKit.Field, UIKit.Line);
        for (int i = 0; i < 14; i += 2)
            UIKit.Fill(UIKit.Node(page, "Stripe", 52 + i * 48, 388, 48, 336), UIKit.Field2);

        UIKit.Diamond(page, "Infield", 360, 395, 135, UIKit.Dirt);
        UIKit.Diamond(page, "Grass", 360, 395, 95, UIKit.Field);
        UIKit.Dot(page, "Mound", 360, 395, 40, UIKit.Dirt);

        float[,] pos = { { 495, 395 }, { 360, 260 }, { 225, 395 } };
        string[] names = { "1루", "2루", "3루" };
        float[,] labelPos = { { 553, 395 }, { 360, 222 }, { 167, 395 } };
        for (int i = 0; i < 3; i++)
        {
            UIKit.Diamond(page, "BaseBorder", pos[i, 0], pos[i, 1], 22, UIKit.Ink);
            baseImgs[i] = UIKit.Diamond(page, "Base" + (i + 1), pos[i, 0], pos[i, 1], 18, UIKit.White);
            UIKit.Label(page, names[i], names[i], labelPos[i, 0], labelPos[i, 1], 80, 36, 22, UIKit.White);
        }
        UIKit.Diamond(page, "HomeBorder", 360, 530, 22, UIKit.Ink);
        UIKit.Diamond(page, "Home", 360, 530, 18, UIKit.White);
    }

    void BuildCount(RectTransform page)
    {
        UIKit.Box(page, "CountBox", 360, 600, 480, 68, UIKit.Panel, UIKit.Line);
        MakeLights(page, "B", 160, ballDots);
        MakeLights(page, "S", 342, strikeDots);
        MakeLights(page, "O", 490, outDots);
    }

    void MakeLights(RectTransform page, string label, float x, Image[] dots)
    {
        UIKit.Label(page, label, label, x, 600, 40, 40, 30, UIKit.White);
        for (int i = 0; i < dots.Length; i++)
        {
            float cx = x + 40 + i * 34;
            UIKit.Dot(page, label + "Ring", cx, 600, 28, UIKit.Ink);
            dots[i] = UIKit.Dot(page, label + i, cx, 600, 24, UIKit.LightOff);
        }
    }

    DigitRow MakeDigits(RectTransform parent, float cy)
    {
        var row = new DigitRow();
        for (int i = 0; i < 4; i++)
        {
            float cx = 186 + i * 116;
            UIKit.Fill(UIKit.Node(parent, "DigitShadow", cx + 6, cy + 6, 96, 110), UIKit.Shadow);
            UIKit.Fill(UIKit.Node(parent, "DigitBorder", cx, cy, 96, 110), UIKit.Line);
            row.faces[i] = UIKit.Fill(UIKit.Node(parent, "DigitFace", cx, cy, 88, 102), UIKit.Panel);
            row.texts[i] = UIKit.Label(parent, "Digit" + i, "", cx, cy, 88, 102, 64, UIKit.White);
            var cur = UIKit.Node(parent, "Cursor" + i, cx, cy + 36, 36, 6);
            UIKit.Fill(cur, UIKit.Yellow);
            row.cursors[i] = cur.gameObject;
        }
        return row;
    }

    void BuildBatPanel(RectTransform page)
    {
        batPanel = UIKit.Page(page, "BatPanel");
        timerText = UIKit.Label(batPanel, "Timer", "", 360, 680, 300, 70, 56, UIKit.Yellow);
        buntButton = UIKit.Btn(batPanel, "Bunt", "번트", 610, 680, 140, 60, 26, OnBunt);
        batDigits = MakeDigits(batPanel, 779);
        hintText = UIKit.Label(batPanel, "Hint", "", 360, 868, 680, 40, 28, UIKit.Green);
        var box = UIKit.Box(batPanel, "LogBox", 360, 1011, 640, 218, UIKit.Panel, UIKit.Line);
        batLog = UIKit.Text(UIKit.Local(box, "Log", 0, 20, 600, 160), "", 24, UIKit.White,
                            TextAlignmentOptions.Top, false);
        batStatus = UIKit.Text(UIKit.Local(box, "Status", 0, -84, 600, 36), "", 24, UIKit.Dim,
                               TextAlignmentOptions.Center, true);
    }

    void BuildPitchPanel(RectTransform page)
    {
        pitPanel = UIKit.Page(page, "PitchPanel");
        UIKit.Label(pitPanel, "SecretLabel", "내 비밀 숫자", 360, 680, 400, 44, 30, UIKit.White);
        pitDigits = MakeDigits(pitPanel, 767);
        pitStatus = UIKit.Label(pitPanel, "Status", "", 360, 862, 680, 44, 28, UIKit.Yellow);
        var box = UIKit.Box(pitPanel, "LogBox", 360, 1008, 640, 224, UIKit.Panel, UIKit.Line);
        pitLog = UIKit.Text(UIKit.Local(box, "Log", 0, 18, 600, 170), "", 24, UIKit.White,
                            TextAlignmentOptions.Top, false);
        pitCount = UIKit.Text(UIKit.Local(box, "Count", 0, -88, 600, 32), "", 22, UIKit.Dim,
                              TextAlignmentOptions.Center, false);
    }

    void BuildButtons(RectTransform page)
    {
        padButton = UIKit.Btn(page, "PadBtn", "넘버패드", 170, 1196, 180, 72, 26,
                              () => padPanel.gameObject.SetActive(!padPanel.gameObject.activeSelf));
        clearButton = UIKit.Btn(page, "ClearBtn", "지우기", 360, 1196, 160, 72, 26, () => { input = ""; RefreshAll(); });
        okButton = UIKit.Btn(page, "OkBtn", "확인", 550, 1196, 160, 72, 26, OnConfirm);
    }

    void BuildPad(RectTransform page)
    {
        padPanel = UIKit.Page(page, "NumberPad");
        UIKit.Box(padPanel, "PadBox", 360, 1010, 520, 268, UIKit.Panel, UIKit.Yellow);
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "OK" };
        for (int i = 0; i < keys.Length; i++)
        {
            int r = i / 3, c = i % 3;
            string k = keys[i];
            UIKit.Btn(padPanel, "Key" + k, k, 210 + c * 150, 922 + r * 60, 130, 48, 28, () => OnKey(k));
        }
        padPanel.gameObject.SetActive(false);
    }

    void BuildChangeOverlay(RectTransform page)
    {
        changeOverlay = UIKit.Page(page, "ChangeOverlay");
        UIKit.Background(changeOverlay, new Color(0, 0, 0, 0.7f), true);
        UIKit.Box(changeOverlay, "ChangeBox", 360, 640, 580, 340, UIKit.Panel, UIKit.Yellow, 6, true);
        changeTop = UIKit.Label(changeOverlay, "Top", "", 360, 530, 560, 44, 30, UIKit.Red);
        changeMain = UIKit.Label(changeOverlay, "Main", "", 360, 632, 560, 110, 88, UIKit.Yellow);
        changeSub = UIKit.Label(changeOverlay, "Sub", "", 360, 740, 560, 50, 38, UIKit.White);
        changeOverlay.gameObject.SetActive(false);
    }

    void BuildRouletteOverlay(RectTransform page)
    {
        rouletteOverlay = UIKit.Page(page, "RouletteOverlay");
        UIKit.Background(rouletteOverlay, new Color(0, 0, 0, 0.8f), true);
        UIKit.Label(rouletteOverlay, "Full", "풀카운트!  3B 2S", 360, 170, 600, 50, 34, UIKit.Yellow);
        UIKit.Label(rouletteOverlay, "Title", "운명의 룰렛", 360, 240, 680, 90, 72, UIKit.White);
        UIKit.Dot(rouletteOverlay, "WheelRim", 360, 620, 516, UIKit.Ink);
        wheel = UIKit.Node(rouletteOverlay, "Wheel", 360, 620, 500, 500);
        UIKit.Diamond(rouletteOverlay, "PointerBorder", 360, 368, 30, UIKit.Ink);
        UIKit.Diamond(rouletteOverlay, "Pointer", 360, 368, 24, UIKit.White);
        var box = UIKit.Box(rouletteOverlay, "NoteBox", 360, 1005, 560, 170, UIKit.Panel, UIKit.Line);
        rouletteNotes = UIKit.Text(UIKit.Local(box, "Notes", 0, 0, 520, 150), "", 22, UIKit.Dim,
                                   TextAlignmentOptions.Center, false);
        rouletteResult = UIKit.Label(rouletteOverlay, "Result", "", 360, 1160, 680, 80, 56, UIKit.Yellow);
        rouletteOverlay.gameObject.SetActive(false);
    }

    // =========================================================
    // 입력
    // =========================================================

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { TogglePause(); return; }
        if (paused) return;
        if (phase == Phase.Busy) return;

        if (phase == Phase.Batting && bat != null)
        {
            if (bat.Tick(Time.deltaTime))
            {
                input = "";
                AfterBatAction();
                return;
            }
            UIKit.SetText(timerText, TimerLabel());
        }

        for (int i = 0; i <= 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                OnKey(i.ToString());
        }
        if (Input.GetKeyDown(KeyCode.Backspace)) OnKey("<");
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) OnKey("OK");
    }

    void OnKey(string k)
    {
        if (phase == Phase.Busy) return;
        if (k == "OK") { OnConfirm(); return; }
        if (k == "<")
        {
            if (input.Length > 0) input = input.Substring(0, input.Length - 1);
        }
        else if (input.Length < Balance.Digits)
        {
            // 투수: 같은 숫자는 입력 단계에서 바로 막는다 (제구 투수는 한 쌍까지)
            if (phase == Phase.PitchInput && pit != null && input.Contains(k))
            {
                bool pairUsed = input.Length != new HashSet<char>(input).Count;
                if (!pit.allowDuplicate || pairUsed)
                {
                    UIKit.SetText(pitStatus, UIKit.Colored(pit.allowDuplicate ? "제구: 같은 숫자는 한 쌍만 가능해요!"
                                                                       : "같은 숫자는 쓸 수 없어요!", UIKit.Red));
                    return;
                }
            }
            input += k;
        }
        RefreshDigits();
    }

    void OnConfirm()
    {
        if (phase == Phase.Batting)
        {
            string msg = bat.Submit(input);
            if (msg != null)
            {
                UIKit.SetText(batStatus, UIKit.Colored(msg, UIKit.Red));
                if (msg.StartsWith("이미")) input = "";
                RefreshDigits();
                return;
            }
            input = "";
            AfterBatAction();
        }
        else if (phase == Phase.PitchInput)
        {
            string msg = pit.TrySetSecret(input);
            if (msg != null)
            {
                UIKit.SetText(pitStatus, UIKit.Colored(msg, UIKit.Red));
                return;
            }
            if (pit.UsedDuplicate) UseControl(pit.Pitcher);
            phase = Phase.Busy;
            UIKit.SetText(pitStatus, "AI가 추리 중...");
            RefreshAll();
            StartCoroutine(AILoop());
        }
    }

    // =========================================================
    // 경기 흐름
    // =========================================================

    IEnumerator PlayBall()
    {
        RefreshAll();
        string top = MatchSetup.opponentName + " 전  " + state.InningLabel;
        string sub = state.PlayerBatting ? "내 공격부터" : "내 수비부터";
        if (MatchSetup.coinToss) sub = "동전 던지기: " + (state.PlayerBatting ? "선공! " : "후공! ") + sub;
        yield return ShowOverlay(top, "플레이 볼!", sub, 2f);
        BeginHalf();
    }

    IEnumerator ResumeBall()
    {
        RefreshAll();
        string sub = state.Outs + "아웃,  " + (state.PlayerBatting ? "내 공격" : "내 수비") + "부터 이어서";
        yield return ShowOverlay(MatchSetup.opponentName + " 전  " + state.InningLabel, "이어하기!", sub, 2f);
        BeginHalf();
    }

    // 타석이 시작될 때마다 자동 저장 → 게임을 꺼도 이 타석부터 이어할 수 있다
    void SaveProgress()
    {
        var m = SaveSystem.Data.match;
        MatchSetup.WriteTo(m);
        state.WriteTo(m);
        m.myIdx = myIdx;
        m.aiIdx = aiIdx;
        m.myHits = myHits;
        m.controlIds = new List<string>(controlUsed.Keys);
        m.controlCounts = new List<int>();
        foreach (var id in m.controlIds) m.controlCounts.Add(controlUsed[id]);
        m.myPitcherIdx = myPitcherIdx;
        m.aiPitcherIdx = aiPitcherIdx;
        m.conditions = new List<PitcherCondition>(cond.Values);
        m.active = true;
        SaveSystem.Save();
    }

    void ClearProgress()
    {
        SaveSystem.Data.match = new MatchSave();
        SaveSystem.Save();
    }

    void BeginHalf()
    {
        batPanel.gameObject.SetActive(state.PlayerBatting);
        pitPanel.gameObject.SetActive(!state.PlayerBatting);
        StartCoroutine(NextBatter());
    }

    // 지금 타석에 서는 타자와 마운드의 투수
    PlayerCard CurrentBatter()
    {
        return state.PlayerBatting
            ? MatchSetup.myBatters[myIdx % MatchSetup.myBatters.Count]
            : MatchSetup.aiBatters[aiIdx % MatchSetup.aiBatters.Count];
    }

    PlayerCard CurrentPitcher()
    {
        return state.PlayerBatting ? MatchSetup.aiPitchers[aiPitcherIdx] : MatchSetup.myPitchers[myPitcherIdx];
    }

    int ControlUsesLeft(PlayerCard p)
    {
        int used;
        controlUsed.TryGetValue(p.id, out used);
        return AbilityRules.ControlUsesPerGame(p) - used;
    }

    void UseControl(PlayerCard p)
    {
        int used;
        controlUsed.TryGetValue(p.id, out used);
        controlUsed[p.id] = used + 1;
    }

    IEnumerator NextBatter()
    {
        phase = Phase.Busy;
        input = "";
        // AI 감독: 상대 투수가 지치거나 흔들리면 교체
        if (state.PlayerBatting && Condition.AIShouldChange(Cond(CurrentPitcher())) && aiPitcherIdx + 1 < MatchSetup.aiPitchers.Count)
        {
            var old = CurrentPitcher();
            Cond(old).retired = true;
            aiPitcherIdx++;
            var now = CurrentPitcher();
            RefreshAll();
            yield return ShowOverlay("상대 투수 교체", now.name, old.name + " (" + Condition.Line(Cond(old)) + ")  내려감", 1.6f);
        }

        SaveProgress();
        PlayerCard b = CurrentBatter();
        PlayerCard p = CurrentPitcher();
        int penalty = Condition.Penalty(Cond(p));
        var e = AbilityRules.Compute(b, p, penalty);

        if (state.PlayerBatting)
        {
            // AI 제구 투수는 쓸 수 있으면 절반 확률로 같은 숫자를 섞는다
            bool dup = e.control && ControlUsesLeft(p) > 0 && Random.value < 0.5f;
            if (dup) UseControl(p);
            bat = new BatterTurn(b, p, dup, penalty);
            pit = null;
            Debug.Log("정답(테스트용): " + bat.Answer);
        }
        else
        {
            pit = new PitcherTurn(b, p, MatchSetup.aiSmartness, ControlUsesLeft(p) > 0, penalty);
            bat = null;
        }
        RefreshAll();

        if (SaveSystem.Data.showMatchup && e.matchup != Matchup.None)
            yield return ShowMatchup(b, p, e);

        if (bat != null)
        {
            UIKit.SetText(batStatus, PitcherIntro(bat));
            phase = Phase.Batting;
        }
        else
        {
            UIKit.SetText(pitStatus, "비밀 숫자 4자리를 정하세요" + (pit.allowDuplicate ? " (제구: 같은 숫자 한 쌍 OK)" : ""));
            phase = Phase.PitchInput;
        }
        RefreshAll();
    }

    static string PitcherIntro(BatterTurn turn)
    {
        var e = turn.E;
        if (e.velocity && turn.TimeLimit > 0f) return UIKit.Colored("상대 투수 구속! 타이머 " + (int)turn.TimeLimit + "초", UIKit.Red);
        if (e.control) return UIKit.Colored("상대 투수 제구! 정답에 같은 숫자가 있을 수 있어요", UIKit.Red);
        if (e.movementCut > 0) return UIKit.Colored("상대 투수 구위! 안타 확률 -" + (int)e.movementCut + "%", UIKit.Red);
        return "4자리 숫자를 추리하세요";
    }

    void OnBunt()
    {
        if (phase != Phase.Batting || bat == null || !bat.CanBunt) return;
        bat.Bunt(CurrentBatter().name);
        AfterBatAction();
    }

    void AfterBatAction()
    {
        RefreshAll();
        if (bat.Over || bat.AwaitingRoulette)
        {
            phase = Phase.Busy;
            StartCoroutine(FinishAtBat(bat));
        }
    }

    IEnumerator AILoop()
    {
        while (!pit.Over && !pit.AwaitingRoulette)
        {
            yield return new WaitForSeconds(Balance.AIGuessDelay);
            pit.Step();
            RefreshAll();
        }
        yield return FinishAtBat(pit);
    }

    static bool IsHit(ResultKind k)
    {
        return k == ResultKind.Single || k == ResultKind.Double || k == ResultKind.Triple || k == ResultKind.HomeRun;
    }

    IEnumerator FinishAtBat(AtBat ab)
    {
        phase = Phase.Busy;
        RefreshAll();
        if (ab.AwaitingRoulette) yield return SpinRoulette(ab);

        bool mine = ab == bat;
        Condition.AfterAtBat(Cond(ab.Pitcher), ab);
        if (mine) myIdx++; else aiIdx++;
        if (mine && IsHit(ab.Result)) myHits++;

        bool halfOver = false;
        if (ab.Result == ResultKind.Out) halfOver = state.AddOut();
        else
        {
            int runs = state.ApplyResult(ab.Result);
            if (runs > 0) ab.Log.Add(runs + "점 득점!");
        }

        Color c = ab.Result == ResultKind.Out ? UIKit.Red : UIKit.Yellow;
        if (mine) UIKit.SetText(batStatus, UIKit.Colored(ab.ResultText, c));
        else UIKit.SetText(pitStatus, UIKit.Colored(ab.ResultText, c));
        RefreshAll();

        yield return new WaitForSeconds(Balance.ResultDelay);

        if (state.GameOver) { EndGame(); yield break; }
        if (halfOver) { yield return Change(); yield break; }
        StartCoroutine(NextBatter());
    }

    IEnumerator Change()
    {
        state.NextHalf();
        if (state.GameOver) { EndGame(); yield break; }

        bat = null;
        pit = null;
        RefreshAll();
        string sub = state.PlayerBatting ? "이제 내 공격" : "이제 내 수비";
        if (state.IsExtra) sub += "\n연장: 무사 2루 승부치기";
        yield return ShowOverlay("3 아웃  체인지", "공수교대!", sub, Balance.ChangeDelay);
        BeginHalf();
    }

    IEnumerator ShowOverlay(string top, string main, string sub, float seconds)
    {
        UIKit.SetText(changeTop, top);
        UIKit.SetText(changeMain, main);
        UIKit.SetText(changeSub, sub);
        changeOverlay.gameObject.SetActive(true);
        yield return new WaitForSeconds(seconds);
        changeOverlay.gameObject.SetActive(false);
    }

    void EndGame()
    {
        phase = Phase.Busy;
        StartCoroutine(EndRoutine());
    }

    // 왜 끝났는지 잠깐 보여주고 결과 화면으로
    IEnumerator EndRoutine()
    {
        string score = "나 " + state.MyScore + " : " + state.AiScore + " " + MatchSetup.opponentName;
        string main = state.MyScore > state.AiScore ? "승리!" : (state.MyScore == state.AiScore ? "무승부" : "패배...");
        yield return ShowOverlay(state.EndReason ?? "경기 종료", main, score, 2.5f);
        SaveSystem.Data.match = new MatchSave();   // 끝난 경기는 이어하기 목록에서 지운다
        var info = Rewards.Apply(state, myHits);
        SaveSystem.SaveAutoSlot();                 // 경기가 끝날 때마다 자동 저장 슬롯에 백업
        GameApp.Instance.ShowResult(state, info);
    }

    // =========================================================
    // 타석 상성 화면
    // =========================================================

    void BuildMatchupOverlay(RectTransform page)
    {
        matchupOverlay = UIKit.Page(page, "MatchupOverlay");
        matchupOverlay.gameObject.SetActive(false);
    }

    IEnumerator ShowMatchup(PlayerCard b, PlayerCard p, Effects e)
    {
        for (int i = matchupOverlay.childCount - 1; i >= 0; i--) Destroy(matchupOverlay.GetChild(i).gameObject);

        var bg = UIKit.Background(matchupOverlay, new Color(0, 0, 0, 0.75f), true);
        var skip = bg.gameObject.AddComponent<Button>();
        skip.targetGraphic = bg;
        skip.onClick.AddListener(() => skipWait = true);

        bool myBat = state.PlayerBatting;
        UIKit.Label(matchupOverlay, "Title", "타석 상성", 360, 300, 600, 60, 44, UIKit.Yellow);
        CardWidget.Build(matchupOverlay, b, 195, 520, 250, 340, !myBat);
        UIKit.Label(matchupOverlay, "VS", "VS", 360, 520, 120, 80, 64, UIKit.Red);
        CardWidget.Build(matchupOverlay, p, 525, 520, 250, 340, myBat);
        UIKit.Label(matchupOverlay, "BatLabel", "타자 " + (myBat ? "(나)" : "(AI)"), 195, 715, 250, 36, 24, UIKit.White);
        UIKit.Label(matchupOverlay, "PitLabel", "투수 " + (myBat ? "(AI)" : "(나)"), 525, 715, 250, 36, 24, UIKit.White);

        string head;
        Color hc;
        if (e.matchup == Matchup.Even) { head = "정면승부"; hc = UIKit.Yellow; }
        else if ((e.matchup == Matchup.BatterAdvantage) == myBat) { head = "상성 우위!"; hc = UIKit.Green; }
        else { head = "상성 열세..."; hc = UIKit.Red; }

        var box = UIKit.Box(matchupOverlay, "Info", 360, 830, 640, 150, UIKit.Panel, hc, 6);
        UIKit.Text(UIKit.Local(box, "Head", 0, 38, 600, 50), head, 38, hc);
        string body = AbilityRules.Describe(b, p);
        if (e.matchup == Matchup.BatterAdvantage || e.matchup == Matchup.PitcherAdvantage)
            body += "\n지는 쪽 능력이 " + AbilityRules.MatchupPenalty + "단계 약해져요";
        UIKit.Text(UIKit.Local(box, "Body", 0, -24, 600, 70), body, 22, UIKit.White, TextAlignmentOptions.Center, false);
        UIKit.Label(matchupOverlay, "Tap", "화면을 누르면 넘어가요", 360, 950, 600, 36, 22, UIKit.Dim,
                    TextAlignmentOptions.Center, false);

        matchupOverlay.gameObject.SetActive(true);
        skipWait = false;
        for (float t = 0; t < Balance.MatchupShowTime && !skipWait; t += Time.deltaTime) yield return null;
        matchupOverlay.gameObject.SetActive(false);
    }

    // =========================================================
    // 운명의 룰렛
    // =========================================================

    static Color KindColor(ResultKind k)
    {
        switch (k)
        {
            case ResultKind.Out: return UIKit.Red;
            case ResultKind.Single: return UIKit.Green;
            case ResultKind.Double: return new Color32(66, 133, 244, 255);
            case ResultKind.Triple: return new Color32(0, 172, 193, 255);
            case ResultKind.HomeRun: return new Color32(171, 71, 188, 255);
            default: return UIKit.Yellow;
        }
    }

    IEnumerator SpinRoulette(AtBat ab)
    {
        // 칸 새로 그리기
        for (int i = wheel.childCount - 1; i >= 0; i--) Destroy(wheel.GetChild(i).gameObject);
        wheel.localRotation = Quaternion.identity;

        var slots = ab.Wheel;
        float step = 360f / slots.Count;
        for (int i = 0; i < slots.Count; i++)
        {
            var slice = UIKit.DotLocal(wheel, "Slice" + i, 0, 0, 500, KindColor(slots[i]));
            slice.type = Image.Type.Filled;
            slice.fillMethod = Image.FillMethod.Radial360;
            slice.fillOrigin = (int)Image.Origin360.Top;
            slice.fillClockwise = true;
            slice.fillAmount = 1f / slots.Count - 0.004f;
            slice.rectTransform.localRotation = Quaternion.Euler(0, 0, -step * i);

            float a = (step * i + step / 2f) * Mathf.Deg2Rad;
            var label = UIKit.Local(wheel, "Label" + i, Mathf.Sin(a) * 160f, Mathf.Cos(a) * 160f, 120, 40);
            label.localRotation = Quaternion.Euler(0, 0, -(step * i + step / 2f));
            string name = Loc.Tr(slots[i] == ResultKind.Out ? "아웃" : Names.Result(slots[i])).TrimEnd('!');   // 번역한 뒤에 ! 를 뗀다
            UIKit.Text(label, name, 28, UIKit.Ink);
        }
        UIKit.DotLocal(wheel, "Hub", 0, 0, 84, UIKit.Cream);

        UIKit.SetText(rouletteNotes, ab.WheelNotes.Count > 0
            ? "타석 내용이 칸에 반영됐어요\n" + string.Join("\n", ab.WheelNotes.ToArray())
            : "기본 룰렛: 아웃 4 / 안타 2 / 2루타 1 / 볼넷 1");
        UIKit.SetText(rouletteResult, "");
        rouletteOverlay.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.8f);

        // 돌리기: 고른 칸의 가운데가 위쪽 화살표에 오도록
        int pick = Random.Range(0, slots.Count);
        float target = 360f * 5 + step * pick + step / 2f + Random.Range(-step * 0.35f, step * 0.35f);
        const float duration = 3f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float p = 1f - Mathf.Pow(1f - t / duration, 3f); // 점점 느려지게
            wheel.localRotation = Quaternion.Euler(0, 0, target * p);
            yield return null;
        }
        wheel.localRotation = Quaternion.Euler(0, 0, target);

        ResultKind k = slots[pick];
        UIKit.SetText(rouletteResult, UIKit.Colored(k == ResultKind.Out ? "아웃..." : Names.Result(k), KindColor(k)));
        yield return new WaitForSeconds(1.5f);

        rouletteOverlay.gameObject.SetActive(false);
        ab.FinishRoulette(pick);
    }

    // =========================================================
    // 투수 컨디션 / 교체
    // =========================================================

    PitcherCondition Cond(PlayerCard p)
    {
        PitcherCondition c;
        if (!cond.TryGetValue(p.id, out c))
        {
            c = new PitcherCondition(p.id);
            cond[p.id] = c;
        }
        return c;
    }

    void BuildPitcherInfo(RectTransform page)
    {
        // 초록 경기장 위에서도 잘 보이게 어두운 바탕을 깐다
        var condBg = UIKit.Node(page, "ConditionBg", 160, 250, 272, 64);
        UIKit.Fill(condBg, new Color(0.04f, 0.07f, 0.14f, 0.82f));
        condText = UIKit.Label(page, "Condition", "", 164, 250, 256, 60, 20, UIKit.White, TextAlignmentOptions.Left, false);
        changePitcherButton = UIKit.Btn(page, "ChangePitcher", "투수 교체", 595, 250, 150, 50, 22, OpenPitcherPicker);
        UIKit.SetVisible(changePitcherButton, false);
    }

    bool HasReliever()
    {
        for (int i = 0; i < MatchSetup.myPitchers.Count; i++)
            if (i != myPitcherIdx && !Cond(MatchSetup.myPitchers[i]).retired) return true;
        return false;
    }

    void OpenPitcherPicker()
    {
        if (phase != Phase.PitchInput || pit == null || pit.SecretSet) return;
        var root = GameApp.Instance.Root;
        var box = UIKit.Page(root, "PitcherPicker");
        GameObject go = box.gameObject;
        UIKit.Background(box, new Color(0, 0, 0, 0.8f), true);
        UIKit.Box(box, "Box", 360, 640, 620, 560, UIKit.Panel, UIKit.Yellow, 6, true);
        UIKit.Label(box, "Title", "투수 교체", 360, 410, 560, 56, 40, UIKit.Yellow);
        UIKit.Label(box, "Info", "내려간 투수는 이번 경기에 다시 못 나와요", 360, 462, 560, 34, 20, UIKit.Dim);

        var batter = CurrentBatter();
        int row = 0;
        for (int i = 0; i < MatchSetup.myPitchers.Count; i++)
        {
            if (i == myPitcherIdx) continue;
            var pc = MatchSetup.myPitchers[i];
            var c = Cond(pc);
            if (c.retired) continue;
            int idx = i;
            var m = AbilityRules.Of(batter, pc);
            string mu = m == Matchup.PitcherAdvantage ? "  상성 우위!" : (m == Matchup.BatterAdvantage ? "  상성 열세" : "");
            UIKit.Btn(box, "Pick" + i, pc.name + " [" + pc.Label + "]   " + Condition.Line(c) + mu, 360, 530 + row * 86, 560, 74, 22, () =>
            {
                Object.Destroy(go);
                ChangeMyPitcher(idx);
            });
            row++;
        }
        UIKit.Btn(box, "Cancel", "취소", 360, 840, 220, 70, 26, () => Object.Destroy(go));
    }

    void ChangeMyPitcher(int idx)
    {
        if (phase != Phase.PitchInput) return;
        Cond(CurrentPitcher()).retired = true;
        myPitcherIdx = idx;
        input = "";
        StopAllCoroutines();
        StartCoroutine(NextBatter());   // 같은 타자를 새 투수로 다시 상대한다
    }

    // =========================================================
    // 일시 정지 (Esc 키 또는 오른쪽 위 버튼)
    // =========================================================

    void BuildPauseOverlay(RectTransform page)
    {
        pauseOverlay = UIKit.Page(page, "PauseOverlay");
        UIKit.Background(pauseOverlay, new Color(0, 0, 0, 0.8f), true);
        UIKit.Box(pauseOverlay, "PauseBox", 360, 640, 560, 640, UIKit.Panel, UIKit.Yellow, 6, true);
        UIKit.Label(pauseOverlay, "PauseTitle", "일시 정지", 360, 385, 500, 60, 44, UIKit.Yellow);

        UIKit.Btn(pauseOverlay, "Resume", "계속하기", 360, 480, 400, 76, 30, TogglePause);
        matchupToggle = UIKit.Btn(pauseOverlay, "MatchupToggle", "", 360, 570, 400, 76, 26, () =>
        {
            SaveSystem.Data.showMatchup = !SaveSystem.Data.showMatchup;
            SaveSystem.Save();
            RefreshPauseMenu();
        });
        UIKit.Btn(pauseOverlay, "SaveQuit", "저장하고 나가기", 360, 660, 400, 76, 28, SaveAndQuit);
        UIKit.Btn(pauseOverlay, "Quit", "포기하고 나가기", 360, 750, 400, 76, 28, AskQuit);
        UIKit.Label(pauseOverlay, "PauseHint", "저장하면 홈에서 이어할 수 있어요 (지금 타석은 처음부터)\nEsc 키로도 열고 닫을 수 있어요",
                    360, 862, 520, 64, 19, UIKit.Dim, TextAlignmentOptions.Center, false);
        pauseOverlay.gameObject.SetActive(false);
    }

    void RefreshPauseMenu()
    {
        bool on = SaveSystem.Data.showMatchup;
        UIKit.SetLabel(matchupToggle, "타석 상성 화면: " + (on ? "켜짐" : "꺼짐"));
        UIKit.SetStyle(matchupToggle, on);
    }

    void TogglePause()
    {
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;      // 0이면 타이머, AI 추리, 연출이 모두 멈춘다
        if (paused) RefreshPauseMenu();
        pauseOverlay.gameObject.SetActive(paused);
    }

    void AskQuit()
    {
        UIKit.Popup(GameApp.Instance.Root, "포기하고 나가기", "경기를 포기할까요?\n이 경기는 기록되지 않고 보상도 없어요.",
                    "포기", () => { ClearProgress(); Quit(); }, "취소", null);
    }

    void SaveAndQuit()
    {
        // 지금 타석이 시작될 때 이미 저장해 두었다
        UIKit.Popup(GameApp.Instance.Root, "저장 완료", "홈 화면 위쪽 [이어하기]로 계속할 수 있어요", "확인", () =>
        {
            paused = false;
            Time.timeScale = 1f;
            GameApp.Instance.ShowTab(0);
        });
    }

    void Quit()
    {
        paused = false;
        Time.timeScale = 1f;
        if (MatchSetup.mode == MatchMode.Story) GameApp.Instance.ShowStoryMap();
        else GameApp.Instance.ShowTab(0);
    }

    // 화면이 사라질 때 시간이 멈춘 채로 남지 않게
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // =========================================================
    // 화면 갱신
    // =========================================================

    void RefreshAll()
    {
        UIKit.SetText(inningText, state.InningLabel + "   (나: " + (state.playerFirst ? "선공" : "후공") + ")");
        UIKit.SetText(scoreText, "나  " + state.MyScore + "  :  " + state.AiScore + "  AI");

        bool batting = state.PlayerBatting;
        PlayerCard p = CurrentPitcher();
        PlayerCard b = CurrentBatter();
        int order = (batting ? myIdx : aiIdx) % Team.LineupSize + 1;
        UIKit.SetText(matchupText, "투수 " + p.name + " [" + p.Label + "]    " + order + "번 " + b.name + " [" + b.Label + "]");

        for (int i = 0; i < 3; i++) baseImgs[i].color = state.bases[i] ? UIKit.Yellow : UIKit.White;

        var pc = Cond(p);
        string who = batting ? "상대 투수 " : "내 투수 ";
        UIKit.SetText(condText, UIKit.Colored(who + p.name + "\n" + Condition.Line(pc), Condition.ColorOf(pc)));
        UIKit.SetVisible(changePitcherButton, !batting && phase == Phase.PitchInput && pit != null && !pit.SecretSet && HasReliever());

        AtBat ab = batting ? (AtBat)bat : pit;
        int balls = ab != null ? ab.Balls : 0;
        int strikes = ab != null ? ab.Strikes : 0;
        SetLights(ballDots, balls, UIKit.Green);
        SetLights(strikeDots, strikes, UIKit.Yellow);
        SetLights(outDots, state.Outs, UIKit.Red);

        if (bat != null)
        {
            UIKit.SetText(timerText, phase == Phase.Batting ? TimerLabel() : "");
            string hint = bat.ContactHint;
            UIKit.SetText(hintText, hint != null ? UIKit.Colored("컨택 힌트   " + hint, UIKit.Green) : "");
            UIKit.SetText(batLog, LastLines(bat.Log));
        }
        if (pit != null)
        {
            UIKit.SetText(pitLog, LastLines(pit.Log));
            UIKit.SetText(pitCount, "AI 시도 " + pit.Tries + "/" + Balance.MaxTries);
        }

        bool canInput = phase != Phase.Busy;
        UIKit.SetVisible(buntButton, bat != null && bat.CanBunt && phase == Phase.Batting);
        UIKit.SetStyle(padButton, false, !canInput);
        UIKit.SetStyle(clearButton, false, !canInput);
        UIKit.SetStyle(okButton, false, !canInput);
        if (!canInput) padPanel.gameObject.SetActive(false);

        RefreshDigits();
    }

    void RefreshDigits()
    {
        if (state.PlayerBatting)
        {
            SetDigits(batDigits, input, false, phase == Phase.Batting);
        }
        else
        {
            bool set = pit != null && pit.SecretSet;
            SetDigits(pitDigits, set ? pit.Secret : input, set, phase == Phase.PitchInput);
        }
    }

    static void SetDigits(DigitRow row, string s, bool locked, bool showCursor)
    {
        for (int i = 0; i < 4; i++)
        {
            UIKit.SetText(row.texts[i], i < s.Length ? s[i].ToString() : "");
            row.texts[i].color = locked ? UIKit.Ink : UIKit.White;
            row.faces[i].color = locked ? UIKit.Cream : UIKit.Panel;
            row.cursors[i].SetActive(showCursor && i == s.Length);
        }
    }

    string TimerLabel()
    {
        if (bat == null) return "";
        return bat.TimeLimit <= 0f ? "--" : Mathf.CeilToInt(bat.TimeLeft) + "초";
    }

    static void SetLights(Image[] dots, int on, Color color)
    {
        for (int i = 0; i < dots.Length; i++) dots[i].color = i < on ? color : UIKit.LightOff;
    }

    static string LastLines(List<string> log)
    {
        const int max = 4;
        int start = Mathf.Max(0, log.Count - max);
        var sb = new System.Text.StringBuilder();
        for (int i = start; i < log.Count; i++)
        {
            string line = log[i];
            if (i == log.Count - 1) line = UIKit.Colored(line, UIKit.Yellow);
            sb.Append(line);
            if (i < log.Count - 1) sb.Append('\n');
        }
        return sb.ToString();
    }
}
