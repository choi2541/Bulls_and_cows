using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 내가 투수일 때의 타석 (내가 정한 비밀 숫자를 AI가 맞힌다)
public class PitcherTurn : AtBat
{
    public string Secret { get; private set; }
    public bool SecretSet { get; private set; }
    public readonly bool allowDuplicate;    // 이번 타석에 같은 숫자 한 쌍을 써도 되나 (제구)
    public readonly float smartness;
    readonly float hitChance;

    readonly List<string> guesses = new List<string>();
    readonly List<int> strikesList = new List<int>();
    readonly List<int> balls = new List<int>();

    // controlUsesLeft: 내 제구 투수가 이번 경기에 같은 숫자를 더 쓸 수 있나
    // pitcherPenalty: 내 투수가 지치거나 흔들리면 AI가 더 잘 맞힌다
    public PitcherTurn(PlayerCard aiBatter, PlayerCard myPitcher, float baseSmartness, bool controlUsesLeft, int pitcherPenalty = 0)
        : base(aiBatter, myPitcher, pitcherPenalty)
    {
        hitChance = Balance.AIHit + 8f * pitcherPenalty;
        allowDuplicate = E.control && controlUsesLeft;
        float s = baseSmartness + Balance.AISmartAdd + 0.1f * pitcherPenalty + AbilityRules.SmartnessBonus(E) - AbilityRules.SmartnessPenalty(E);
        smartness = Mathf.Clamp(s, 0.2f, 0.95f);
    }

    // 비밀 숫자 정하기. 문제가 있으면 안내 문구, 괜찮으면 null
    public string TrySetSecret(string s)
    {
        if (SecretSet) return null;
        if (s.Length != Balance.Digits) return "4자리를 입력하세요!";
        int distinct = s.Distinct().Count();
        if (!allowDuplicate && distinct < Balance.Digits)
            return E.control ? "제구: 이번 경기 같은 숫자 사용 횟수를 다 썼어요!" : "같은 숫자는 쓸 수 없어요!";
        if (allowDuplicate && distinct < Balance.Digits - 1) return "제구: 같은 숫자는 한 쌍만 가능해요!";
        Secret = s;
        SecretSet = true;
        UsedDuplicate = distinct < Balance.Digits;
        return null;
    }

    // AI가 한 번 추리 (또는 번트)
    public void Step()
    {
        if (!SecretSet || Over || AwaitingRoulette) return;

        if (CanBunt && Tries == 2 && Rules.Percent(Balance.AIBuntChance))
        {
            Bunt("AI");
            return;
        }

        // AI도 상대가 제구 투수라는 건 알고 있어서 같은 숫자 가능성을 염두에 둔다
        string guess = AILogic.GuessNext(guesses, strikesList, balls, E.control, smartness);
        int s, b;
        Rules.CalcSB(guess, Secret, out s, out b);
        guesses.Add(guess);
        strikesList.Add(s);
        balls.Add(b);
        Tries++;

        string who = "AI " + guess;
        if (s >= 2)
        {
            EndByContact(s, hitChance);
            AddLine(who, s, b, ResultText);
            return;
        }

        if (s == 1)
        {
            if (E.noCut)
            {
                PureStrike();
                AddLine(who, s, b, "헛스윙 (파워: 커트 불가)");
            }
            else if (IsLastTry)
            {
                string outText = Rules.SwingOutText(Strikes);
                AddLine(who, s, b, "스윙  " + outText);
                End(ResultKind.Out, outText);
                return;
            }
            else
            {
                AddLine(who, s, b, "커트 (파울)");
                Cut();
            }
        }
        else if (b > 0)
        {
            Balls++;
            AddLine(who, s, b, "볼");
        }
        else
        {
            PureStrike();
            AddLine(who, s, b, "스트라이크");
        }

        CheckEnd();
    }
}
