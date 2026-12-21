using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 감독 모드 저장 데이터: 학교 선수단 + 시즌 진행
[Serializable]
public class ManagerSave : TeamData
{
    public bool active;             // 진행 중인 감독 생활이 있나
    public bool finished;           // 5년을 다 마쳤나
    public bool seasonOver;         // 시즌이 끝나고 졸업식을 기다리는 중
    public int year = 1;            // 감독 몇 년차 (1~5)
    public int stage;               // 이번 대회에서 다음에 치를 경기 (0~6)
    public int actionsLeft;         // 다음 경기 전까지 남은 주간 행동
    public int condition = 80;      // 팀 컨디션 (0~100)
    public int totalWins;           // 감독 통산 승리 (스카우트 확률에 영향)
    public int titles;              // 우승 횟수
    public List<int> seasonBest = new List<int>();  // 해마다 이긴 경기 수 (7이면 우승)
    public List<string> news = new List<string>();  // 최근 소식
}

// 스카우트 후보 학생
public class ScoutCandidate
{
    public PlayerCard card;
    public string school;
}

public static class Manager
{
    public const int Years = 5;
    public const int ActionsPerWeek = 2;
    public const int MaxRoster = 24;

    public const int TrainExp = 25;             // 훈련 1번 경험치
    public const int ProspectTrainExp = 40;     // 유망주는 더 빨리 큰다
    public const int PracticeExp = 10;
    public const int TrainCost = 15;            // 컨디션 소모
    public const int PracticeCost = 10;
    public const int MatchCost = 10;
    public const int RestGain = 35;

    public static readonly string[] MiddleSchools = { "개나리중", "민들레중", "해바라기중", "진달래중", "냉이중", "달래중" };

    public static ManagerSave M { get { return SaveSystem.Data.manager; } }

    // ===== 시작 / 저장 정리 =====

    public static void NewGame()
    {
        var m = new ManagerSave();
        m.active = true;
        var team = CardFactory.StarterTeam();
        for (int i = 0; i < team.Count; i++)
        {
            team[i].schoolYear = i % 3 + 1;  // 1~3학년 골고루
            team[i].exp = 0;
        }
        m.cards = team;
        Team.AutoLineup(m);
        m.actionsLeft = ActionsPerWeek;
        AddNews(m, "감독 1년차 시작! 첫 대회까지 " + ActionsPerWeek + "번 준비할 수 있어요");
        SaveSystem.Data.manager = m;
        SaveSystem.Save();
    }

    public static void Fix(ManagerSave m)
    {
        if (m.cards == null) m.cards = new List<PlayerCard>();
        if (m.lineup == null) m.lineup = new List<string>();
        if (m.bench == null) m.bench = new List<string>();
        if (m.pitchers == null) m.pitchers = new List<string>();
        if (m.seasonBest == null) m.seasonBest = new List<int>();
        if (m.news == null) m.news = new List<string>();
        if (m.active && m.cards.Count > 0) Team.Validate(m);
    }

    static void AddNews(ManagerSave m, string s)
    {
        m.news.Insert(0, s);
        while (m.news.Count > 6) m.news.RemoveAt(m.news.Count - 1);
    }

    // ===== 주간 행동 =====

    public static bool CanAct { get { return M.active && !M.finished && M.actionsLeft > 0; } }

    // 훈련: 모두 경험치, 컨디션 감소. 성장한 선수 목록을 돌려준다
    public static string Train()
    {
        var m = M;
        m.actionsLeft--;
        m.condition = Mathf.Max(0, m.condition - TrainCost);
        var grown = GiveExp(m, TrainExp, ProspectTrainExp);
        string msg = "훈련 완료! 컨디션 -" + TrainCost;
        if (grown.Count > 0) msg += "\n성장: " + string.Join(", ", grown.ToArray());
        AddNews(m, grown.Count > 0 ? "훈련으로 " + grown.Count + "명 성장!" : "훈련했다");
        SaveSystem.Save();
        return msg;
    }

    public static string Rest()
    {
        var m = M;
        m.actionsLeft--;
        int before = m.condition;
        m.condition = Mathf.Min(100, m.condition + RestGain);
        AddNews(m, "푹 쉬었다");
        SaveSystem.Save();
        return "휴식! 컨디션 " + before + " > " + m.condition;
    }

