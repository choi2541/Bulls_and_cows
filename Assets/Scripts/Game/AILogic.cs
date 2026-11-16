using System.Collections.Generic;
using UnityEngine;

// AI가 숫자를 추리하는 방법
// 정답이 될 수 있는 후보를 전부 들고 있다가, 지난 결과와 안 맞는 후보를 지워나간다.
// 사람처럼 보이게: 오래된 기록은 가끔 까먹고, 15%는 직감으로 엉뚱한 숫자를 낸다.
public static class AILogic
{
    static List<string> allNoDup;
    static List<string> allWithDup;

    public static string GuessNext(List<string> guesses, List<int> strikes, List<int> balls, bool allowDuplicate, float smartness)
    {
        var candidates = new List<string>(AllCandidates(allowDuplicate));
        int n = guesses.Count;

        for (int i = 0; i < n; i++)
        {
            // 최근 기록일수록 잘 기억함
            float recency = n <= 1 ? 1f : (float)(i + 1) / n;
            float useRate = Mathf.Lerp(smartness * 0.5f, smartness, recency);
            if (Random.value >= useRate) continue;

            string g = guesses[i];
            int s0 = strikes[i], b0 = balls[i];
            candidates.RemoveAll(c =>
            {
                int s, b;
                Rules.CalcSB(g, c, out s, out b);
                return s != s0 || b != b0;
            });
        }

        // 이미 냈던 숫자는 다시 안 냄
        candidates.RemoveAll(c => guesses.Contains(c));

        if (candidates.Count == 0 || Random.value < 0.15f)
            return RandomGuess(allowDuplicate, guesses);

        return candidates[Random.Range(0, candidates.Count)];
    }

    static List<string> AllCandidates(bool allowDuplicate)
    {
        if (allowDuplicate && allWithDup != null) return allWithDup;
        if (!allowDuplicate && allNoDup != null) return allNoDup;

        var list = new List<string>();
        for (int i = 0; i < 10000; i++)
        {
            string s = i.ToString("D4");
            if (!allowDuplicate && HasDuplicate(s)) continue;
            list.Add(s);
        }
        if (allowDuplicate) allWithDup = list; else allNoDup = list;
        return list;
    }

    static bool HasDuplicate(string s)
    {
        var set = new HashSet<char>(s);
        return set.Count < s.Length;
    }

    static string RandomGuess(bool allowDuplicate, List<string> used)
    {
        var all = AllCandidates(allowDuplicate);
        for (int t = 0; t < 50; t++)
        {
            string s = all[Random.Range(0, all.Count)];
            if (!used.Contains(s)) return s;
        }
        return all[Random.Range(0, all.Count)];
    }
}
