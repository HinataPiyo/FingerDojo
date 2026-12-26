using UnityEngine;


/// <summary>ゲーム全体の進行状態を表す。</summary>
public enum GameState { None = -1, Playing, Pause, GameClear, GameOver }
/// <summary>ゲーム終了とクリアの状態を管理する。</summary>
public partial class GameManager : SceneSingleton<GameManager>
{
    [SerializeField] Animator anim;

    // Animatorの状態名とTrigger名は異なるため、遷移条件の名前を使用する。
    static readonly int ResultWin = Animator.StringToHash("ResultWin");
    static readonly int ResultLose = Animator.StringToHash("ResultLose");

    public bool isGameEnd;

    /// <summary>新しいシーンの試合終了フラグを初期化する。</summary>
    protected override void OnSingletonAwake() => isGameEnd = false;

    /// <summary>敗北を確定し、敗北画面のアニメーションを開始する。</summary>
    public void GameOver()
    {
        if (isGameEnd) return;
        isGameEnd = true;
        ShowResult(ResultLose, ResultWin);
    }

    /// <summary>勝利を確定し、勝利画面のアニメーションを開始する。</summary>
    public void GameClear()
    {
        if (isGameEnd) return;
        isGameEnd = true;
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