    // 연습 경기: 결과는 간단히 계산 (팀 평균 등급 + 운)
    public static string Practice()
    {
        var m = M;
        m.actionsLeft--;
        m.condition = Mathf.Max(0, m.condition - PracticeCost);
        float power = TeamPower(m) + UnityEngine.Random.Range(-1.5f, 1.5f);
        bool win = power >= 1.5f + m.year * 0.2f;
        int coins = win ? 2 : 1;
        SaveSystem.Data.coins += coins;
        var grown = GiveExp(m, PracticeExp, PracticeExp);
        string msg = (win ? "연습 경기 승리!" : "연습 경기 패배...") + "  코인 +" + coins + ", 컨디션 -" + PracticeCost;
        if (grown.Count > 0) msg += "\n성장: " + string.Join(", ", grown.ToArray());
        AddNews(m, win ? "연습 경기 승리" : "연습 경기 패배");
        SaveSystem.Save();
        return msg;
    }

    static float TeamPower(ManagerSave m)
    {
        Team.Target = m;
        var list = Team.Cards(SlotKind.Lineup).Concat(Team.Cards(SlotKind.Pitcher)).ToList();
        Team.Target = null;
        return list.Count == 0 ? 0f : (float)list.Average(c => (int)c.CardGrade);
    }

    // 경험치 주기. 100이 되면 주 능력 한 단계 성장 (보통 선수는 올스타까지, 유망주는 레전드까지)
    static List<string> GiveExp(ManagerSave m, int normal, int prospect)
    {
        var grown = new List<string>();
        foreach (var c in m.cards)
        {
            if (c.MainAbility == AbilityType.None) continue;
            Grade cap = c.prospect ? Grade.Legend : Grade.AllStar;
            int mi = c.MainIndex;
            if (c.grades[mi] >= cap) { c.exp = 0; continue; }
            c.exp += c.prospect ? prospect : normal;
            if (c.exp >= 100)
            {
                c.exp -= 100;
                c.grades[mi]++;
                grown.Add(c.name + " " + Names.GradeName(c.grades[mi]));
            }
        }
        return grown;
    }

    // ===== 스카우트 =====

    public static float ProspectChance { get { return Mathf.Min(50f, 10f + 4f * M.totalWins + 10f * M.titles); } }

    public static List<ScoutCandidate> ScoutCandidates()
    {
        var list = new List<ScoutCandidate>();
        string school = MiddleSchools[UnityEngine.Random.Range(0, MiddleSchools.Length)];
        for (int i = 0; i < 3; i++)
        {
            bool pitcher = UnityEngine.Random.value < 0.3f;
            PlayerCard c;
            if (UnityEngine.Random.Range(0f, 100f) < ProspectChance)
            {
                c = CardFactory.RandomCard(Grade.Rookie, pitcher);
                c.prospect = true;
            }
            else c = CardFactory.RandomCard(UnityEngine.Random.value < 0.6f ? Grade.Rookie : Grade.Backup, pitcher);
            c.schoolYear = 1;
            list.Add(new ScoutCandidate { card = c, school = school });
        }
        return list;
    }

    public static string ScoutBlock()
    {
        if (!CanAct) return "이번 주 행동을 다 썼어요";
        if (M.cards.Count >= MaxRoster) return "선수단이 꽉 찼어요 (최대 " + MaxRoster + "명)";
        return null;
    }

    // 스카우트 행동 (영입은 Recruit, 안 뽑아도 행동은 쓴다)
    public static void UseScoutAction()
    {
        M.actionsLeft--;
        SaveSystem.Save();
    }

    public static void Recruit(PlayerCard c)
    {
        var m = M;
        m.cards.Add(c);
        Team.Validate(m);
        AddNews(m, (c.prospect ? "유망주 " : "") + c.name + " 영입!");
        SaveSystem.Save();
    }

    // ===== 경기 =====

    public static Stage CurrentStage()
    {
        var m = M;
        var src = StoryData.Stages[Mathf.Clamp(m.stage, 0, StoryData.Stages.Length - 1)];
        int up = (m.year - 1) / 2;   // 해가 갈수록 상대도 강해진다
        return new Stage
        {
            round = src.round,
            school = src.school,
            concept = src.concept,
            tip = src.tip,
            batters = src.batters,
            pitchers = src.pitchers,
            minGrade = (Grade)Mathf.Min((int)Grade.AllStar, (int)src.minGrade + up),
            maxGrade = (Grade)Mathf.Min((int)Grade.Legend, (int)src.maxGrade + up),
            aceGrade = (Grade)Mathf.Min((int)Grade.Legend, (int)src.aceGrade + up),
            smartness = Mathf.Min(0.85f, src.smartness + 0.03f * (m.year - 1)),
            before = src.before,
            after = src.after
        };
    }

