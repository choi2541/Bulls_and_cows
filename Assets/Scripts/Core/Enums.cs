using UnityEngine;

// 능력 종류
public enum AbilityType
{
    None,       // 일반 (능력 없음)
    Contact,    // 컨택 (타자)
    Power,      // 파워 (타자)
    Speed,      // 주루 (타자)
    Velocity,   // 구속 (투수)
    Control,    // 제구 (투수)
    Movement    // 구위 (투수)
}

// 등급 (아래로 갈수록 강함)
public enum Grade
{
    Rookie,     // 루키
    Backup,     // 백업
    Starter,    // 주전
    AllStar,    // 올스타
    Legend      // 레전드
}

// 타석 결과 종류 (글자 대신 이걸로 판단해서 "홈런성" 같은 버그가 안 생김)
public enum ResultKind
{
    None,
    Out,
    Single,     // 안타
    Double,     // 2루타
    Triple,     // 3루타
    HomeRun,    // 홈런
    Walk        // 볼넷
}

// 한글 이름과 색
public static class Names
{
    public static string Ability(AbilityType t)
    {
        switch (t)
        {
            case AbilityType.Contact: return "컨택";
            case AbilityType.Power: return "파워";
            case AbilityType.Speed: return "주루";
            case AbilityType.Velocity: return "구속";
            case AbilityType.Control: return "제구";
            case AbilityType.Movement: return "구위";
            default: return "일반";
        }
    }

    public static string GradeName(Grade g)
    {
        switch (g)
        {
            case Grade.Backup: return "백업";
            case Grade.Starter: return "주전";
            case Grade.AllStar: return "올스타";
            case Grade.Legend: return "레전드";
            default: return "루키";
        }
    }

    public static Color GradeColor(Grade g)
    {
        switch (g)
        {
            case Grade.Backup: return new Color32(76, 175, 80, 255);
            case Grade.Starter: return new Color32(66, 133, 244, 255);
            case Grade.AllStar: return new Color32(171, 71, 188, 255);
            case Grade.Legend: return new Color32(255, 193, 7, 255);
            default: return new Color32(150, 150, 150, 255);
        }
    }

    public static string Result(ResultKind k)
    {
        switch (k)
        {
            case ResultKind.Single: return "안타!";
            case ResultKind.Double: return "2루타!";
            case ResultKind.Triple: return "3루타!!";
            case ResultKind.HomeRun: return "홈런!!!";
            case ResultKind.Walk: return "볼넷!";
            case ResultKind.Out: return "아웃";
            default: return "";
        }
    }
}
