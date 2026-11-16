using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 게임의 시작점. 씬에 이것 하나만 있으면 화면은 전부 코드로 만들어진다.
// (Tools > 숫자야구 > 메인 씬 만들기 메뉴가 이 오브젝트와 폰트 연결을 자동으로 해줌)
public class GameApp : MonoBehaviour
{
    [Tooltip("한글 TMP 폰트 (NanumGothic SDF)")]
    public TMP_FontAsset font;

    public static GameApp Instance { get; private set; }

    RectTransform root;
    GameObject current;
    CanvasScaler scaler;

    // 화면이 세로 비율(9:16)보다 넓으면 높이에, 좁으면 너비에 맞춘다 → 아래 탭바가 잘리지 않음
    void FitScreen()
    {
        if (scaler == null || Screen.height == 0) return;
        float aspect = (float)Screen.width / Screen.height;
        scaler.matchWidthOrHeight = aspect > (float)UIKit.W / UIKit.H ? 1f : 0f;
    }

    void Update() { FitScreen(); }

    // 게임을 끌 때 자동 저장 슬롯에 백업
    void OnApplicationQuit()
    {
        SaveSystem.SaveAutoSlot();
    }

    void Awake()
    {
        Instance = this;
        UIKit.Font = font;
        if (font == null)
            Debug.LogWarning("한글 폰트가 연결되지 않았어요. 메뉴 Tools > 숫자야구 > 메인 씬 만들기 를 다시 실행하세요.");

        Application.targetFrameRate = 60;
        SaveSystem.Load();
        QuestSystem.Refresh();
        BuildCanvas();
        ShowTitle();
    }

    void BuildCanvas()
    {
        var go = new GameObject("Canvas", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(UIKit.W, UIKit.H);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        this.scaler = scaler;
        FitScreen();

        go.AddComponent<GraphicRaycaster>();
        root = go.GetComponent<RectTransform>();

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    void Open(GameObject page)
    {
        if (current != null) Destroy(current);
        current = page;
    }

    // 지금 화면 위에 잠깐 띄우는 것 (팝업 등)
    public Transform Root { get { return root; } }

    // ===== 화면 이동 =====

    public void ShowTitle() { Open(TitleView.Build(root)); }
    public void ShowSelect() { Open(SelectView.Build(root)); }
    public void ShowMatch()
    {
        var saved = SaveSystem.Data.match;
        if (MatchSetup.resume == null && saved != null && saved.active)
        {
            // 새 경기를 시작하면 저장된 경기는 사라진다 → 한 번 물어본다
            UIKit.Popup(root, "저장된 경기가 있어요", saved.Summary() + "\n\n이 경기를 지우고 새 경기를 시작할까요?", "새 경기", () =>
            {
                SaveSystem.Data.match = new MatchSave();
                SaveSystem.Save();
                Open(MatchView.Build(root));
            }, "취소", () => ShowTab(0));
            return;
        }
        Open(MatchView.Build(root));
    }

    // 저장된 경기 이어하기
    public void ResumeMatch()
    {
        var saved = SaveSystem.Data.match;
        if (saved == null || !saved.active) { ShowTab(0); return; }
        MatchSetup.PrepareResume(saved);
        Open(MatchView.Build(root));
    }
    public void ShowResult(MatchState state, ResultInfo info) { Open(ResultView.Build(root, state, info)); }
    public void ShowStoryMap() { Open(StoryMapView.Build(root)); }
    public void ShowCardDetail(PlayerCard card) { Open(CardDetailView.Build(root, card)); }
    public void ShowDialogue(Line[] lines, Action onDone) { Open(DialogueView.Build(root, lines, onDone)); }

    // 0 홈, 1 구단, 2 선수, 3 뽑기, 4 설정
    public void ShowTab(int tab)
    {
        switch (tab)
        {
            case 1: Open(LineupView.Build(root)); break;
            case 2: Open(CardsView.Build(root)); break;
            case 3: Open(GachaView.Build(root)); break;
            case 4: Open(SettingsView.Build(root)); break;
            default: Open(HomeView.Build(root)); break;
        }
    }

    // ===== 모드 시작 =====

    public void StartStory()
    {
        if (!SaveSystem.Data.prologueSeen)
        {
            ShowDialogue(StoryData.Prologue, () =>
            {
                SaveSystem.Data.prologueSeen = true;
                SaveSystem.Save();
                ShowStoryMap();
            });
        }
        else ShowStoryMap();
    }

    // withDialogue: 경기 전 대사를 보여줄지
    public void StartStoryMatch(int index, bool withDialogue)
    {
        var stage = StoryData.Stages[index];
        Action go = () =>
        {
            MatchSetup.PrepareStory(index);
            ShowMatch();
        };
        if (withDialogue && stage.before.Length > 0) ShowDialogue(stage.before, go);
        else go();
    }

    public void AfterStoryWin(int index, bool storyComplete)
    {
        var stage = StoryData.Stages[index];
        Action toMap = () => ShowStoryMap();
        Action ending = storyComplete ? (Action)(() => ShowDialogue(StoryData.Ending, toMap)) : toMap;
        if (stage.after.Length > 0) ShowDialogue(stage.after, ending);
        else ending();
    }

    public void StartTower(int floor)
    {
        MatchSetup.PrepareTower(floor);
        ShowMatch();
    }
}