    // 팀 컨디션 → 경기 시작 때 투수 체력/멘탈
    public static float StartStamina { get { return 50f + M.condition * 0.5f; } }
    public static float StartMental { get { return 45f + M.condition * 0.35f; } }

    // 경기 결과 반영. 시즌이 끝났으면 true
    public static bool AfterMatch(bool win, bool draw, out string message)
    {
        var m = M;
        m.condition = Mathf.Max(0, m.condition - MatchCost);
        if (draw)
        {
            message = "무승부! 토너먼트라 재경기를 해요";
            m.actionsLeft = 1;
            AddNews(m, "무승부, 재경기");
            SaveSystem.Save();
            return false;
        }
        if (win)
        {
            m.totalWins++;
            m.stage++;
            if (m.stage >= StoryData.Stages.Length)
            {
                m.titles++;
                message = m.year + "년차 전국 우승!!";
                AddNews(m, m.year + "년차 우승!");
                EndSeason(m, StoryData.Stages.Length);
                return true;
            }
            m.actionsLeft = ActionsPerWeek;
            message = "승리! 다음 경기까지 " + ActionsPerWeek + "번 준비할 수 있어요";
            AddNews(m, StoryData.Stages[m.stage - 1].round + " 승리");
            SaveSystem.Save();
            return false;
        }
        message = StoryData.Stages[m.stage].round + "에서 탈락... 시즌 종료";
        AddNews(m, m.year + "년차 " + StoryData.Stages[m.stage].round + " 탈락");
        EndSeason(m, m.stage);
        return true;
    }

    // 시즌 마무리: 기록, 졸업, 신입생, 다음 해
    static void EndSeason(ManagerSave m, int wins)
    {
        m.seasonBest.Add(wins);
        m.seasonOver = true;
        m.actionsLeft = 0;
        SaveSystem.Save();
    }

    // 졸업식 (시즌 끝 화면에서 부른다). 졸업생 이름, 신입생 이름을 돌려준다
    public static void Graduate(out List<string> graduates, out List<string> freshmen)
    {
        var m = M;
        graduates = m.cards.Where(c => c.schoolYear >= 3).Select(c => c.name).ToList();
        m.cards.RemoveAll(c => c.schoolYear >= 3);
        foreach (var c in m.cards) c.schoolYear++;

        // 신입생: 기본 4명 (타자 3, 투수 1). 투수가 부족하면 더 채운다
        freshmen = new List<string>();
        int needPitchers = Mathf.Max(1, Team.PitcherSize - m.cards.Count(c => c.isPitcher));
        int needBatters = Mathf.Max(3, Team.LineupSize + Team.BenchSize - m.cards.Count(c => !c.isPitcher));
        for (int i = 0; i < needPitchers + needBatters; i++)
        {
            var c = CardFactory.RandomCard(Grade.Rookie, i < needPitchers);
            c.schoolYear = 1;
            m.cards.Add(c);
            freshmen.Add(c.name);
        }

        m.seasonOver = false;
        m.year++;
        m.stage = 0;
        m.condition = 80;
        m.actionsLeft = ActionsPerWeek;
        if (m.year > Years) m.finished = true;
        Team.AutoLineup(m);
        AddNews(m, m.finished ? "감독 생활 5년 끝!" : "감독 " + m.year + "년차 시작!");
        SaveSystem.Save();
    }

    // 엔딩 등급
    public static string EndingTitle()
    {
        int t = M.titles;
        if (t >= 3) return "전설의 감독";
        if (t >= 1) return "명감독";
        return "열정의 감독";
    }

    public static string EndingText()
    {
        var m = M;
        int best = m.seasonBest.Count == 0 ? 0 : m.seasonBest.Max();
        string s = "5년 동안 우승 " + m.titles + "번, 통산 " + m.totalWins + "승\n";
        s += "최고 성적: " + (best >= StoryData.Stages.Length ? "전국 우승" : StoryData.Stages[best].round);
        return s;
    }
}
