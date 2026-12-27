using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// 指撃用のタイミング QTE を進行させ、停止位置に応じた結果を表示する。
/// 結果の通知は <see cref="OnTimingDecided"/> から行い、戦闘上の効果とは分離する。
/// </summary>
public sealed class FingerStrikeQTE : MonoBehaviour
{
    /// <summary>入力時のバー位置から決まる評価。</summary>
    public enum TimingGrade { Bad, Good, Great, Perfect }

    /// <summary>
    /// Hidden: 待機中、Running: バー移動中、ShowingResult: 判定表示中。
    /// 状態を一つにまとめ、判定後に移動が再開するなどの競合を防ぐ。
    /// </summary>
    enum QTEState { Hidden, Running, ShowingResult }

    [Header("QTE references")]
    [SerializeField] Slider slider;
    [SerializeField] Button stopButton;

    [Header("Bar movement")]
    [SerializeField, Min(0.01f)] float power = 2f;
    [Tooltip("バーが片道を移動する秒数。往復全体ではこの値の約2倍。")]
    [SerializeField, Min(0.01f)] float barLegDuration = 1f;
    [Tooltip("判定テキストを表示してから QTE を閉じるまでの秒数。")]
    [SerializeField, Min(0f)] float resultDisplayDuration = 0.5f;

    // しきい値は大きい評価から比較する。値は 0〜1 のバー位置に対応する。
    [Header("Timing thresholds")]
    [SerializeField, Range(0f, 1f)] float perfectThreshold = 0.98f;
    [SerializeField, Range(0f, 1f)] float greatThreshold = 0.5f;
    [SerializeField, Range(0f, 1f)] float goodThreshold = 0.3f;

    [Header("Timing text")]
    [SerializeField, FormerlySerializedAs("parfectTimingText")] GameObject perfectTimingText;
    [SerializeField] GameObject greatTimingText;
    [SerializeField] GameObject goodTimingText;
    [SerializeField] GameObject badTimingText;

    /// <summary>入力結果が確定した瞬間に一度だけ通知する。</summary>
    public event Action<TimingGrade> OnTimingDecided;

    QTEState state;
    float position;
    float elapsed;
    float resultElapsed;
    bool movingForward;

    /// <summary>停止ボタンを接続し、初期表示を設定する。</summary>
    void Awake()
    {
        // Inspector の Button イベントに依存せず、このコンポーネントで入力を受け取る。
        stopButton.onClick.AddListener(Stop);
        HideResultTexts();
        stopButton.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    /// <summary>停止ボタンのイベント購読を解除する。</summary>
    void OnDestroy()
    {
        stopButton.onClick.RemoveListener(Stop);
    }

    /// <summary>実行中のバーと結果表示の時間を進める。</summary>
    void Update()
    {
        switch (state)
        {
            case QTEState.Running:
                AdvanceBar(Time.deltaTime);
                break;
            case QTEState.ShowingResult:
                resultElapsed += Time.deltaTime;
                if (resultElapsed >= resultDisplayDuration)
                    Finish();
                break;
        }
    }

    /// <summary>前回の値を初期化して指撃QTEを開始する。</summary>
    public void StartQTE()
    {
        // 前回結果や途中の位置を持ち越さず、毎回左端から開始する。
        ResetValues();
        HideResultTexts();
        gameObject.SetActive(true);
        stopButton.gameObject.SetActive(true);
        state = QTEState.Running;
    }

    /// <summary>バーを停止して評価を確定し、結果を通知する。</summary>
    void Stop()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        // 連続クリックや結果表示中の再判定を受け付けない。
        if (state != QTEState.Running) return;

        // 先に状態を変えてから通知することで、イベント購読側から再入されても二重判定しない。
        state = QTEState.ShowingResult;
        resultElapsed = 0f;
        TimingGrade grade = JudgePosition(position);
        ShowResult(grade);
        OnTimingDecided?.Invoke(grade);
    }

    /// <summary>経過時間に応じてバーを往復させる。</summary>
    void AdvanceBar(float deltaTime)
    {
        elapsed += deltaTime;
        float t = Mathf.Clamp01(elapsed / barLegDuration);
        float eased = movingForward
            ? EasingConst.EaseInPow(t, power)
            : EasingConst.EaseOutPow(t, power);

        // 前進は 0→1 の EaseIn、後退は 1→0 の EaseOut として同じ位置変数に反映する。
        position = movingForward ? eased : 1f - eased;
        slider.value = position;

        if (t < 1f) return;

        elapsed = 0f;
        movingForward = !movingForward;
    }

    TimingGrade JudgePosition(float value)
    {
        // 閾値を高い順に調べることで Perfect が Great/Good に先取りされない。
        if (value >= perfectThreshold) return TimingGrade.Perfect;
        if (value >= greatThreshold) return TimingGrade.Great;
        if (value >= goodThreshold) return TimingGrade.Good;
        return TimingGrade.Bad;
    }

    /// <summary>評価に対応する結果表示を切り替える。</summary>
    void ShowResult(TimingGrade grade)
    {
        // 前回表示が残っていても複数の結果が同時に見えないよう、先に全て隠す。
        HideResultTexts();
        switch (grade)
        {
            case TimingGrade.Perfect: perfectTimingText.SetActive(true); break;
            case TimingGrade.Great: greatTimingText.SetActive(true); break;
            case TimingGrade.Good: goodTimingText.SetActive(true); break;
            default: badTimingText.SetActive(true); break;
        }
    }

    /// <summary>すべての評価表示を隠す。</summary>
    void HideResultTexts()
    {
        perfectTimingText.SetActive(false);
        greatTimingText.SetActive(false);
        goodTimingText.SetActive(false);
        badTimingText.SetActive(false);
    }

    /// <summary>バー位置と経過時間を初期化する。</summary>
    void ResetValues()
    {
        // QTE の進行データだけを初期化する。表示状態の切り替えは StartQTE/Finish が担当。
        state = QTEState.Hidden;
        position = 0f;
        elapsed = 0f;
        resultElapsed = 0f;
        movingForward = true;
        slider.value = position;
    }

    /// <summary>結果表示を含む指撃QTEを終了し、独立した停止ボタンも隠す。</summary>
    public void CancelQTE()
    {
        // 終局時は結果表示時間を待てないため、状態と表示を同時に解除する。
        state = QTEState.Hidden;
        resultElapsed = 0f;
        HideResultTexts();
        stopButton.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    /// <summary>通常の結果表示が終わったらQTEを閉じる。</summary>
    void Finish()
    {
        CancelQTE();
    }
}
