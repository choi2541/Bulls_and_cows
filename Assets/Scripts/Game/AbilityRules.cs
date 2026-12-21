using UnityEngine;

public enum Matchup { None, Even, BatterAdvantage, PitcherAdvantage }

// 타석 하나에서 실제로 적용되는 능력 효과 (상성까지 반영된 값)
public class Effects
{
    public Matchup matchup;
    public int pitcherPenalty;      // 투수 컨디션 페널티 (0 = 쌩쌩)

    // 타자
    public float powerBonus;        // 홈런 확률 보너스(%)
    public bool powerLegendFirst;   // 레전드 파워: 첫 시도 4S면 99%
    public bool noCut;              // 파워 약점: 커트 불가
    public int hrShift;             // 홈런 표 칸 이동 (+1 = 더 어려움)
    public int contactLevel = -1;   // 컨택 힌트 단계 (0~4)
    public float speedExtra;        // 안타 → 2루타 확률(%)
    public float buntChance = -1f;  // 번트 성공 확률(%), -1 = 번트 불가

    // 투수
    public bool velocity;
    public int velocityLevel;       // 구속 단계 (0~4)
    public bool control;            // 제구 능력 (정답 중복 가능)
    public bool controlNoWeakness;  // 레전드 제구: 약점 없음
    public float movementCut;       // 구위: 안타 확률 감소(%)
}

// 능력·등급·상성 규칙
// 상성: 보(파워/구위) > 바위(컨택/제구) > 가위(주루/구속) > 보
// 상성 열세면 그 선수의 능력이 2단계 약해진다.
public static class AbilityRules
{
    static readonly float[] PowerBonus = { 6f, 12f, 18f, 24f, 30f };
    static readonly float[] SpeedExtra = { 30f, 40f, 50f, 60f, 70f };
    static readonly float[] BuntChance = { 40f, 50f, 60f, 70f, 80f };
    static readonly float[] MovementCut = { 8f, 12f, 16f, 20f, 25f };
    static readonly float[] VelocityTime = { 13f, 12f, 10f, 7f, 7f };
    static readonly int[] ControlUses = { 1, 2, 3, 99, 99 };
    public const float MovementRecoverPerCut = 5f;
    public const int MatchupPenalty = 2;

    // 0 = 보, 1 = 바위, 2 = 가위, -1 = 없음
    static int Hand(AbilityType t)
    {
        switch (t)
        {
            case AbilityType.Power: case AbilityType.Movement: return 0;
            case AbilityType.Contact: case AbilityType.Control: return 1;
            case AbilityType.Speed: case AbilityType.Velocity: return 2;
            default: return -1;
        }
    }

    static bool Beats(int a, int b)
    {
        return (a == 0 && b == 1) || (a == 1 && b == 2) || (a == 2 && b == 0);
    }

    public static Matchup Of(PlayerCard batter, PlayerCard pitcher)
    {
        int b = Hand(batter.MainAbility), p = Hand(pitcher.MainAbility);
        if (b < 0 || p < 0) return Matchup.None;
        if (b == p) return Matchup.Even;
        return Beats(b, p) ? Matchup.BatterAdvantage : Matchup.PitcherAdvantage;
    }

    // 상성 설명 문구
    public static string Describe(PlayerCard batter, PlayerCard pitcher)
    {
        var m = Of(batter, pitcher);
        if (m == Matchup.None) return "능력 없는 선수가 있어 상성 없음";
        if (m == Matchup.Even) return "같은 계열 정면승부! 서로 능력 100%";

        AbilityType win = m == Matchup.BatterAdvantage ? batter.MainAbility : pitcher.MainAbility;
        AbilityType lose = m == Matchup.BatterAdvantage ? pitcher.MainAbility : batter.MainAbility;
        return Names.Ability(win) + " > " + Names.Ability(lose) + " : " + Reason(win);
    }

    static string Reason(AbilityType winner)
    {
        switch (winner)
        {
            case AbilityType.Movement: return "기교파를 힘으로 누른다";
            case AbilityType.Control: return "정교한 코너워크에 번트가 안 통한다";
            case AbilityType.Velocity: return "풀스윙이 빠른 공에 늦는다";
            case AbilityType.Power: return "실투 하나를 놓치지 않는다";
            case AbilityType.Contact: return "빠른 공도 갖다 맞힌다";
            case AbilityType.Speed: return "묵직한 공도 발로 살린다";
            default: return "";
        }
    }

    // 능력 t의 실제 단계 (상성 열세면 2단계 낮게). 능력이 없으면 -1
    static int Tired(int lv, int penalty)
    {
        return lv < 0 ? lv : Mathf.Max(0, lv - penalty);
    }

    static int Level(PlayerCard c, AbilityType t, bool weakened)
    {
        int g = c.GradeIndexOf(t);
        if (g < 0) return -1;
        return weakened ? Mathf.Max(0, g - MatchupPenalty) : g;
    }

