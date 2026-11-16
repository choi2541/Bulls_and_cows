using System.Linq;
using UnityEngine;

public enum FusionOutcome { Great, Success, Fail, Down }

// 훈련과 합성
public static class CardOps
{
    // ===== 훈련 =====

    // 훈련 가능하면 null, 안 되면 이유
    public static string TrainBlock(PlayerCard c, int index, int coins)
    {
        if (c.abilities[index] == AbilityType.None) return "능력이 없는 선수예요";
        if (c.TrainedTotal >= Balance.MaxTrainTotal) return "훈련 한도(" + Balance.MaxTrainTotal + "단계)를 다 썼어요";
        if (c.trained[index] >= Balance.MaxTrainPerAbility) return "이 능력은 " + Balance.MaxTrainPerAbility + "단계까지만 훈련돼요";
        if (c.grades[index] >= Balance.TrainCap) return "훈련으로는 올스타까지만 올릴 수 있어요";
        if (coins < Balance.TrainCost) return "코인이 부족해요 (" + Balance.TrainCost + "코인)";
        return null;
    }

    // 훈련. 부 능력이 주 능력보다 높아지면 선수 유형이 바뀐다 (전직)
    public static string Train(PlayerCard c, int index)
    {
        AbilityType before = c.MainAbility;
        c.grades[index]++;
        c.trained[index]++;
        string msg = Names.Ability(c.abilities[index]) + " " + Names.GradeName(c.grades[index]) + "(으)로 성장!";
        if (c.MainAbility != before) msg += "\n전직! 이제 " + Names.Ability(c.MainAbility) + " " + c.RoleName;
        return msg;
    }

    // ===== 합성 =====

    // 합성 가능하면 null, 안 되면 이유
    public static string FuseBlock(PlayerCard baseCard, PlayerCard material)
    {
        if (baseCard == null || material == null || baseCard == material) return "재료를 고르세요";
        if (baseCard.Key != material.Key) return "같은 선수끼리만 합성할 수 있어요";
        if (baseCard.CardGrade != material.CardGrade) return "같은 등급끼리만 합성할 수 있어요";
        if (baseCard.MainAbility == AbilityType.None) return "능력이 없는 선수는 합성할 수 없어요";
        if (baseCard.CardGrade == Grade.Legend)
        {
            if (baseCard.dual) return "이미 듀얼 레전드예요";
            if (baseCard.MainAbility == material.MainAbility) return "레전드는 주 능력이 다른 카드끼리만 합성돼요";
        }
        return null;
    }

    public static FusionOutcome RollOutcome()
    {
        float r = Random.Range(0f, 100f);
        if (r < Balance.FusionGreat) return FusionOutcome.Great;
        r -= Balance.FusionGreat;
        if (r < Balance.FusionSuccess) return FusionOutcome.Success;
        r -= Balance.FusionSuccess;
        if (r < Balance.FusionFail) return FusionOutcome.Fail;
        return FusionOutcome.Down;
    }

    // 합성 실행 (재료 카드는 호출한 쪽에서 지운다). 결과 문구를 돌려준다.
    public static string Fuse(PlayerCard baseCard, PlayerCard material, FusionOutcome outcome)
    {
        int main = baseCard.MainIndex;

        // 레전드 + 레전드 → 듀얼 레전드 도전
        if (baseCard.CardGrade == Grade.Legend)
        {
            switch (outcome)
            {
                case FusionOutcome.Great:
                case FusionOutcome.Success:
                    baseCard.dual = true;
                    baseCard.dualAbility = material.MainAbility;
                    return "듀얼 레전드 탄생!\n" + Names.Ability(baseCard.MainAbility) + " + " +
                           Names.Ability(material.MainAbility) + " 둘 다 레전드로 발동";
                case FusionOutcome.Fail:
                    return "실패... 변화 없음";
                default:
                    baseCard.grades[main] = Grade.AllStar;
                    return "하락! 레전드 > 올스타";
            }
        }

        switch (outcome)
        {
            case FusionOutcome.Great:
            {
                baseCard.grades[main]++;
                var subs = Enumerable.Range(0, 3).Where(i => i != main && baseCard.abilities[i] != AbilityType.None &&
                                                             baseCard.grades[i] < baseCard.grades[main] - 1).ToList();
                string extra = "";
                if (subs.Count > 0)
                {
                    int s = subs[Random.Range(0, subs.Count)];
                    baseCard.grades[s]++;
                    extra = "\n" + Names.Ability(baseCard.abilities[s]) + "도 " + Names.GradeName(baseCard.grades[s]) + "(으)로!";
                }
                return "대성공!! " + Names.GradeName(baseCard.grades[main]) + " 승급" + extra;
            }
            case FusionOutcome.Success:
                baseCard.grades[main]++;
                return "성공! " + Names.GradeName(baseCard.grades[main]) + " 승급";
            case FusionOutcome.Fail:
                return "실패... 변화 없음";
            default:
                if (baseCard.grades[main] == Grade.Rookie) return "하락할 뻔했지만 루키라서 무사!";
                baseCard.grades[main]--;
                return "하락! " + Names.GradeName(baseCard.grades[main] + 1) + " > " + Names.GradeName(baseCard.grades[main]);
        }
    }
}
