using System.Collections.Generic;
using System.Linq;

// 내가 타자일 때의 타석 (상대 AI가 정한 숫자를 맞힌다)
public class BatterTurn : AtBat
{
    public string Answer { get; private set; }
    public float TimeLeft { get; private set; }

    readonly List<string> guessed = new List<string>();
    readonly HashSet<char> knownBallDigits = new HashSet<char>();
    readonly HashSet<int> seenCutBallCombos = new HashSet<int>();
    readonly int hintPos, hintPos2;
    int duplicateWarnings;

    // useDuplicate: 상대 제구 투수가 이번 타석에 같은 숫자를 쓰는지
    public BatterTurn(PlayerCard batter, PlayerCard pitcher, bool useDuplicate, int pitcherPenalty = 0)
        : base(batter, pitcher, pitcherPenalty)
    {
        Answer = Rules.GenerateAnswer(useDuplicate);
        UsedDuplicate = useDuplicate;
        hintPos = UnityEngine.Random.Range(0, Balance.Digits);
        hintPos2 = (hintPos + UnityEngine.Random.Range(1, Balance.Digits)) % Balance.Digits;
        TimeLeft = TimeLimit;
    }

    public float TimeLimit { get { return AbilityRules.TimeLimit(E, Tries); } }

    // 컨택 힌트 (없으면 null)
    public string ContactHint
    {
        get
        {
            int lv = E.contactLevel;
            if (lv < 0) return null;
            int needTries = lv == 0 ? 2 : (lv <= 2 ? 1 : 0);
            if (Tries < needTries) return null;

            string s = lv >= 2 ? PositionHint(hintPos) : "숫자 " + Answer[hintPos] + " 포함";
            if (lv == 4 && Tries >= 3) s += "    숫자 " + Answer[hintPos2] + " 포함";
            return s;
        }
    }

    string PositionHint(int pos)
    {
        var parts = new string[Balance.Digits];
        for (int i = 0; i < parts.Length; i++) parts[i] = i == pos ? Answer[i].ToString() : "_";
        return string.Join(" ", parts);
    }

    // 시간이 흐름. 시간 초과가 나면 true
    public bool Tick(float dt)
    {
        if (Over || AwaitingRoulette) return false;
        if (TimeLimit <= 0f) return false;   // 쉬움: 타이머 없음
        TimeLeft -= dt;
        if (TimeLeft > 0) return false;
        TimeLeft = 0;
        Tries++;
        PureStrike();
        Log.Add("----   시간 초과   스트라이크");
        AfterJudge();
        return true;
    }

    // 숫자 제출. 경고가 있으면 경고 문구를, 정상 판정이면 null을 돌려준다.
    public string Submit(string input)
    {
        if (Over || AwaitingRoulette) return null;
        if (input.Length != Balance.Digits) return "4자리를 입력하세요!";

        if (guessed.Contains(input))
        {
            if (duplicateWarnings < Balance.MaxDuplicateWarnings)
            {
                duplicateWarnings++;
                TimeLeft = TimeLimit;
                return "이미 낸 숫자예요! 다른 숫자 [" + duplicateWarnings + "/" + Balance.MaxDuplicateWarnings + "]";
            }
            return "이미 낸 숫자예요! (경고 소진, 타이머는 계속)";
        }

        int s, b;
        var ballDigits = new List<char>();
        Rules.CalcSB(input, Answer, out s, out b, ballDigits);

        // 볼의 원인이 전부 이미 확인된 숫자면 새 정보가 없음 → 볼 대신 파울 (볼넷 파밍 방지)
        bool noNewInfo = s == 0 && b > 0 && ballDigits.All(c => knownBallDigits.Contains(c));

        guessed.Add(input);
        foreach (char c in ballDigits) knownBallDigits.Add(c);

        Judge(input, s, b, noNewInfo, ballDigits);
        return null;
    }

    void Judge(string input, int s, int b, bool noNewInfo, List<char> ballDigits)
    {
        Tries++;

        if (noNewInfo)
        {
            string known = string.Join(",", ballDigits.Distinct().Select(c => c.ToString()).ToArray());
            if (Rules.Percent(IsLastTry ? 100f : 1f))
            {
                string outText = Rules.SwingOutText(Strikes);
                AddLine(input, s, b, "스윙  " + outText);
                End(ResultKind.Out, outText);
                return;
            }
            AddLine(input, s, b, "파울 (숫자 " + known + " 이미 확인)");
            Cut();
        }
        else if (s == 0 && b == 0)
        {
            AddLine(input, s, b, "스트라이크");
            PureStrike();
        }
        else if (s == 0)
        {
            Balls++;
            AddLine(input, s, b, "볼 (누적 " + Balls + ")");
        }
        else if (s == 1)
        {
            if (!JudgeOneStrike(input, b)) return;
        }
        else
        {
            EndByContact(s, Balance.PlayerHitChance);
            AddLine(input, s, b, ResultText);
            return;
        }

        AfterJudge();
    }

    // 1S: 커트(파울). 마지막 시도면 스윙 아웃. 같은 1S+B 조합 반복은 볼로 갈 수도 있음.
    // 타석이 끝나면 false
    bool JudgeOneStrike(string input, int b)
    {
        if (E.noCut)
        {
            AddLine(input, 1, b, "헛스윙 (파워: 커트 불가)");
            PureStrike();
            return true;
        }

        if (IsLastTry || (b == 0 && Rules.Percent(1f)))
        {
            string outText = Rules.SwingOutText(Strikes);
            AddLine(input, 1, b, "스윙  " + outText);
            End(ResultKind.Out, outText);
            return false;
        }

        if (b == 0)
        {
            AddLine(input, 1, b, "커트 (파울)");
            Cut();
            return true;
        }

        bool firstTime = !seenCutBallCombos.Contains(b);
        seenCutBallCombos.Add(b);
        if (firstTime)
        {
            AddLine(input, 1, b, "커트 (파울)");
            Cut();
            return true;
        }

        // 같은 조합이 또 나오면 확률로 파울/볼/볼넷
        float cutChance = b == 1 ? 50f : (b == 2 ? 25f : 12.5f);
        float walkChance = b >= 3 ? 7.5f : 0f;
        float roll = UnityEngine.Random.Range(0f, 100f);
        if (roll < cutChance)
        {
            AddLine(input, 1, b, "커트 (파울)");
            Cut();
        }
        else if (roll < 100f - walkChance)
        {
            Balls++;
            AddLine(input, 1, b, "볼 (누적 " + Balls + ")");
        }
        else
        {
            AddLine(input, 1, b, "볼넷! 즉시 출루");
            Balls = Balance.WalkBalls;
        }
        return true;
    }

    void AfterJudge()
    {
        CheckEnd();
        if (!Over && !AwaitingRoulette) TimeLeft = TimeLimit;
    }
}
