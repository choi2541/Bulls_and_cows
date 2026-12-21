using System;
using System.Collections.Generic;
using UnityEngine;

// 언어 설정 (한국어 / 일본어)
// 코드 안의 글자는 한국어로 그대로 두고, 화면에 보여줄 때만 일본어로 바꾼다.
// 바꾸는 표(한국어 → 일본어)는 LocJa.cs에 있다. 긴 문장부터 찾아서 바꾼다.
public static class Loc
{
    public const string Korean = "ko";
    public const string Japanese = "ja";

    public static string Lang = Korean;
    public static bool IsJapanese { get { return Lang == Japanese; } }

    static List<KeyValuePair<string, string>> sorted;               // 긴 문장 순서로 정렬한 표
    static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

    public static void Load()
    {
        Lang = PlayerPrefs.GetString("lang", Korean);
    }

    public static void SetLang(string lang)
    {
        Lang = lang;
        PlayerPrefs.SetString("lang", lang);
        PlayerPrefs.Save();
        cache.Clear();
    }

    // 화면에 보여줄 글자로 바꾸기
    public static string Tr(string s)
    {
        if (!IsJapanese || string.IsNullOrEmpty(s) || !HasHangul(s)) return s;

        string done;
        if (cache.TryGetValue(s, out done)) return done;

        if (sorted == null) BuildTable();
        string r = s;
        foreach (var kv in sorted)
        {
            if (r.IndexOf(kv.Key, StringComparison.Ordinal) >= 0) r = r.Replace(kv.Key, kv.Value);
            if (!HasHangul(r)) break;
        }

        if (cache.Count > 4000) cache.Clear();
        cache[s] = r;
        return r;
    }

    static void BuildTable()
    {
        sorted = new List<KeyValuePair<string, string>>();
        var t = LocJa.Table;
        for (int i = 0; i + 1 < t.Length; i += 2)
            sorted.Add(new KeyValuePair<string, string>(t[i], t[i + 1]));
        sorted.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
    }

    static bool HasHangul(string s)
    {
        foreach (char c in s)
            if (c >= '가' && c <= '힣') return true;
        return false;
    }
}
