// 게임 밸런스 숫자를 한곳에 모아둔 파일
// 숫자만 바꾸면 게임 전체에 바로 적용된다.
public static class Balance
{
    // ===== 타석 =====
    public const int Digits = 4;                // 숫자 자릿수
    public const int MaxTries = 5;              // 타석당 시도 횟수
    public const float DefaultTimeLimit = 20f;  // 기본 타이머(초) = 어려움 기준
    public const int WalkBalls = 5;             // 볼넷이 되는 볼 개수 (5번 다 볼이어야 볼넷)

    // ===== 난이도 (0 쉬움, 1 보통, 2 어려움) =====
    public static readonly string[] DifficultyNames = { "초급", "중급", "고급" };
    public static readonly float[] TimeLimitByDifficulty = { 0f, 30f, 20f };   // 0 = 타이머 없음
    public static readonly float[] AISmartAddByDifficulty = { -0.15f, 0f, 0.1f };
    public static readonly float[] AIHitByDifficulty = { 40f, 50f, 60f };
    public static readonly string[] DifficultyInfo =
    {
        "제한 시간 없음",
        "제한 시간 30초",
        "제한 시간 20초"
    };

    public static int Difficulty { get { return SaveSystem.Data == null ? 1 : UnityEngine.Mathf.Clamp(SaveSystem.Data.difficulty, 0, 2); } }
    public static float BaseTimeLimit { get { return TimeLimitByDifficulty[Difficulty]; } }
    public static float AIHit { get { return AIHitByDifficulty[Difficulty]; } }
    public static float AISmartAdd { get { return AISmartAddByDifficulty[Difficulty]; } }
    public const int MaxDuplicateWarnings = 3;  // 같은 숫자 다시 냈을 때 봐주는 횟수

    // ===== 판정 확률(%) =====
    public const float PlayerHitChance = 99f;   // 내가 2S 맞췄을 때 안타 확률 (프로토타입 값)
    public const float AIHitChance = 50f;       // AI가 2S 맞췄을 때 안타 확률
    public static readonly float[] HomeRunChanceByTry = { 70f, 50f, 30f, 25f, 20f }; // 4S를 몇 번째에 맞췄나

    // ===== AI =====
    public const float AISmartness = 0.55f;      // 0.5(허당) ~ 0.9(천재)
    public const float AIGuessDelay = 1f;       // AI가 한 번 추리하는 데 걸리는 시간(초)
    public const float AIBuntChance = 30f;      // 주루 AI가 3번째 시도에서 번트를 댈 확률

    // ===== 경기 =====
    public const int Innings = 3;               // 정규 이닝
    public const int ExtraInnings = 1;          // 연장 (무사 2루 승부치기)
    public const int MercyRunDiff = 5;          // 콜드게임 점수 차
    public const float ResultDelay = 2f;        // 타석 결과 보여주는 시간(초)
    public const float ChangeDelay = 3f;        // 공수교대 화면 시간(초)
    public const float MatchupShowTime = 1.4f;  // 타석 상성 화면 시간(초)

    // ===== 코인 =====
    public const int StartCoins = 20;
    public const int PracticeWinCoins = 1;
    public const int PracticeDrawCoins = 0;
    public const int StoryWinCoins = 3;
    public const int StoryFirstClearBonus = 5;
    public const int StoryFinalBonus = 20;      // 결승 첫 우승 보너스
    public const int TowerCoins = 2;
    public const int TowerMilestoneCoins = 5;   // 5층마다 추가

    // ===== 뽑기 =====
    public const int CardsPerPack = 10;
    public const int PackCost = 10;
    public const int PremiumPackCost = 30;
    // 등급 확률(%): 루키, 백업, 주전, 올스타, 레전드
    public static readonly float[] PackOdds = { 45f, 30f, 17f, 6.5f, 1.5f };
    public static readonly float[] PremiumPackOdds = { 0f, 40f, 40f, 15f, 5f };
    public const float PitcherRatio = 0.3f;     // 뽑기에서 투수가 나올 확률

    // ===== 훈련 =====
    public const int TrainCost = 3;             // 1단계 올리는 데 드는 코인
    public const int MaxTrainTotal = 3;         // 선수 한 명당 총 훈련 단계
    public const int MaxTrainPerAbility = 2;    // 능력 하나당 최대 훈련 단계
    public const Grade TrainCap = Grade.AllStar;// 훈련으로는 올스타까지만

    // ===== 합성 (%) =====
    public const float FusionGreat = 10f;       // 대성공: 주 능력 +1, 부 능력 하나 +1
    public const float FusionSuccess = 50f;     // 성공: 주 능력 +1
    public const float FusionFail = 30f;        // 실패: 변화 없음
    // 나머지 10% = 하락: 주 능력 -1 (루키는 하락 없음)

    // ===== 일일 퀘스트 =====
    public const int QuestPlayCoins = 2;
    public const int QuestHitsCoins = 3;
    public const int QuestHitsGoal = 5;
    public const int QuestWinCoins = 3;
}
