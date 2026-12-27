using UnityEngine;


/// <summary>ゲーム全体の進行状態を表す。</summary>
public enum GameState { None = -1, Playing, Pause, GameClear, GameOver }
/// <summary>試合の進行、停止、勝敗の状態を管理する。</summary>
public partial class GameManager : SceneSingleton<GameManager>
{
    [SerializeField] Animator anim;

    // Animatorの状態名とTrigger名は異なるため、遷移条件の名前を使用する。
    static readonly int ResultWin = Animator.StringToHash("ResultWin");
    static readonly int ResultLose = Animator.StringToHash("ResultLose");

    public bool isGameEnd;
    public GameState State { get; private set; } = GameState.None;
    public bool IsPaused => State == GameState.Pause;
    float previousTimeScale;
    bool previousAudioPause;

    /// <summary>新しいシーンの試合終了フラグを初期化する。</summary>
    protected override void OnSingletonAwake()
    {
        isGameEnd = false;
        State = GameState.Playing;
    }

    /// <summary>低速演出を終了してから、戦闘時間と音声を停止する。</summary>
    public bool PauseGame()
    {
        if (State != GameState.Playing) return false;
        if (TimeStop.Instance != null) TimeStop.Instance.Cancel();
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        State = GameState.Pause;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        return true;
    }

    /// <summary>停止前の時間倍率と音声状態を復元する。</summary>
    public void ResumeGame()
    {
        if (!IsPaused) return;
        RestorePause();
        State = GameState.Playing;
    }

    /// <summary>退出やシーン破棄でも停止状態を次のシーンに持ち越さない。</summary>
    void RestorePause()
    {
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
    }

    /// <summary>停止中にシーンが破棄された場合は共有の時間設定を戻す。</summary>
    protected override void OnSingletonDestroy()
    {
        if (IsPaused) RestorePause();
        State = GameState.None;
    }

    /// <summary>敗北を確定し、敗北画面のアニメーションを開始する。</summary>
    public void GameOver()
    {
        if (isGameEnd) return;
        if (IsPaused) RestorePause();
        isGameEnd = true;
        State = GameState.GameOver;
        ShowResult(ResultLose, ResultWin);
    }

    /// <summary>勝利を確定し、勝利画面のアニメーションを開始する。</summary>
    public void GameClear()
    {
        if (isGameEnd) return;
        if (IsPaused) RestorePause();
        isGameEnd = true;
        State = GameState.GameClear;
        DifficultyProgress.RecordWin(FingerDojo.EnemyAI.Data.EnemyDifficultySelection.Selected);
        ShowResult(ResultWin, ResultLose);
    }

    /// <summary>反対側の遷移要求を解除してから結果画面を表示する。</summary>
    /// <param name="result">表示する結果のTrigger。</param>
    /// <param name="other">解除するTrigger。</param>
    void ShowResult(int result, int other)
    {
        if (anim == null)
        {
            Debug.LogError("GameManager の結果表示 Animator が未設定です。", this);
            return;
        }
        anim.ResetTrigger(other);
        anim.SetTrigger(result);
    }
}
