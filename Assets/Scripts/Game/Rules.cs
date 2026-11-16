using System.Collections.Generic;
using UnityEngine;

// 숫자야구 판정 규칙 모음 (화면과 상관없는 순수 계산)
// 타자(나)와 AI 타석이 같은 규칙을 공유한다.
public static class Rules
{
    // 스트라이크/볼 계산. 정답에 같은 숫자가 두 번 있어도 정확하게 센다.
    // ballDigits를 넘기면 볼의 원인이 된 숫자를 담아준다.
    public static void CalcSB(string guess, string target, out int strike, out int ball, List<char> ballDigits = null)
    {
        strike = 0;
        ball = 0;
        var count = new Dictionary<char, int>();
        foreach (char c in target)
        {
            if (!count.ContainsKey(c)) count[c] = 0;
            count[c]++;
        }

        bool[] matched = new bool[guess.Length];
        for (int i = 0; i < guess.Length; i++)
        {
            if (guess[i] == target[i])
            {
                strike++;
                matched[i] = true;
                count[guess[i]]--;
            }
        }

        for (int i = 0; i < guess.Length; i++)
        {
            if (matched[i]) continue;
            char c = guess[i];
            if (count.ContainsKey(c) && count[c] > 0)
            {
                ball++;
                count[c]--;
                if (ballDigits != null) ballDigits.Add(c);
            }
        }
    }

    // 정답 만들기. allowOneDuplicate면 숫자 하나가 두 번 들어간다 (제구 능력)
    public static string GenerateAnswer(bool allowOneDuplicate)
    {
        var digits = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Shuffle(digits);

        var picked = new List<int>();
        if (allowOneDuplicate)
        {
            picked.Add(digits[0]); picked.Add(digits[1]); picked.Add(digits[2]); picked.Add(digits[0]);
            Shuffle(picked);
        }
        else
        {
            for (int i = 0; i < Balance.Digits; i++) picked.Add(digits[i]);
        }

        string s = "";
        foreach (int d in picked) s += d.ToString();
        return s;
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int r = Random.Range(i, list.Count);
            T tmp = list[i]; list[i] = list[r]; list[r] = tmp;
        }
    }

    public static bool Percent(float chance)
    {
        return Random.Range(0f, 100f) < chance;
    }

    // 마지막 스윙이 아웃일 때 아웃 종류. 2스트라이크일 때만 삼진이 가능하다.
    public static string SwingOutText(int strikeCount)
    {
        if (strikeCount >= 2)
        {
            int r = Random.Range(0, 3);
            return r == 0 ? "삼진 아웃" : (r == 1 ? "플라이 아웃" : "땅볼 아웃");
        }
        return Random.Range(0, 2) == 0 ? "플라이 아웃" : "땅볼 아웃";
    }

    // 2S: 안타 판정
    public static ResultKind RollHit(float chance)
    {
        return Percent(chance) ? ResultKind.Single : ResultKind.Out;
    }

    // 3S: 3번째 시도 안이면 장타 가능, 그 뒤는 단타 또는 범타
    public static ResultKind RollExtraBase(int tries)
    {
        float roll = Random.Range(0f, 100f);
        if (tries <= 3)
        {
            if (roll < 25f) return ResultKind.Triple;
            if (roll < 55f) return ResultKind.Double;
            return ResultKind.Single;
        }
        return roll < 60f ? ResultKind.Single : ResultKind.Out;
    }

    // 4S: 몇 번째에 맞췄는지에 따라 홈런 확률. 실패하면 2루타/안타/플라이 아웃
    // shift: 홈런 표 칸 이동 (+1이면 한 단계 낮은 확률)
    public static ResultKind RollHomeRun(int tries, int shift, float bonus, bool legendFirst)
    {
        int idx = Mathf.Clamp(tries - 1 + shift, 0, Balance.HomeRunChanceByTry.Length - 1);
        float chance = Balance.HomeRunChanceByTry[idx] + bonus;
        if (legendFirst && tries == 1) chance = 99f;
        if (chance > 99f) chance = 99f;

        if (Percent(chance)) return ResultKind.HomeRun;

        float sub = Random.Range(0f, 100f);
        if (sub < 45f) return ResultKind.Double;
        if (sub < 70f) return ResultKind.Single;
        return ResultKind.Out;
    }

    // 운명의 룰렛 8칸. 타석 내용에 따라 칸이 바뀐다.
    public static List<ResultKind> BuildRouletteWheel(int cuts, int pureStrikes, bool power, List<string> notes)
    {
        var wheel = new List<ResultKind>
        {
            ResultKind.Out, ResultKind.Single, ResultKind.Out, ResultKind.Double,
            ResultKind.Out, ResultKind.Single, ResultKind.Walk, ResultKind.Out
        };

        if (cuts >= 2)
        {
            Replace(wheel, ResultKind.Out, ResultKind.Walk);
            if (notes != null) notes.Add("커트 2번 이상: 아웃 1칸이 볼넷으로");
        }
        if (pureStrikes >= 2)
        {
            Replace(wheel, ResultKind.Single, ResultKind.Out);
            if (notes != null) notes.Add("헛스윙 2번 이상: 안타 1칸이 아웃으로");
        }
        if (power)
        {
            Replace(wheel, ResultKind.Out, ResultKind.HomeRun);
            if (notes != null) notes.Add("파워 타자: 아웃 1칸이 홈런으로");
        }
        return wheel;
    }

    static void Replace(List<ResultKind> wheel, ResultKind from, ResultKind to)
    {
        int i = wheel.IndexOf(from);
        if (i >= 0) wheel[i] = to;
    }
}
