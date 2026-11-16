using UnityEngine;

// 경기 전체 상태: 이닝, 점수, 아웃, 주자
// 공격 팀이 누구든 같은 규칙으로 처리한다 (초 = 원정팀, 말 = 홈팀)
public class MatchState
{
    public const int MaxInnings = Balance.Innings + Balance.ExtraInnings;

    public int Inning { get; private set; }
    public bool IsTop { get; private set; }
    public int Outs { get; private set; }
    public bool GameOver { get; private set; }
    public string EndReason { get; private set; }   // 경기가 왜 끝났나 (종료 화면 안내용)
    public readonly bool playerFirst;

    // 주자: [0]=1루, [1]=2루, [2]=3루
    public readonly bool[] bases = new bool[3];

    // 이닝별 점수 (결과 화면 점수표용)
    public readonly int[] awayRuns = new int[MaxInnings];
    public readonly int[] homeRuns = new int[MaxInnings];

    public MatchState(bool playerAttacksFirst)
    {
        playerFirst = playerAttacksFirst;
        Inning = 1;
        IsTop = true;
    }

    // ===== 이어하기용 저장/복원 =====
    public void WriteTo(MatchSave m)
    {
        m.playerFirst = playerFirst;
        m.inning = Inning;
        m.isTop = IsTop;
        m.outs = Outs;
        m.bases = (bool[])bases.Clone();
        m.awayRuns = (int[])awayRuns.Clone();
        m.homeRuns = (int[])homeRuns.Clone();
    }

    public static MatchState Restore(MatchSave m)
    {
        var s = new MatchState(m.playerFirst);
        s.Inning = Mathf.Clamp(m.inning, 1, MaxInnings);
        s.IsTop = m.isTop;
        s.Outs = Mathf.Clamp(m.outs, 0, 2);
        for (int i = 0; i < 3 && m.bases != null && i < m.bases.Length; i++) s.bases[i] = m.bases[i];
        for (int i = 0; i < MaxInnings; i++)
        {
            if (m.awayRuns != null && i < m.awayRuns.Length) s.awayRuns[i] = m.awayRuns[i];
            if (m.homeRuns != null && i < m.homeRuns.Length) s.homeRuns[i] = m.homeRuns[i];
        }
        return s;
    }

    public bool PlayerBatting { get { return IsTop == playerFirst; } }
    public bool IsExtra { get { return Inning > Balance.Innings; } }

    public int AwayTotal { get { return Sum(awayRuns); } }
    public int HomeTotal { get { return Sum(homeRuns); } }
    public int MyScore { get { return playerFirst ? AwayTotal : HomeTotal; } }
    public int AiScore { get { return playerFirst ? HomeTotal : AwayTotal; } }

    static int Sum(int[] a)
    {
        int s = 0;
        foreach (int v in a) s += v;
        return s;
    }

    public string InningLabel
    {
        get { return (IsExtra ? "연장 " : "") + Inning + "회 " + (IsTop ? "초" : "말"); }
    }

    // 안타/볼넷 등 결과를 반영하고 낸 점수를 돌려준다
    public int ApplyResult(ResultKind k)
    {
        int runs = 0;
        switch (k)
        {
            case ResultKind.HomeRun:
                runs = 1 + Count();
                Clear();
                break;
            case ResultKind.Triple:
                runs = Count();
                Clear();
                bases[2] = true;
                break;
            case ResultKind.Double:
                runs = (bases[1] ? 1 : 0) + (bases[2] ? 1 : 0);
                bases[2] = bases[0];
                bases[1] = true;
                bases[0] = false;
                break;
            case ResultKind.Single:
                runs = bases[2] ? 1 : 0;
                bases[2] = bases[1];
                bases[1] = bases[0];
                bases[0] = true;
                break;
            case ResultKind.Walk:
                // 밀어내기: 앞 루가 차 있을 때만 주자가 밀려남
                if (bases[0] && bases[1] && bases[2]) runs = 1;
                if (bases[0] && bases[1]) bases[2] = true;
                if (bases[0]) bases[1] = true;
                bases[0] = true;
                break;
        }

        if (runs > 0)
        {
            if (IsTop) awayRuns[Inning - 1] += runs;
            else homeRuns[Inning - 1] += runs;
        }

        // 마지막 이닝 말에 홈팀이 앞서면 바로 끝 (끝내기)
        if (!IsTop && Inning >= Balance.Innings && HomeTotal > AwayTotal) { GameOver = true; EndReason = "끝내기!"; }
        return runs;
    }

    // 아웃 추가. 3아웃이면 true
    public bool AddOut()
    {
        Outs++;
        return Outs >= 3;
    }

    // 다음 하프이닝으로. 경기가 끝나면 GameOver = true
    public void NextHalf()
    {
        if (GameOver) return;
        Outs = 0;
        Clear();

        if (IsTop)
        {
            // 마지막 이닝 초가 끝났는데 홈팀이 이미 이기고 있으면 말 공격 생략
            if (Inning >= Balance.Innings && HomeTotal > AwayTotal) { GameOver = true; EndReason = "후공 팀이 이기고 있어서 " + Inning + "회 말 없이 경기 종료"; return; }
            IsTop = false;
        }
        else
        {
            int diff = AwayTotal - HomeTotal;
            if (diff < 0) diff = -diff;

            if (Inning >= Balance.Innings && diff > 0) { GameOver = true; EndReason = "경기 종료"; return; }      // 정규/연장 끝, 승부 남
            if (Inning >= MaxInnings) { GameOver = true; EndReason = "연장까지 동점, 무승부"; return; }                       // 연장까지 동점 → 무승부
            if (diff >= Balance.MercyRunDiff) { GameOver = true; EndReason = Balance.MercyRunDiff + "점 차 콜드게임"; return; }               // 콜드게임
            Inning++;
            IsTop = true;
        }

        // 연장은 무사 2루에서 시작 (승부치기)
        if (IsExtra) bases[1] = true;
    }

    int Count()
    {
        int n = 0;
        foreach (bool b in bases) if (b) n++;
        return n;
    }

    void Clear()
    {
        bases[0] = bases[1] = bases[2] = false;
    }
}
