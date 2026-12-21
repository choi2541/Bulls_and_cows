using System;
using System.Collections.Generic;
using UnityEngine;

// 투수 컨디션: 체력과 멘탈 (한 경기 동안)
[Serializable]
public class PitcherCondition
{
    public string id;
    public float stamina = 100f;    // 체력: 공을 던질수록 줄어든다
    public float mental = 70f;      // 멘탈: 맞으면 줄고, 잡으면 오른다
    public bool retired;            // 교체되어 내려간 투수 (다시 못 나온다)

    public PitcherCondition() { }
    public PitcherCondition(string id) { this.id = id; }
}

public static class Condition
{
    public const float StaminaPerPitch = 2.5f;    // 공(시도) 하나당 체력
    public const float TiredLine = 50f;         // 이 아래면 지침 1단계
    public const float ExhaustedLine = 25f;     // 이 아래면 지침 2단계
    public const float ShakyLine = 35f;         // 멘탈이 이 아래면 흔들림
    public const float AIChangeStamina = 35f;   // AI 감독이 투수를 바꾸는 기준
    public const float AIChangeMental = 30f;

    // 컨디션 페널티: 투수 능력이 이만큼 단계 약해지고, 타자가 더 잘 친다
    public static int Penalty(PitcherCondition c)
    {
        if (c == null) return 0;
        int p = 0;
        if (c.stamina < ExhaustedLine) p += 2;
        else if (c.stamina < TiredLine) p += 1;
        if (c.mental < ShakyLine) p += 1;
        return p;
    }

    // 타석이 끝난 뒤 체력/멘탈 변화
    public static void AfterAtBat(PitcherCondition c, AtBat ab)
    {
        if (c == null || ab == null) return;
        c.stamina = Mathf.Max(0f, c.stamina - ab.Tries * StaminaPerPitch);

        float m = 0f;
        switch (ab.Result)
        {
            case ResultKind.HomeRun: m = -20f; break;
            case ResultKind.Triple:
            case ResultKind.Double: m = -12f; break;
            case ResultKind.Single: m = -8f; break;
            case ResultKind.Walk: m = -8f; break;
            case ResultKind.Out: m = ab.ResultText != null && ab.ResultText.Contains("삼진") ? 10f : 5f; break;
        }
        c.mental = Mathf.Clamp(c.mental + m, 0f, 100f);
    }

    public static string MentalWord(PitcherCondition c)
    {
        if (c.mental >= 70f) return "좋음";
        if (c.mental >= ShakyLine) return "보통";
        return "흔들림";
    }

    public static string Line(PitcherCondition c)
    {
        return "체력 " + Mathf.RoundToInt(c.stamina) + "   멘탈 " + MentalWord(c);
    }

    public static Color ColorOf(PitcherCondition c)
    {
        int p = Penalty(c);
        return p == 0 ? UIKitColors.Good : (p == 1 ? UIKitColors.Warn : UIKitColors.Bad);
    }

    // AI 감독: 지치거나 흔들리면 다음 투수로
    public static bool AIShouldChange(PitcherCondition c)
    {
        return c != null && (c.stamina < AIChangeStamina || c.mental < AIChangeMental);
    }
}

// 게임 로직 쪽에서 쓰는 색 (UI 없이도 컴파일되게 분리)
public static class UIKitColors
{
    public static readonly Color Good = new Color32(110, 220, 120, 255);
    public static readonly Color Warn = new Color32(255, 205, 70, 255);
    public static readonly Color Bad = new Color32(240, 90, 80, 255);
}
