using System;

// 선수 카드 한 장 (타자든 투수든 이거 하나로 표현)
// 능력 3개를 가지고, 그중 등급이 가장 높은 것이 "주 능력" = 선수 유형이다.
// 듀얼 레전드는 레전드 합성으로 능력 하나를 더 레전드로 가진다.
[Serializable]
public class PlayerCard
{
    public string id;
    public string name;
    public bool isPitcher;
    public AbilityType[] abilities = new AbilityType[3];
    public Grade[] grades = new Grade[3];
    public int[] trained = new int[3];     // 능력별 훈련 단계
    public bool dual;                      // 듀얼 레전드인가
    public AbilityType dualAbility;        // 두 번째 레전드 능력

    // 감독 모드 전용
    public int schoolYear;                 // 학년 (1~3). 0이면 뽑기 카드
    public bool prospect;                  // 무지개 유망주 (스카우트로만 얻는다)
    public int exp;                        // 훈련 경험치 (100이 되면 성장)

    // 같은 선수인지 판단하는 키 (합성용)
    public string Key { get { return name + (isPitcher ? "#P" : "#B"); } }

    public int MainIndex
    {
        get
        {
            int best = 0;
            for (int i = 1; i < 3; i++)
                if (grades[i] > grades[best]) best = i;
            return best;
        }
    }

    public AbilityType MainAbility { get { return abilities[MainIndex]; } }
    public Grade MainGrade { get { return grades[MainIndex]; } }

    public int TrainedTotal
    {
        get { return trained[0] + trained[1] + trained[2]; }
    }

    // 능력 t를 쓸 수 있나? (주 능력이거나 듀얼 능력)
    public bool Has(AbilityType t)
    {
        if (t == AbilityType.None) return false;
        if (MainAbility == t) return true;
        return dual && dualAbility == t;
    }

    // 능력 t의 등급 (없으면 -1)
    public int GradeIndexOf(AbilityType t)
    {
        if (!Has(t)) return -1;
        if (dual && dualAbility == t) return (int)Grade.Legend;
        return (int)MainGrade;
    }

    public string Label
    {
        get
        {
            if (MainAbility == AbilityType.None) return "일반";
            string s = Names.Ability(MainAbility) + " " + Names.GradeName(MainGrade);
            if (dual) s += " + " + Names.Ability(dualAbility);
            return s;
        }
    }

    public string RoleName { get { return isPitcher ? "투수" : "타자"; } }

    public static AbilityType[] AbilitySet(bool pitcher)
    {
        return pitcher
            ? new[] { AbilityType.Velocity, AbilityType.Control, AbilityType.Movement }
            : new[] { AbilityType.Contact, AbilityType.Power, AbilityType.Speed };
    }

    // 카드 만들기. main == None 이면 능력 없는 일반 선수
    public static PlayerCard Create(string name, bool pitcher, AbilityType main, Grade grade)
    {
        var c = new PlayerCard();
        c.id = Guid.NewGuid().ToString("N");
        c.name = name;
        c.isPitcher = pitcher;

        if (main == AbilityType.None)
        {
            for (int i = 0; i < 3; i++) { c.abilities[i] = AbilityType.None; c.grades[i] = Grade.Rookie; }
            return c;
        }

        c.abilities[0] = main;
        c.grades[0] = grade;
        int k = 1;
        foreach (var t in AbilitySet(pitcher))
        {
            if (t == main) continue;
            c.abilities[k] = t;
            c.grades[k] = Grade.Rookie;
            k++;
        }
        return c;
    }

    // 카드 등급 = 주 능력 등급
    public Grade CardGrade { get { return MainGrade; } }
}
