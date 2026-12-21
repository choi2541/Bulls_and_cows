using System.Collections.Generic;
using UnityEngine;

// 타석 하나의 공통 부분 (내가 타자일 때 / AI가 타자일 때 둘 다 이걸 물려받음)
// 화면은 전혀 모르고, 숫자와 판정만 다룬다.
public abstract class AtBat
{
    public int Tries { get; protected set; }
    public int Strikes { get; protected set; }
    public int Balls { get; protected set; }
    public int Cuts { get; protected set; }         // 커트(파울) 횟수
    public int PureStrikes { get; protected set; }  // 헛스윙/시간초과 횟수

    public bool Over { get; private set; }
    public ResultKind Result { get; private set; }
    public string ResultText { get; private set; }

    public bool AwaitingRoulette { get; private set; }
    public List<ResultKind> Wheel { get; private set; }
    public List<string> WheelNotes { get; private set; }

    public bool UsedDuplicate { get; protected set; }   // 투수가 이번 타석에 같은 숫자를 썼나 (제구)
    public bool BuntUsed { get; private set; }

    public readonly List<string> Log = new List<string>();
    public readonly PlayerCard Batter;
    public readonly PlayerCard Pitcher;
    public readonly Effects E;

    protected float movementLeft;   // 구위: 지금 남아있는 안타 확률 감소

    protected AtBat(PlayerCard batter, PlayerCard pitcher, int pitcherPenalty)
    {
        Batter = batter;
        Pitcher = pitcher;
        E = AbilityRules.Compute(batter, pitcher, pitcherPenalty);
        movementLeft = E.movementCut;
    }

    protected bool IsLastTry { get { return Tries >= Balance.MaxTries; } }
    public float MovementLeft { get { return movementLeft; } }

    protected void AddLine(string guess, int s, int b, string judge)
    {
        Log.Add(guess + "   [" + s + "S " + b + "B]   " + judge);
    }

    protected void End(ResultKind kind, string text)
    {
        Over = true;
        Result = kind;
        ResultText = text;
    }

    // 커트(파울): 스트라이크는 2개까지만 쌓인다. 구위 투수는 커트당하면 힘이 빠진다.
    protected void Cut()
    {
        if (Strikes < 2) Strikes++;
        Cuts++;
        if (movementLeft > 0) movementLeft = Mathf.Max(0f, movementLeft - AbilityRules.MovementRecoverPerCut);
    }

    protected void PureStrike()
    {
        Strikes++;
        PureStrikes++;
    }

    // 판정이 끝난 뒤 타석이 끝났는지 확인
    protected void CheckEnd()
    {
        if (Over) return;
        if (Strikes >= 3) End(ResultKind.Out, "삼진 아웃!");
        else if (Balls >= Balance.WalkBalls) End(ResultKind.Walk, "볼넷! 출루");
        else if (IsLastTry)
        {
            if (Strikes == 2 && Balls == 3)
            {
                WheelNotes = new List<string>();
                Wheel = Rules.BuildRouletteWheel(Cuts, PureStrikes, E.powerBonus > 0, WheelNotes);
                AwaitingRoulette = true;
            }
            else End(ResultKind.Out, "시도 소진  " + Rules.SwingOutText(Strikes));
        }
    }

    // 2S 이상: 공을 맞힌 것 → 결과 확정
    protected void EndByContact(int strike, float hitChance)
    {
        int shift = E.hrShift;
        if (UsedDuplicate && !E.controlNoWeakness) shift -= 1; // 제구 약점: 같은 숫자 쓴 타석은 홈런이 쉬움

        ResultKind k;
        if (strike >= 4) k = Rules.RollHomeRun(Tries, shift, E.powerBonus, E.powerLegendFirst);
        else if (strike == 3) k = Rules.RollExtraBase(Tries);
        else k = Rules.RollHit(hitChance - movementLeft);

        bool legs = false;
        if (k == ResultKind.Single && E.speedExtra > 0 && Rules.Percent(E.speedExtra))
        {
            k = ResultKind.Double;
            legs = true;
        }

        string text;
        if (k == ResultKind.Out) text = strike >= 4 ? "플라이 아웃" : "범타 아웃";
        else if (legs) text = "발로 만든 2루타!";
        else if (strike >= 4 && k != ResultKind.HomeRun) text = Names.Result(k) + " (장타성 타구)";
        else text = Names.Result(k);
        End(k, text);
    }

    // 번트 (주루 타자, 타석당 1번)
    public bool CanBunt
    {
        get { return E.buntChance >= 0 && !BuntUsed && !Over && !AwaitingRoulette; }
    }

    public void Bunt(string who)
    {
        if (!CanBunt) return;
        BuntUsed = true;
        Tries++;
        bool ok = Rules.Percent(E.buntChance);
        Log.Add(who + "   번트!   " + (ok ? "내야 안타" : "실패"));
        if (ok) End(ResultKind.Single, "번트 안타!");
        else End(ResultKind.Out, "번트 실패 아웃");
    }

    // 룰렛이 멈춘 칸 번호를 받아서 결과 확정
    public void FinishRoulette(int index)
    {
        if (!AwaitingRoulette) return;
        AwaitingRoulette = false;
        ResultKind k = Wheel[index];
        End(k, "운명의 룰렛: " + Names.Result(k));
    }
}
