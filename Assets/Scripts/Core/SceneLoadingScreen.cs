using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

/// <summary>シーンを非同期に読み込み、切り替え中の表示と所要時間を管理する。</summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public sealed partial class SceneLoadingScreen : MonoBehaviour
{
    static SceneLoadingScreen instance;
    GameObject overlay;
    Image progressBar;
    Text progressText;
    bool isLoading;


    /// <summary>重複要求を防ぎ、必要な場合だけ永続ロード画面を作成する。</summary>
    public static void Load(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"Build Settings に遷移先がありません。{scene}");
            return;
        }
        if (instance == null)
        {
            var root = new GameObject("Scene Loading Screen");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<SceneLoadingScreen>();
            instance.CreateOverlay();
        }
        if (instance.isLoading) return;
        instance.isLoading = true;
        double started = Time.realtimeSinceStartupAsDouble;
        instance.StartCoroutine(instance.LoadScene(scene, started));
    }

    /// <summary>ロード画面を先に描画し、読み込み後にシーンを有効化する。</summary>
    IEnumerator LoadScene(string scene, double started)
    {
        SetProgress(0f);
        overlay.SetActive(true);
        yield return null;
        AsyncOperation operation = BeginLoad(scene);
        if (operation == null)
        {
            overlay.SetActive(false);
            isLoading = false;
            yield break;
        }
        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            SetProgress(operation.progress / 0.9f);
            yield return null;
        }
        SetProgress(1f);
        // 進捗表示を一度描画してから、メインスレッドでの有効化を許可する。
        yield return null;
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        yield return null;
        overlay.SetActive(false);
        yield return new WaitForEndOfFrame();
        ReportLoadTime(scene, Time.realtimeSinceStartupAsDouble - started);
        isLoading = false;
    }

    /// <summary>ロード開始時の例外を記録し、画面を閉じられるようにする。</summary>
    static AsyncOperation BeginLoad(string scene)
    {
        try { return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single); }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            return null;
        }
    }

    /// <summary>進捗を表示用の範囲に収める。</summary>
    void SetProgress(float value)
    {
        float progress = Mathf.Clamp01(value);
        progressBar.rectTransform.anchorMax = new Vector2(progress, 1f);
        progressText.text = $"Loading... {Mathf.RoundToInt(progress * 100f)}%";
    }

    /// <summary>シーンに依存しない操作遮断付きの表示を作成する。</summary>
    void CreateOverlay()
    {
        overlay = new GameObject("Loading Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var background = CreateImage("Background", overlay.transform, new Color(0.055f, 0.045f, 0.04f, 1f));
        Stretch(background.rectTransform);
        var track = CreateImage("Progress Track", background.transform, new Color(0.22f, 0.18f, 0.15f, 1f));
        SetRect(track.rectTransform, new Vector2(0.5f, 0.44f), new Vector2(520, 12));
        var fill = CreateImage("Progress", track.transform, new Color(0.94f, 0.65f, 0.27f, 1f));
        Stretch(fill.rectTransform);
        progressBar = fill;

        var label = new GameObject("Progress Text", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(background.transform, false);
        progressText = label.GetComponent<Text>();
        progressText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        progressText.fontSize = 32;
        progressText.alignment = TextAnchor.MiddleCenter;
        progressText.color = Color.white;
        progressText.raycastTarget = false;
        SetRect(progressText.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(600, 60));
        overlay.SetActive(false);
    }

    /// <summary>指定色のUI画像を親の下に作成する。</summary>
    static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    /// <summary>親の表示領域全体に矩形を広げる。</summary>
    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    /// <summary>指定したアンカー位置と大きさに矩形を配置する。</summary>
    static void SetRect(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    /// <summary>開発用ビルドで要求から初回描画終了までの時間を記録する。</summary>
    static void ReportLoadTime(string scene, double seconds)
    {
        if (Application.isEditor || Debug.isDebugBuild)
            Debug.Log($"SceneLoad {scene}: {seconds * 1000:F1} ms");
    }

    /// <summary>ロード画面の破棄時に共有参照を解除する。</summary>
    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
