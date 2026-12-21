using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 선수단 (보유 카드 + 15인 엔트리). 내 구단과 감독 모드 학교가 같은 모양을 쓴다
[Serializable]
public class TeamData
{
    public List<PlayerCard> cards = new List<PlayerCard>();
    public List<string> lineup = new List<string>();    // 타순 9명 (카드 id)
    public List<string> bench = new List<string>();     // 후보 3명
    public List<string> pitchers = new List<string>();  // 투수 3명 (선발, 중계, 마무리)
}

// 저장되는 데이터
[Serializable]
public class SaveData : TeamData
{
    public int coins = Balance.StartCoins;
    public int wins;
    public int losses;
    public int draws;

    public bool prologueSeen;
    public bool tutorialDone;
    public int storyCleared;        // 클리어한 스토리 경기 수
    public int towerFloor = 1;      // 다음에 도전할 층
    public int towerBest;           // 최고 기록

    public int difficulty = 1;      // 0 쉬움, 1 보통, 2 어려움
    public bool showMatchup = true; // 타석마다 상성 화면 보기

    public string questDate = "";
    public int[] questProgress = new int[3];
    public bool[] questClaimed = new bool[3];

    public string savedAt = "";                 // 슬롯에 저장한 시각
    public MatchSave match = new MatchSave();   // 진행 중인 경기 (이어하기)
    public ManagerSave manager = new ManagerSave(); // 감독 모드
}

// 진행 중인 경기 저장 (타석이 시작될 때마다 자동 저장)
[Serializable]
public class MatchSave
{
    public bool active;                 // 이어할 경기가 있나
    public int mode;                    // MatchMode
    public int stageIndex;
    public int towerFloor;
    public string opponentName = "";
    public float aiSmartness;
    public bool coinToss;
    public List<PlayerCard> myBatters = new List<PlayerCard>();
    public List<PlayerCard> myPitchers = new List<PlayerCard>();
    public List<PlayerCard> aiBatters = new List<PlayerCard>();
    public List<PlayerCard> aiPitchers = new List<PlayerCard>();

    public bool playerFirst;
    public int inning;
    public bool isTop;
    public int outs;
    public bool[] bases = new bool[3];
    public int[] awayRuns = new int[0];
    public int[] homeRuns = new int[0];

    public int myIdx;
    public int aiIdx;
    public int myHits;
    public List<string> controlIds = new List<string>();   // 제구 투수별 같은 숫자 쓴 횟수
    public List<int> controlCounts = new List<int>();
    public int myPitcherIdx;
    public int aiPitcherIdx;
    public List<PitcherCondition> conditions = new List<PitcherCondition>();

    // 홈 화면 안내용 한 줄
    public string Summary()
    {
        int away = 0, home = 0;
        foreach (int r in awayRuns) away += r;
        foreach (int r in homeRuns) home += r;
        int me = playerFirst ? away : home, ai = playerFirst ? home : away;
        return opponentName + " 전  " + inning + (isTop ? "회 초" : "회 말") + "  나 " + me + " : " + ai;
    }
}

// 컴퓨터에 JSON 파일로 저장/불러오기
public static class SaveSystem
{
    static SaveData data;

    static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "save.json"); }
    }

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public const int SlotCount = 3;

    public const int AutoSlot = -1;     // 자동 저장 슬롯 번호

    static string SlotPath(int i)
    {
        if (i == AutoSlot) return Path.Combine(Application.persistentDataPath, "autosave.json");
        return Path.Combine(Application.persistentDataPath, "slot" + (i + 1) + ".json");
    }

    // 자동 저장 슬롯 (경기가 끝날 때, 게임을 끌 때 백업)
    public static void SaveAutoSlot()
    {
        SaveSlot(AutoSlot);
    }

    // 슬롯 내용 미리 보기 (비어 있으면 null)
    public static SaveData PeekSlot(int i)
    {
        try
        {
            if (File.Exists(SlotPath(i))) return JsonUtility.FromJson<SaveData>(File.ReadAllText(SlotPath(i)));
        }
        catch (Exception e)
        {
            Debug.LogWarning("슬롯을 못 읽었어요: " + e.Message);
        }
        return null;
    }

    // 지금 진행을 슬롯에 저장
    public static bool SaveSlot(int i)
    {
        try
        {
            Data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(SlotPath(i), JsonUtility.ToJson(Data, true));
            Save();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("슬롯 저장 실패: " + e.Message);
            return false;
        }
    }

    // 슬롯 내용으로 지금 진행을 바꾸기
    public static bool LoadSlot(int i)
    {
        var d = PeekSlot(i);
        if (d == null) return false;
        data = d;
        Fix(data);
        Save();
        return true;
    }

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning("저장 파일을 못 읽어서 새로 시작합니다: " + e.Message);
        }
        if (data == null) data = new SaveData();
        Fix(data);
    }

    // 처음 시작이거나 데이터가 비어 있으면 채워 넣기
    static void Fix(SaveData d)
    {
        if (d.cards == null) d.cards = new List<PlayerCard>();
        if (d.lineup == null) d.lineup = new List<string>();
        if (d.bench == null) d.bench = new List<string>();
        if (d.pitchers == null) d.pitchers = new List<string>();
        if (d.questProgress == null || d.questProgress.Length != 3) d.questProgress = new int[3];
        if (d.questClaimed == null || d.questClaimed.Length != 3) d.questClaimed = new bool[3];
        if (d.questDate == null) d.questDate = "";
        if (d.savedAt == null) d.savedAt = "";
        if (d.match == null) d.match = new MatchSave();
        if (d.manager == null) d.manager = new ManagerSave();
        Manager.Fix(d.manager);
        foreach (var c in d.cards)
            if (c.trained == null || c.trained.Length != 3) c.trained = new int[3];

        if (d.cards.Count == 0)
        {
            d.cards.AddRange(CardFactory.StarterTeam());
            Team.AutoLineup(d);
        }
        Team.Validate(d);
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("저장 실패: " + e.Message);
        }
    }

    public static void ResetAll()
    {
        data = new SaveData();
        Fix(data);
        Save();
    }
}
