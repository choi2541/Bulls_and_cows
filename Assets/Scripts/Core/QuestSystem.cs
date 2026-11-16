using System;

// 일일 퀘스트 (날짜가 바뀌면 초기화)
public static class QuestSystem
{
    public static readonly string[] Titles = { "경기 1판 하기", "안타 " + Balance.QuestHitsGoal + "개 치기", "경기 1승 하기" };
    public static readonly int[] Goals = { 1, Balance.QuestHitsGoal, 1 };
    public static readonly int[] Rewards = { Balance.QuestPlayCoins, Balance.QuestHitsCoins, Balance.QuestWinCoins };

    static SaveData D { get { return SaveSystem.Data; } }

    public static void Refresh()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        if (D.questDate == today) return;
        D.questDate = today;
        D.questProgress = new int[3];
        D.questClaimed = new bool[3];
        SaveSystem.Save();
    }

    public static void RecordGame(int hits, bool win)
    {
        Refresh();
        Add(0, 1);
        Add(1, hits);
        if (win) Add(2, 1);
    }

    static void Add(int i, int amount)
    {
        D.questProgress[i] = Math.Min(Goals[i], D.questProgress[i] + amount);
    }

    public static bool CanClaim(int i)
    {
        return D.questProgress[i] >= Goals[i] && !D.questClaimed[i];
    }

    public static void Claim(int i)
    {
        if (!CanClaim(i)) return;
        D.questClaimed[i] = true;
        D.coins += Rewards[i];
        SaveSystem.Save();
    }
}
