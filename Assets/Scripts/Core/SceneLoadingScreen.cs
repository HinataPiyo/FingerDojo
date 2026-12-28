using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>LoadSceneに配置したSliderで、次のシーンの読み込みを表示する。</summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public sealed partial class SceneLoadingScreen : MonoBehaviour
{
    const string LoadingScene = "LoadScene";
    const string DefaultScene = "HomeScene";
    const float InitialWaitSeconds = 0.5f;
    const float CompletionWaitSeconds = 0.5f;

    [SerializeField] Slider progressSlider;
    [Header("遷移先の事前準備")]
    [SerializeField] string[] titleGifs = { "HowToPlay/Technique_Command_Input.gif" };
    [SerializeField] AudioListSO battleAudio;

    static string destination;
    static bool isLoading;
    static double started;

    /// <summary>再生開始時に前回の遷移情報とイベント登録を解除する。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRequest()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        destination = null;
        isLoading = false;
        started = 0;
    }

    /// <summary>遷移先を保持し、配置済みのLoadSceneへ移動する。</summary>
    public static void Load(string scene)
    {
        if (isLoading) return;
        if (scene == LoadingScene || !Application.CanStreamedLevelBeLoaded(scene) ||
            !Application.CanStreamedLevelBeLoaded(LoadingScene))
        {
            Debug.LogError($"Build Settingsの遷移先を確認してください。{scene}, {LoadingScene}");
            return;
        }

        BeginRequest(scene);
        // 暗転が完了してから現在のシーンを破棄する。
        if (FadeScreen.Instance != null)
            FadeScreen.Instance.FadeToBlack(BeginLoadingScene);
        else
            BeginLoadingScene();
    }

    /// <summary>暗転後にロード画面へ移り、開始失敗時は画面を戻す。</summary>
    static void BeginLoadingScene()
    {
        if (TryLoad(LoadingScene) != null) return;
        ResetRequest();
        if (FadeScreen.Instance != null) FadeScreen.Instance.FadeFromBlack();
    }

    /// <summary>遷移中の重複要求を防ぎ、完了通知を登録する。</summary>
    static void BeginRequest(string scene)
    {
        destination = scene;
        isLoading = true;
        started = Time.realtimeSinceStartupAsDouble;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>LoadSceneの開始後、保持した遷移先の読み込みを進める。</summary>
    void Start()
    {
        // EditorでLoadSceneを直接開いた場合はタイトルへ戻れるようにする。
        if (!isLoading)
        {
            if (!Application.CanStreamedLevelBeLoaded(DefaultScene))
            {
                Debug.LogError($"Build Settingsに{DefaultScene}がありません。");
                return;
            }
            BeginRequest(DefaultScene);
        }
        if (progressSlider == null)
            Debug.LogWarning("LoadSceneのProgress Sliderが未設定です。", this);
        else
            progressSlider.interactable = false;
        StartCoroutine(LoadDestination());
    }

    /// <summary>Sliderを更新し、読み込み完了後に遷移先を有効化する。</summary>
    IEnumerator LoadDestination()
    {
        SetProgress(0f);
        // ロード画面を表示してから、実時間で1秒待って読み込みを開始する。
        yield return new WaitForSecondsRealtime(InitialWaitSeconds);
        // シーン有効化待ちでUnityの非同期キューが止まらないよう、素材準備を先に終える。
        if (destination == DefaultScene && titleGifs != null && titleGifs.Length > 0)
        {
            for (int i = 0; i < titleGifs.Length; i++)
            {
                yield return GifAssetCache.Preload(titleGifs[i]);
                SetProgress(0.4f * (i + 1) / titleGifs.Length);
            }
        }
        else if (destination == "GameScene" && battleAudio != null)
        {
            var clips = new List<AudioClip>(battleAudio.GetPreloadEffects());
            for (int i = 0; i < clips.Count; i++)
            {
                yield return PrepareAudio(clips[i]);
                SetProgress(0.4f * (i + 1) / clips.Count);
            }
        }
        // BGMは長い音声のため、遷移先の1曲だけを準備する。
        if (battleAudio != null)
        {
            string bgmTag = destination == DefaultScene ? BgmTags.Home : destination == "GameScene" ? BgmTags.Game : null;
            if (bgmTag != null) yield return PrepareAudio(battleAudio.GetBGM(bgmTag));
        }
        SetProgress(0.4f);
        AsyncOperation operation = TryLoad(destination);
        if (operation == null && destination != DefaultScene &&
            Application.CanStreamedLevelBeLoaded(DefaultScene))
        {
            // 遷移先の開始に失敗した場合はタイトルへ戻す。
            destination = DefaultScene;
            operation = TryLoad(destination);
        }
        if (operation == null)
        {
            ResetRequest();
            yield break;
        }

        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            SetProgress(0.4f + 0.6f * operation.progress / 0.9f);
            yield return null;
        }
        SetProgress(1f);
        // 完了表示を実時間で保持し、遷移先の有効化と初期化は暗転中に行う。
        yield return new WaitForSecondsRealtime(CompletionWaitSeconds);
        if (FadeScreen.Instance != null)
            yield return FadeScreen.Instance.FadeToBlack();
        operation.allowSceneActivation = true;
    }

    /// <summary>音声データを準備し、失敗や時間超過でも遷移を止めない。</summary>
    static IEnumerator PrepareAudio(AudioClip clip)
    {
        if (clip == null || clip.loadState == AudioDataLoadState.Loaded) yield break;
        if (clip.loadState == AudioDataLoadState.Unloaded && !clip.LoadAudioData())
        {
            Debug.LogWarning($"音声の事前読み込みを開始できません: {clip.name}");
            yield break;
        }
        float deadline = Time.realtimeSinceStartup + 10f;
        while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (clip.loadState != AudioDataLoadState.Loaded)
            Debug.LogWarning($"音声の事前読み込み未完了: {clip.name} ({clip.loadState})");
    }

    /// <summary>Sliderの設定範囲に合わせて進捗を反映する。</summary>
    void SetProgress(float progress)
    {
        if (progressSlider == null) return;
        float value = Mathf.Lerp(progressSlider.minValue, progressSlider.maxValue, Mathf.Clamp01(progress));
        progressSlider.SetValueWithoutNotify(value);
    }

    /// <summary>読み込み開始時の例外を記録する。</summary>
    static AsyncOperation TryLoad(string scene)
    {
        try { return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single); }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            return null;
        }
    }

    /// <summary>目的のシーンが読み込まれたときだけ遷移状態を解除する。</summary>
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isLoading && scene.name == LoadingScene)
        {
            if (FadeScreen.Instance != null) FadeScreen.Instance.FadeFromBlack();
            return;
        }
        if (!isLoading || scene.name != destination) return;
        // 旧タイトルの表示が破棄された後で、借用されていたGIFを解放する。
        if (scene.name != DefaultScene) GifAssetCache.Clear();
        if (Application.isEditor || Debug.isDebugBuild)
            Debug.Log($"SceneLoad {scene.name}: {(Time.realtimeSinceStartupAsDouble - started) * 1000:F1} ms");
        ResetRequest();
        if (FadeScreen.Instance != null) FadeScreen.Instance.FadeFromBlack();
    }
}
