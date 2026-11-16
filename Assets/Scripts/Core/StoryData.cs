using System.Collections.Generic;

// 대사 한 줄
public class Line
{
    public string speaker;
    public string text;
    public Line(string speaker, string text) { this.speaker = speaker; this.text = text; }
}

// 스토리 경기 하나 (상대 학교)
public class Stage
{
    public string round;            // 예선1, 32강 ...
    public string school;
    public string concept;          // 팀 컨셉
    public string tip;              // 상성 힌트
    public AbilityType[] batters;   // 상대 타자들이 가질 수 있는 능력
    public AbilityType[] pitchers;  // 상대 투수들이 가질 수 있는 능력
    public Grade minGrade, maxGrade;
    public Grade aceGrade;          // 선발 투수 등급
    public float smartness;         // AI 추리 실력
    public Line[] before;
    public Line[] after;
}

// 스토리: 폐부 위기의 야구부가 전국 고교 대회 우승까지
// 학교 이름·대사는 마음대로 바꿔도 된다.
public static class StoryData
{
    public const string MySchool = "새싹고";      // 우리 학교 (임시 이름)
    public const string Friend = "소꿉친구";
    public const string Me = "나";
    public const string Coach = "감독님";

    static readonly AbilityType N = AbilityType.None;
    static readonly AbilityType Con = AbilityType.Contact;
    static readonly AbilityType Pow = AbilityType.Power;
    static readonly AbilityType Spd = AbilityType.Speed;
    static readonly AbilityType Vel = AbilityType.Velocity;
    static readonly AbilityType Ctl = AbilityType.Control;
    static readonly AbilityType Mov = AbilityType.Movement;

    public static readonly Line[] Prologue =
    {
        new Line("", "봄. " + MySchool + " 입학식이 끝난 오후."),
        new Line(Friend, "야... 들었어?"),
        new Line(Friend, "우리 야구부, 이번 대회에서 성적 못 내면 없어진대."),
        new Line(Me, "뭐? 진짜야?"),
        new Line(Friend, "부원도 우리 둘이랑... 겨우 숫자만 채운 신입들뿐이고."),
        new Line(Me, "그럼 이기면 되잖아. 전국 우승하면 아무도 못 없애겠지!"),
        new Line(Friend, "...역시 너다. 좋아, 해보자!"),
        new Line(Coach, "잘 들어라. 우리 야구는 상대 투수가 숨긴 4자리 숫자를 추리해서 치는 거다."),
        new Line(Coach, "숫자와 자리가 맞으면 스트라이크(S), 숫자만 맞으면 볼(B)."),
        new Line(Coach, "2S부터는 공을 맞힌 거다. 많이 맞힐수록, 빨리 맞힐수록 장타가 된다!"),
        new Line(Coach, "그리고 수비 땐 너희가 숫자를 숨기고, 상대가 추리하는 걸 막아야 한다."),
        new Line(Coach, "선수마다 능력이 있다. 보(파워/구위)는 바위(컨택/제구)를, 바위는 가위(주루/구속)를, 가위는 보를 이긴다."),
        new Line(Friend, "구단 탭에서 라인업을 짜고, 뽑기로 새 부원도 모을 수 있어!"),
        new Line(Me, "좋아. 목표는 전국 우승이다!")
    };

    public static readonly Line[] Ending =
    {
        new Line("", "결승전이 끝났다. 전광판에 " + MySchool + "의 이름이 빛난다."),
        new Line(Friend, "우리가... 우승이야!!"),
        new Line(Coach, "잘했다. 교장 선생님께서 야구부는 계속된다고 하셨다."),
        new Line(Me, "봤지? 우리가 해냈어!"),
        new Line(Friend, "다음엔 2연패다. 무한의 탑에서 계속 실력 키우자!"),
        new Line("", "- 스토리 완료! 고마워요 -")
    };

