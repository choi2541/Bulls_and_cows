using System.Collections.Generic;
using System.Linq;

public enum SlotKind { Lineup, Bench, Pitcher }

// 내 구단: 보유 카드와 15인 엔트리 (타순 9 + 후보 3 + 투수 3)
public static class Team
{
    public const int LineupSize = 9;
    public const int BenchSize = 3;
    public const int PitcherSize = 3;
    public static readonly string[] Positions = { "중견수", "2루수", "우익수", "1루수", "지명", "3루수", "좌익수", "포수", "유격수" };
    public static readonly string[] PitcherRoles = { "선발", "중계", "마무리" };

    // 지금 편성 중인 선수단. null이면 내 구단(뽑기 카드), 감독 모드에서는 학교 선수단
    public static TeamData Target;
    static TeamData D { get { return Target ?? SaveSystem.Data; } }

    public static PlayerCard Find(string id)
    {
        return Find(D, id);
    }

    static PlayerCard Find(TeamData d, string id)
    {
        return d.cards.FirstOrDefault(c => c.id == id);
    }

    public static List<string> Slots(SlotKind kind)
    {
        return Slots(D, kind);
    }

    static List<string> Slots(TeamData d, SlotKind kind)
    {
        if (kind == SlotKind.Lineup) return d.lineup;
        if (kind == SlotKind.Bench) return d.bench;
        return d.pitchers;
    }

    public static List<PlayerCard> Cards(SlotKind kind)
    {
        return Slots(kind).Select(id => Find(id)).Where(c => c != null).ToList();
    }

    public static bool InEntry(string id)
    {
        return D.lineup.Contains(id) || D.bench.Contains(id) || D.pitchers.Contains(id);
    }

    static int Score(PlayerCard c)
    {
        int s = (int)c.CardGrade * 10;
        if (c.prospect) s += 3;
        if (c.dual) s += 5;
        if (c.MainAbility == AbilityType.None) s -= 5;
        return s;
    }

    // 등급 높은 순으로 자동 편성
    public static void AutoLineup(TeamData d)
    {
        var batters = d.cards.Where(c => !c.isPitcher).OrderByDescending(Score).ToList();
        var pitchers = d.cards.Where(c => c.isPitcher).OrderByDescending(Score).ToList();
        d.lineup = batters.Take(LineupSize).Select(c => c.id).ToList();
        d.bench = batters.Skip(LineupSize).Take(BenchSize).Select(c => c.id).ToList();
        d.pitchers = pitchers.Take(PitcherSize).Select(c => c.id).ToList();
        Validate(d);
    }

    public static void AutoLineup()
    {
        AutoLineup(D);
    }

    // 없어진 카드는 빼고, 빈자리는 남는 카드나 연습생으로 채움
    public static void Validate(TeamData d)
    {
        foreach (SlotKind k in new[] { SlotKind.Lineup, SlotKind.Bench, SlotKind.Pitcher })
        {
            var slots = Slots(d, k);
            bool pitcher = k == SlotKind.Pitcher;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                var c = Find(d, slots[i]);
                if (c == null || c.isPitcher != pitcher || slots.IndexOf(slots[i]) != i) slots.RemoveAt(i);
            }
        }
        // 같은 카드가 두 군데 들어가 있으면 뒤쪽 것을 뺀다
        var seen = new HashSet<string>();
        foreach (SlotKind k in new[] { SlotKind.Lineup, SlotKind.Bench, SlotKind.Pitcher })
        {
            var slots = Slots(d, k);
            for (int i = 0; i < slots.Count; i++)
                if (!seen.Add(slots[i])) { slots.RemoveAt(i); i--; }
        }

        Fill(d, SlotKind.Lineup, LineupSize, false);
        Fill(d, SlotKind.Bench, BenchSize, false);
        Fill(d, SlotKind.Pitcher, PitcherSize, true);
    }

    static void Fill(TeamData d, SlotKind kind, int size, bool pitcher)
    {
        var slots = Slots(d, kind);
        while (slots.Count > size) slots.RemoveAt(slots.Count - 1);
        while (slots.Count < size)
        {
            var free = d.cards.Where(c => c.isPitcher == pitcher &&
                                          !d.lineup.Contains(c.id) && !d.bench.Contains(c.id) && !d.pitchers.Contains(c.id))
                              .OrderByDescending(Score).FirstOrDefault();
            if (free == null)
            {
                free = CardFactory.Trainee(pitcher);
                d.cards.Add(free);
            }
            slots.Add(free.id);
        }
    }

    // 자리에 카드 넣기. 그 카드가 이미 다른 자리에 있으면 서로 바꾼다.
    public static void Assign(SlotKind kind, int index, string cardId)
    {
        var target = Slots(kind);
        if (index < 0 || index >= target.Count) return;
        string old = target[index];

        foreach (SlotKind k in new[] { SlotKind.Lineup, SlotKind.Bench, SlotKind.Pitcher })
        {
            var s = Slots(k);
            int j = s.IndexOf(cardId);
            if (j >= 0) s[j] = old;
        }
        target[index] = cardId;
        Validate(D);
    }

    // 카드 없애기 (합성 재료 등)
    public static void Remove(PlayerCard c)
    {
        D.cards.Remove(c);
        Validate(D);
    }

    public static List<PlayerCard> Owned(bool pitcher)
    {
        return D.cards.Where(c => c.isPitcher == pitcher).ToList();
    }
}