    // pitcherPenalty: 투수 컨디션 페널티 (지침/흔들림) → 투수 능력 단계가 그만큼 내려간다
    public static Effects Compute(PlayerCard batter, PlayerCard pitcher, int pitcherPenalty = 0)
    {
        var e = new Effects();
        e.pitcherPenalty = pitcherPenalty;
        e.matchup = Of(batter, pitcher);
        bool batterWeak = e.matchup == Matchup.PitcherAdvantage;
        bool pitcherWeak = e.matchup == Matchup.BatterAdvantage;

        int lv = Level(batter, AbilityType.Power, batterWeak);
        if (lv >= 0)
        {
            e.powerBonus = PowerBonus[lv];
            e.powerLegendFirst = lv == (int)Grade.Legend;
            e.noCut = true;
        }

        lv = Level(batter, AbilityType.Contact, batterWeak);
        if (lv >= 0)
        {
            e.contactLevel = lv;
            e.hrShift += 1;
        }

        lv = Level(batter, AbilityType.Speed, batterWeak);
        if (lv >= 0)
        {
            e.speedExtra = SpeedExtra[lv];
            e.buntChance = BuntChance[lv];
            if (!batter.Has(AbilityType.Contact)) e.hrShift += 1;
        }

        lv = Tired(Level(pitcher, AbilityType.Velocity, pitcherWeak), pitcherPenalty);
        if (lv >= 0)
        {
            e.velocity = true;
            e.velocityLevel = lv;
        }

        lv = Tired(Level(pitcher, AbilityType.Control, pitcherWeak), pitcherPenalty);
        if (lv >= 0)
        {
            e.control = true;
            e.controlNoWeakness = pitcher.GradeIndexOf(AbilityType.Control) == (int)Grade.Legend;
        }

        lv = Tired(Level(pitcher, AbilityType.Movement, pitcherWeak), pitcherPenalty);
        if (lv >= 0) e.movementCut = MovementCut[lv];

        return e;
    }

    // 구속 타이머 (tries = 이미 쓴 시도 수)
    // 난이도 기본 시간에 맞춰 늘어난다 (보통 30초면 1.5배). 0이면 타이머 없음
    public static float TimeLimit(Effects e, int tries)
    {
        float baseTime = Balance.BaseTimeLimit;
        if (baseTime <= 0f) return 0f;
        if (!e.velocity) return baseTime;
        float scale = baseTime / Balance.DefaultTimeLimit;
        if (e.velocityLevel == (int)Grade.Legend && tries < 2) return Mathf.Round(5f * scale);
        return Mathf.Round(VelocityTime[e.velocityLevel] * scale);
    }

    // 구속 투수를 상대하는 AI는 덜 똑똑해진다
    public static float SmartnessPenalty(Effects e)
    {
        return e.velocity ? 0.03f * (e.velocityLevel + 1) : 0f;
    }

    // 컨택 AI는 더 똑똑하다
    public static float SmartnessBonus(Effects e)
    {
        return e.contactLevel >= 0 ? 0.03f * (e.contactLevel + 1) : 0f;
    }

    // 제구 투수가 한 경기에 같은 숫자를 쓸 수 있는 타석 수
    public static int ControlUsesPerGame(PlayerCard pitcher)
    {
        int g = pitcher.GradeIndexOf(AbilityType.Control);
        return g < 0 ? 0 : ControlUses[g];
    }

    // 능력 설명 (카드 화면용)
    public static string Explain(AbilityType t, Grade g)
    {
        int i = (int)g;
        switch (t)
        {
            case AbilityType.Contact:
                string[] c =
                {
                    "2번째 추리 뒤 정답 숫자 하나 공개 (자리 비공개)",
                    "첫 추리 뒤 정답 숫자 하나 공개 (자리 비공개)",
                    "첫 추리 뒤 정답 숫자 하나를 자리까지 공개",
                    "타석 시작부터 숫자 하나를 자리까지 공개",
                    "시작부터 자리까지 공개 + 3번째 뒤 숫자 하나 더"
                };
                return c[i] + "\n약점: 홈런 확률 한 단계 낮음";
            case AbilityType.Power:
                return "4S 홈런 확률 +" + PowerBonus[i] + "%" + (g == Grade.Legend ? " (첫 시도 99%)" : "") +
                       "\n약점: 커트 불가 (1S도 스트라이크)";
            case AbilityType.Speed:
                return "번트 성공 " + BuntChance[i] + "%, 안타 때 " + SpeedExtra[i] + "% 확률로 2루까지" +
                       "\n약점: 홈런 확률 한 단계 낮음";
            case AbilityType.Velocity:
                if (Balance.BaseTimeLimit <= 0f)
                    return "상대 타이머 단축 (초급 난이도는 타이머 없음)" + "\nAI 타자는 생각할 틈이 없어 덜 똑똑해짐";
                float sc = Balance.BaseTimeLimit / Balance.DefaultTimeLimit;
                return "상대 타이머 " + Mathf.Round(VelocityTime[i] * sc) + "초" +
                       (g == Grade.Legend ? " (첫 2구는 " + Mathf.Round(5f * sc) + "초)" : "") +
                       "\nAI 타자는 생각할 틈이 없어 덜 똑똑해짐";
            case AbilityType.Control:
                string uses = ControlUses[i] >= 99 ? "제한 없이" : "한 경기 " + ControlUses[i] + "타석";
                return uses + " 정답에 같은 숫자 한 쌍 사용" +
                       (g == Grade.Legend ? "\n약점 없음" : "\n약점: 같은 숫자 쓴 타석은 홈런 확률 한 단계 높음");
            case AbilityType.Movement:
                return "상대 안타 확률 -" + MovementCut[i] + "%\n약점: 커트당할 때마다 5%씩 회복";
            default:
                return "능력 없음";
        }
    }
}
