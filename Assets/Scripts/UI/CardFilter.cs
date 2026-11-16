using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 선수 목록 정렬/필터 (선수 탭, 구단 편성에서 같이 쓴다)
public class CardFilter
{
    public int sort;                            // 0 이름순, 1 등급순, 2 능력순
    public bool desc;                           // 내림차순
    public int grade = -1;                      // -1 전체, 0~4 등급
    public AbilityType ability = AbilityType.None; // None = 전체
    public bool hideEntry;                      // 출전 중인 선수 숨기기

    static readonly string[] SortNames = { "이름순", "등급순", "능력순" };

    public static readonly AbilityType[] BatterAbilities = { AbilityType.Contact, AbilityType.Power, AbilityType.Speed };
    public static readonly AbilityType[] PitcherAbilities = { AbilityType.Velocity, AbilityType.Control, AbilityType.Movement };
    public static readonly AbilityType[] AllAbilities =
        { AbilityType.Contact, AbilityType.Power, AbilityType.Speed, AbilityType.Velocity, AbilityType.Control, AbilityType.Movement };

    public List<PlayerCard> Apply(IEnumerable<PlayerCard> src)
    {
        var q = src.Where(c => grade < 0 || (int)c.CardGrade == grade)
                   .Where(c => ability == AbilityType.None || c.Has(ability))
                   .Where(c => !hideEntry || !Team.InEntry(c.id));

        var byName = StringComparer.Ordinal;   // 한글은 이 순서가 가나다순
        IOrderedEnumerable<PlayerCard> o;
        if (sort == 1)
        {
            // 등급순: 등급 → 이름(가나다)
            o = desc ? q.OrderByDescending(c => (int)c.CardGrade) : q.OrderBy(c => (int)c.CardGrade);
            o = o.ThenBy(c => c.name, byName);
        }
        else if (sort == 2)
        {
            // 능력순: 주 능력 → 이름 → 등급
            o = desc ? q.OrderByDescending(c => (int)c.MainAbility) : q.OrderBy(c => (int)c.MainAbility);
            o = o.ThenBy(c => c.name, byName).ThenBy(c => (int)c.CardGrade);
        }
        else
        {
            // 이름순: 이름(가나다) → 같은 이름은 등급 오름차순
            o = desc ? q.OrderByDescending(c => c.name, byName).ThenByDescending(c => (int)c.CardGrade)
                     : q.OrderBy(c => c.name, byName).ThenBy(c => (int)c.CardGrade);
        }
        return o.ThenBy(c => c.isPitcher).ThenBy(c => c.dual).ThenBy(c => c.id, byName).ToList();
    }

    // 필터 줄 만들기. abilities = 고를 수 있는 능력 목록. 바뀌면 onChange (화면 다시 그리기)
    public void BuildBar(Transform parent, float y, AbilityType[] abilities, bool showHideEntry, Action onChange)
    {
        if (ability != AbilityType.None && Array.IndexOf(abilities, ability) < 0) ability = AbilityType.None;

        int n = showHideEntry ? 5 : 4;
        float gap = 8f, total = 680f;
        float w = (total - gap * (n - 1)) / n;
        float x0 = 360 - total / 2f + w / 2f;
        int k = 0;

        Btn(parent, "Sort", SortNames[sort], x0 + (w + gap) * k++, y, w, () => { sort = (sort + 1) % SortNames.Length; onChange(); });
        Btn(parent, "Dir", desc ? "내림차순" : "오름차순", x0 + (w + gap) * k++, y, w, () => { desc = !desc; onChange(); });

        string g = grade < 0 ? "등급 전체" : Names.GradeName((Grade)grade);
        var gb = Btn(parent, "Grade", g, x0 + (w + gap) * k++, y, w, () => { grade = grade >= 4 ? -1 : grade + 1; onChange(); });
        if (grade >= 0) UIKit.SetStyle(gb, true);

        string a = ability == AbilityType.None ? "능력 전체" : Names.Ability(ability);
        var ab = Btn(parent, "Ability", a, x0 + (w + gap) * k++, y, w, () =>
        {
            int i = Array.IndexOf(abilities, ability);         // 전체(-1) → 0 → 1 → ... → 전체
            ability = i + 1 >= abilities.Length ? AbilityType.None : abilities[i + 1];
            onChange();
        });
        if (ability != AbilityType.None) UIKit.SetStyle(ab, true);

        if (showHideEntry)
        {
            var hb = Btn(parent, "Hide", "출전 숨김", x0 + (w + gap) * k++, y, w, () => { hideEntry = !hideEntry; onChange(); });
            UIKit.SetStyle(hb, hideEntry);
        }
    }

    static Button Btn(Transform parent, string name, string label, float cx, float cy, float w, Action onClick)
    {
        return UIKit.Btn(parent, "Filter" + name, label, cx, cy, w, 50, 20, onClick);
    }
}