    public static readonly Stage[] Stages =
    {
        new Stage
        {
            round = "예선 1", school = "시금치고", concept = "오합지졸",
            tip = "능력 없는 팀이야. 추리 연습한다고 생각하자!",
            batters = new[] { N }, pitchers = new[] { N },
            minGrade = Grade.Rookie, maxGrade = Grade.Rookie, aceGrade = Grade.Rookie, smartness = 0.3f,
            before = new[]
            {
                new Line(Friend, "첫 상대는 시금치고. 우리처럼 겨우 팀을 꾸린 학교래."),
                new Line(Me, "첫 경기부터 지면 끝이야. 가자!")
            },
            after = new[] { new Line(Friend, "첫 승리다! 이 기세로 가자!") }
        },
        new Stage
        {
            round = "예선 2", school = "멸치수산고", concept = "번트 스몰볼",
            tip = "발 빠른 주루 타자가 많아. 제구 투수는 주루에 강해!",
            batters = new[] { Spd, Spd, N }, pitchers = new[] { N, Ctl },
            minGrade = Grade.Rookie, maxGrade = Grade.Backup, aceGrade = Grade.Backup, smartness = 0.35f,
            before = new[]
            {
                new Line(Friend, "멸치수산고는 번트를 엄청 대는 팀이야."),
                new Line(Coach, "주루 타자는 제구 투수가 잡는다. 라인업을 확인해라.")
            },
            after = new[] { new Line(Me, "예선 통과! 이제 본선이다!") }
        },
        new Stage
        {
            round = "32강", school = "갈치고", concept = "컨택 정교야구",
            tip = "컨택 타자 위주야. 컨택에는 구위 투수가 강해!",
            batters = new[] { Con, Con, N }, pitchers = new[] { Ctl, N },
            minGrade = Grade.Backup, maxGrade = Grade.Backup, aceGrade = Grade.Starter, smartness = 0.4f,
            before = new[]
            {
                new Line(Friend, "갈치고 타자들은 숫자를 귀신같이 맞힌대."),
                new Line(Coach, "기교파는 힘으로 누른다. 구위 투수를 내보내라.")
            },
            after = new[] { new Line(Friend, "본선 첫 승! 우리 진짜 강해지고 있어!") }
        },
        new Stage
        {
            round = "16강", school = "삼치상고", concept = "구속 원맨 에이스",
            tip = "에이스가 구속 투수야. 타이머가 짧아! 컨택 타자로 맞서자.",
            batters = new[] { N, Pow }, pitchers = new[] { Vel },
            minGrade = Grade.Backup, maxGrade = Grade.Starter, aceGrade = Grade.AllStar, smartness = 0.45f,
            before = new[]
            {
                new Line(Me, "삼치상고 에이스... 공이 엄청 빠르다던데."),
                new Line(Coach, "생각할 시간이 짧을 거다. 빠른 공엔 컨택이 답이다.")
            },
            after = new[] { new Line(Friend, "그 에이스를 이겼어! 8강이다!") }
        },
        new Stage
        {
            round = "8강", school = "고등어고", concept = "파워 타선 강호",
            tip = "파워 타자들이 홈런을 노려. 파워에는 구속 투수가 강해!",
            batters = new[] { Pow, Pow, Con }, pitchers = new[] { N, Mov },
            minGrade = Grade.Starter, maxGrade = Grade.Starter, aceGrade = Grade.Starter, smartness = 0.5f,
            before = new[]
            {
                new Line(Friend, "고등어고는 한 방이 무서운 팀이야."),
                new Line(Coach, "풀스윙은 빠른 공에 늦는다. 구속 투수로 막아라.")
            },
            after = new[] { new Line(Me, "4강이다! 여기까지 올 줄 누가 알았겠어!") }
        },
        new Stage
        {
            round = "4강", school = "도라지고", concept = "제구+구위 철벽 마운드",
            tip = "투수가 강한 팀이야. 제구엔 파워, 구위엔 주루로 뚫자!",
            batters = new[] { N, Con, Spd }, pitchers = new[] { Ctl, Mov },
            minGrade = Grade.Starter, maxGrade = Grade.AllStar, aceGrade = Grade.AllStar, smartness = 0.55f,
            before = new[]
            {
                new Line(Friend, "도라지고 투수진은 대회 최고래. 점수 내기 힘들 거야."),
                new Line(Coach, "상성을 생각해서 타순을 짜라. 그게 이기는 길이다.")
            },
            after = new[] { new Line(Friend, "결승이야... 진짜 결승이라고!") }
        },
        new Stage
        {
            round = "결승", school = "참치명문고", concept = "육각형 최강 명문",
            tip = "모든 능력이 다 강한 최강팀! 상성과 라인업이 전부야.",
            batters = new[] { Con, Pow, Spd }, pitchers = new[] { Vel, Ctl, Mov },
            minGrade = Grade.AllStar, maxGrade = Grade.Legend, aceGrade = Grade.Legend, smartness = 0.65f,
            before = new[]
            {
                new Line("", "결승전. 상대는 대회 10연패의 참치명문고."),
                new Line(Friend, "여기까지 왔어. 마지막이야."),
                new Line(Me, "야구부를 지키자. 가자!")
            },
            after = new Line[0]
        }
    };

    // 무한의 탑: 층이 올라갈수록 AI가 똑똑해지고 등급이 높아진다
    public static Stage TowerFloor(int floor)
    {
        var allBat = new[] { N, Con, Pow, Spd };
        var allPit = new[] { N, Vel, Ctl, Mov };
        int g = UnityEngine.Mathf.Clamp((floor - 1) / 3, 0, 4);
        return new Stage
        {
            round = floor + "층", school = "탑 " + floor + "층 수비대", concept = "무한의 탑",
            tip = "층이 올라갈수록 상대가 강해져요",
            batters = allBat, pitchers = allPit,
            minGrade = (Grade)UnityEngine.Mathf.Max(0, g - 1), maxGrade = (Grade)g, aceGrade = (Grade)g,
            smartness = UnityEngine.Mathf.Min(0.8f, 0.3f + 0.02f * floor),
            before = new Line[0], after = new Line[0]
        };
    }
}
