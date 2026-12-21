using System.Collections.Generic;
using UnityEngine;

public enum MatchMode { Practice, Story, Tower, Manager }

// 이번 경기 설정 (화면이 바뀌어도 값이 유지되는 static)
public static class MatchSetup
{
    public static MatchMode mode;
    public static int stageIndex;       // 스토리 몇 번째 경기
    public static int towerFloor;

    public static List<PlayerCard> myBatters = new List<PlayerCard>();
    public static List<PlayerCard> myPitchers = new List<PlayerCard>();
    public static List<PlayerCard> aiBatters = new List<PlayerCard>();
    public static List<PlayerCard> aiPitchers = new List<PlayerCard>();
    public static bool playerAttacksFirst = true;
    public static bool coinToss;        // 선공/후공을 동전으로 정했나
    public static string opponentName = "상대팀";
    public static float aiSmartness = Balance.AISmartness;
    public static MatchSave resume;     // 이어하기할 경기 (없으면 null)

    // 저장된 경기 정보로 준비
    public static void PrepareResume(MatchSave m)
    {
        mode = (MatchMode)m.mode;
        stageIndex = m.stageIndex;
        towerFloor = m.towerFloor;
        opponentName = m.opponentName;
        aiSmartness = m.aiSmartness;
        coinToss = m.coinToss;
        playerAttacksFirst = m.playerFirst;
        myBatters = new List<PlayerCard>(m.myBatters);
        myPitchers = new List<PlayerCard>(m.myPitchers);
        aiBatters = new List<PlayerCard>(m.aiBatters);
        aiPitchers = new List<PlayerCard>(m.aiPitchers);
        resume = m;
    }

    // 지금 준비된 경기 정보를 저장용으로
    public static void WriteTo(MatchSave m)
    {
        m.mode = (int)mode;
        m.stageIndex = stageIndex;
        m.towerFloor = towerFloor;
        m.opponentName = opponentName;
        m.aiSmartness = aiSmartness;
        m.coinToss = coinToss;
        m.myBatters = new List<PlayerCard>(myBatters);
        m.myPitchers = new List<PlayerCard>(myPitchers);
        m.aiBatters = new List<PlayerCard>(aiBatters);
        m.aiPitchers = new List<PlayerCard>(aiPitchers);
    }

    // 연습 경기: 능력 하나씩 골라서 체험 (타자 9명, 투수 3명 전부 같은 능력)
    public static void PreparePractice(AbilityType batterAbility, AbilityType pitcherAbility, bool attackFirst)
    {
        mode = MatchMode.Practice;
        resume = null;
        myBatters = new List<PlayerCard>();
        myPitchers = new List<PlayerCard>();
        for (int i = 0; i < Team.LineupSize; i++)
            myBatters.Add(PlayerCard.Create("타자" + (i + 1), false, batterAbility, PracticeGrade(batterAbility)));
        for (int i = 0; i < Team.PitcherSize; i++)
            myPitchers.Add(PlayerCard.Create("투수" + (i + 1), true, pitcherAbility, PracticeGrade(pitcherAbility)));

        var b = new[] { AbilityType.None, AbilityType.Contact, AbilityType.Power, AbilityType.Speed };
        var p = new[] { AbilityType.None, AbilityType.Velocity, AbilityType.Control, AbilityType.Movement };
        aiBatters = CardFactory.OpponentPlayers(Team.LineupSize, false, b, Grade.Backup, Grade.Starter);
        aiPitchers = CardFactory.OpponentPlayers(Team.PitcherSize, true, p, Grade.Backup, Grade.Starter);

        playerAttacksFirst = attackFirst;
        coinToss = false;
        opponentName = "연습 상대";
        aiSmartness = Balance.AISmartness;
    }

    static Grade PracticeGrade(AbilityType t)
    {
        return t == AbilityType.Velocity ? Grade.AllStar : Grade.Starter;
    }

    public static void PrepareStory(int index)
    {
        mode = MatchMode.Story;
        resume = null;
        stageIndex = index;
        PrepareAgainst(StoryData.Stages[index]);
    }

    // 감독 모드: 학교 선수단으로 대회 경기
    public static void PrepareManager()
    {
        mode = MatchMode.Manager;
        resume = null;
        stageIndex = Manager.M.stage;
        Team.Target = Manager.M;
        PrepareAgainst(Manager.CurrentStage());
        Team.Target = null;
    }

    // 경기 시작 때 내 투수 컨디션 (감독 모드는 팀 컨디션에 따라)
    public static float MyStartStamina { get { return mode == MatchMode.Manager ? Manager.StartStamina : 100f; } }
    public static float MyStartMental { get { return mode == MatchMode.Manager ? Manager.StartMental : 70f; } }

    public static void PrepareTower(int floor)
    {
        mode = MatchMode.Tower;
        resume = null;
        towerFloor = floor;
        PrepareAgainst(StoryData.TowerFloor(floor));
    }

    // 내 라인업 vs 학교 상대 팀
    static void PrepareAgainst(Stage s)
    {
        myBatters = Team.Cards(SlotKind.Lineup);
        myPitchers = Team.Cards(SlotKind.Pitcher);

        aiBatters = CardFactory.OpponentPlayers(Team.LineupSize, false, s.batters, s.minGrade, s.maxGrade);
        aiPitchers = CardFactory.OpponentPlayers(Team.PitcherSize, true, s.pitchers, s.minGrade, s.maxGrade);
        // 선발은 에이스
        var ace = aiPitchers[0];
        if (ace.MainAbility != AbilityType.None) ace.grades[ace.MainIndex] = s.aceGrade;

        opponentName = s.school;
        aiSmartness = s.smartness;
        playerAttacksFirst = Random.value < 0.5f;
        coinToss = true;
    }

    // 이닝별 투수: 1회 선발, 2회 중계, 3회부터 마무리
    public static PlayerCard PitcherFor(List<PlayerCard> pitchers, int inning)
    {
        return pitchers[Mathf.Clamp(inning - 1, 0, pitchers.Count - 1)];
    }
}
