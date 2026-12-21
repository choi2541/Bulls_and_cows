// 경기 결과 정리 (보상, 진행도, 전적, 퀘스트)
public class ResultInfo
{
    public bool win;
    public bool draw;
    public int coins;
    public bool firstClear;       // 스토리 경기를 처음 이겼나
    public bool storyComplete;    // 결승을 처음 이겼나
    public string note = "";
    public bool seasonOver;       // 감독 모드: 시즌이 끝났나
}

public static class Rewards
{
    public static ResultInfo Apply(MatchState s, int myHits)
    {
        var d = SaveSystem.Data;
        var r = new ResultInfo();
        r.win = s.MyScore > s.AiScore;
        r.draw = s.MyScore == s.AiScore;

        if (r.win) d.wins++;
        else if (r.draw) d.draws++;
        else d.losses++;

        switch (MatchSetup.mode)
        {
            case MatchMode.Practice:
                r.coins = r.win ? Balance.PracticeWinCoins : (r.draw ? Balance.PracticeDrawCoins : 0);
                break;

            case MatchMode.Story:
                if (r.win)
                {
                    r.coins = Balance.StoryWinCoins;
                    if (MatchSetup.stageIndex >= d.storyCleared)
                    {
                        r.firstClear = true;
                        r.coins += Balance.StoryFirstClearBonus;
                        d.storyCleared = MatchSetup.stageIndex + 1;
                        if (d.storyCleared >= StoryData.Stages.Length)
                        {
                            r.storyComplete = true;
                            r.coins += Balance.StoryFinalBonus;
                        }
                        r.note = "첫 클리어 보너스!";
                    }
                }
                else r.note = r.draw ? "비겼다... 이겨야 다음으로 갈 수 있어요" : "다시 도전해서 이기자!";
                break;

            case MatchMode.Manager:
                if (r.win) r.coins = Balance.StoryWinCoins;
                string msg;
                r.seasonOver = Manager.AfterMatch(r.win, r.draw, out msg);
                r.note = msg;
                break;

            case MatchMode.Tower:
                if (r.win)
                {
                    int f = MatchSetup.towerFloor;
                    r.coins = Balance.TowerCoins + (f % 5 == 0 ? Balance.TowerMilestoneCoins : 0);
                    if (f >= d.towerFloor) d.towerFloor = f + 1;
                    if (f > d.towerBest) d.towerBest = f;
                    r.note = f + "층 돌파!";
                }
                else r.note = MatchSetup.towerFloor + "층에서 막혔다...";
                break;
        }

        d.coins += r.coins;
        QuestSystem.RecordGame(myHits, r.win);
        SaveSystem.Save();
        return r;
    }
}
