using System.Collections.Generic;
using UnityEngine;

// 카드 만들기: 고정 선수 명단 + 뽑을 때마다 능력이 랜덤 (같은 선수라도 롤이 다름)
public static class CardFactory
{
    // 선수 명단 (임시 이름, 마음대로 바꿔도 됨)
    public static readonly string[] BatterNames =
    {
        "태오", "강민", "서윤", "도현", "하율", "지후", "시우", "은찬", "로하", "준서",
        "다온", "유찬", "건우", "예준", "선우", "우진", "지환", "승민", "재윤", "시온",
        "도윤", "이준", "하람", "윤호", "태민", "서진", "주원", "라온"
    };
    public static readonly string[] PitcherNames =
    {
        "한결", "민재", "이안", "현우", "채운", "바다", "새봄", "하늘", "가온", "누리", "보람", "지안"
    };
    public const string FriendName = "한결"; // 소꿉친구 (스타팅 투수)

    static readonly string[] Surnames = { "김", "이", "박", "최", "정", "강", "조", "윤", "장", "임", "한", "오", "서", "신", "권" };
    static readonly string[] Given =
    {
        "민준", "서준", "도윤", "예준", "시우", "하준", "주원", "지호", "지후", "준우",
        "현우", "건우", "우진", "선우", "연우", "유준", "정우", "승우", "승현", "시윤"
    };

    public static Grade RollGrade(float[] odds)
    {
        float total = 0;
        foreach (float o in odds) total += o;
        float r = Random.Range(0f, total);
        for (int i = 0; i < odds.Length; i++)
        {
            if (r < odds[i]) return (Grade)i;
            r -= odds[i];
        }
        return Grade.Rookie;
    }

    // 카드 등급별 부 능력 등급 범위
    static Grade SubGrade(Grade cardGrade)
    {
        switch (cardGrade)
        {
            case Grade.Starter: return (Grade)Random.Range(0, 2);   // 루키~백업
            case Grade.AllStar: return (Grade)Random.Range(0, 3);   // 루키~주전
            case Grade.Legend: return (Grade)Random.Range(1, 3);    // 백업~주전
            default: return Grade.Rookie;
        }
    }

    public static PlayerCard RandomCard(Grade grade, bool pitcher)
    {
        string[] names = pitcher ? PitcherNames : BatterNames;
        string name = names[Random.Range(0, names.Length)];
        var set = PlayerCard.AbilitySet(pitcher);
        var card = PlayerCard.Create(name, pitcher, set[Random.Range(0, set.Length)], grade);
        card.grades[1] = SubGrade(grade);
        card.grades[2] = SubGrade(grade);
        return card;
    }

    public static List<PlayerCard> OpenPack(bool premium)
    {
        var list = new List<PlayerCard>();
        float[] odds = premium ? Balance.PremiumPackOdds : Balance.PackOdds;
        for (int i = 0; i < Balance.CardsPerPack; i++)
        {
            bool pitcher = Random.value < Balance.PitcherRatio;
            list.Add(RandomCard(RollGrade(odds), pitcher));
        }

        // 고급 팩은 주전 이상 1장 보장
        if (premium && !list.Exists(c => c.CardGrade >= Grade.Starter))
        {
            var last = list[list.Count - 1];
            list[list.Count - 1] = RandomCard(Grade.Starter, last.isPitcher);
        }
        return list;
    }

    // 새로 시작할 때 주는 기본 팀 (타자 12명 + 투수 3명, 전부 루키)
    public static List<PlayerCard> StarterTeam()
    {
        var list = new List<PlayerCard>();
        for (int i = 0; i < 12; i++)
        {
            var set = PlayerCard.AbilitySet(false);
            list.Add(PlayerCard.Create(BatterNames[i], false, set[i % 3], Grade.Rookie));
        }
        list.Add(PlayerCard.Create(FriendName, true, AbilityType.Velocity, Grade.Backup)); // 소꿉친구는 백업
        list.Add(PlayerCard.Create(PitcherNames[1], true, AbilityType.Control, Grade.Rookie));
        list.Add(PlayerCard.Create(PitcherNames[2], true, AbilityType.Movement, Grade.Rookie));
        return list;
    }

    // 부족한 자리를 채우는 연습생 (능력 없음)
    public static PlayerCard Trainee(bool pitcher)
    {
        return PlayerCard.Create("연습생", pitcher, AbilityType.None, Grade.Rookie);
    }

    public static string RandomOpponentName()
    {
        return Surnames[Random.Range(0, Surnames.Length)] + Given[Random.Range(0, Given.Length)];
    }

    // 상대 팀 만들기
    public static List<PlayerCard> OpponentPlayers(int count, bool pitcher, AbilityType[] abilities, Grade min, Grade max)
    {
        var list = new List<PlayerCard>();
        for (int i = 0; i < count; i++)
        {
            var t = abilities[Random.Range(0, abilities.Length)];
            var g = (Grade)Random.Range((int)min, (int)max + 1);
            list.Add(PlayerCard.Create(RandomOpponentName(), pitcher, t, g));
        }
        return list;
    }
}
