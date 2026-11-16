using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: Tools > 숫자야구 > 메인 씬 만들기
// 빈 씬에 카메라와 GameApp을 놓고, 한글 폰트 연결, 빌드 목록 등록까지 자동으로 해준다.
public static class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Tools/숫자야구/메인 씬 만들기")]
    public static void BuildMainScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(24, 36, 66, 255);
        camGo.transform.position = new Vector3(0, 0, -10);

        var app = new GameObject("GameApp").AddComponent<GameApp>();
        app.font = FindKoreanFont();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();

        string fontMsg = app.font != null
            ? "한글 폰트: " + app.font.name
            : "한글 폰트를 못 찾았어요! GameApp의 Font 칸에 NanumGothic SDF를 직접 넣어주세요.";
        EditorUtility.DisplayDialog("숫자야구", "Main 씬을 만들었어요.\n" + fontMsg + "\n\n▶ 플레이를 눌러보세요!", "확인");
    }

    static TMP_FontAsset FindKoreanFont()
    {
        TMP_FontAsset fallback = null;
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null) continue;
            if (path.Contains("Nanum")) return font;
            if (fallback == null && !path.Contains("LiberationSans")) fallback = font;
        }
        return fallback;
    }
}
