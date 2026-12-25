using UnityEngine;
using System;

/// <summary>
/// BattleScene上のデータ、入力、QTE、表示を試合セッションへ接続する。
/// 有効化中のイベント購読を所有し、無効化時にまとめて解除する。
/// </summary>
public sealed class BattleSceneBridge : MonoBehaviour
{
    [Header("Self")]
    [SerializeField] PlayerCommandInput playerCommandInput = null!;
    [SerializeField] FingerStrikeQTE qte_FingerStrike = null!;
    [SerializeField] TechniquteQTE qte_Technique = null!;
    [SerializeField] CombatantView selfView = null!;
    [SerializeField] CombatantDataSO selfData = null!;


    [Header("Opponent")]
    [SerializeField] CombatantView opponentView = null!;
    [SerializeField] CombatantDataSO opponentData = null!;

    BattleSession battleSession;
    EventSubscriptionScope subscriptions;

    /// <summary>シーンの参照から新しい試合セッションを生成する。</summary>
    void Awake()
    {
        StartNewMatch();
    }

    /// <summary>有効化時にセッションのイベントと表示を接続する。</summary>
    void OnEnable()
    {
        if (battleSession != null) BindSession();
    }

    /// <summary>無効化時にイベント購読と子コンポーネントのバインドを解除する。</summary>
    void OnDisable() => UnbindSession();

    /// <summary>
    /// シリアライズ済みのキャラクターデータから試合セッションを生成する。
    /// </summary>
    void StartNewMatch()
    {
        // 新しいMatchのRootを生成
        battleSession = new BattleSession(selfData.Data, opponentData.Data, routine => StartCoroutine(routine));
    }

    /// <summary>セッション、QTE、入力、表示間のイベントを登録する。</summary>
    void BindSession()
    {
        UnbindSession();
        subscriptions = new EventSubscriptionScope();

        subscriptions.Subscribe<Action<bool>>(
            h => battleSession.Self.FingerStrike.OnFingerStrike += h,
            h => battleSession.Self.FingerStrike.OnFingerStrike -= h,
            OnFingerStrikeRequested);
        subscriptions.Subscribe<Action<FingerStrikeQTE.TimingGrade>>(
            h => qte_FingerStrike.OnTimingDecided += h,
            h => qte_FingerStrike.OnTimingDecided -= h,
            OnFingerStrikeTimingDecided);
        subscriptions.Subscribe<Action>(
            h => battleSession.Self.Technique.TechniqueStarted += h,
            h => battleSession.Self.Technique.TechniqueStarted -= h,
            OnTechniqueStarted);
        subscriptions.Subscribe<Action>(
            h => battleSession.Self.Technique.TechniqueEnded += h,
            h => battleSession.Self.Technique.TechniqueEnded -= h,
            OnTechniqueEnded);
        subscriptions.Subscribe<Action<int>>(
            h => qte_Technique.MotionButtonClicked += h,
            h => qte_Technique.MotionButtonClicked -= h,
            OnTechniqueMotionClicked);
        subscriptions.Subscribe<Action>(
            h => qte_Technique.TechniqueSucceeded += h,
            h => qte_Technique.TechniqueSucceeded -= h,
            OnTechniqueQteSucceeded);
        subscriptions.Subscribe<Action>(
            h => qte_Technique.TechniqueFailed += h,
            h => qte_Technique.TechniqueFailed -= h,
            OnTechniqueQteFailed);
        subscriptions.Subscribe<Action<bool>>(
            h => qte_Technique.OnShowExample += h,
            h => qte_Technique.OnShowExample -= h,
            OnShowExample);
        subscriptions.Subscribe<Action<float, float>>(
            h => battleSession.Self.Technique.OnControlDurationChanged += h,
            h => battleSession.Self.Technique.OnControlDurationChanged -= h,
            OnControlDurationChanged);
        subscriptions.Subscribe<Action<float, float, float>>(
            h => battleSession.Self.Stats.StaminaChanged += h,
            h => battleSession.Self.Stats.StaminaChanged -= h,
            CheckCommandInteraction);

        playerCommandInput.Bind(battleSession);
        selfView.Bind(battleSession.Self, battleSession.ActionResolver);
        opponentView.Bind(battleSession.Opponent, battleSession.ActionResolver);
    }

    /// <summary>イベント購読を逆順に解除し、入力と表示のバインドを外す。</summary>
    void UnbindSession()
    {
        subscriptions?.Dispose();
        subscriptions = null;
        playerCommandInput?.Unbind();
        selfView?.Unbind();
        opponentView?.Unbind();
    }

    /// <summary>指撃が開始された場合に指撃QTEを表示する。</summary>
    /// <param name="active">指撃開始なら true、終了通知なら false。</param>
    void OnFingerStrikeRequested(bool active)
    {
        if (active) qte_FingerStrike.StartQTE();
    }

    /// <summary>指撃QTEの判定確定を受け、指撃の終了要求を試合へ送る。</summary>
    /// <param name="grade">QTEが確定した評価。現在の戦闘処理では評価を使用しない。</param>
    void OnFingerStrikeTimingDecided(FingerStrikeQTE.TimingGrade grade)
        => battleSession.RequestAction(CombatantSide.Self, StateType.FingerStrike, false);

    /// <summary>戦闘モデルからの技開始通知を技QTEへ伝える。</summary>
    void OnTechniqueStarted() => qte_Technique.StartTechnique();

    /// <summary>技の成功・失敗・中断時に操作パネルを閉じる。</summary>
    void OnTechniqueEnded() => qte_Technique.StopTechnique();

    /// <summary>技QTEで選択されたモーション番号を戦闘モデルへ渡す。</summary>
    /// <param name="motionIndex">選択されたモーション番号。</param>
    void OnTechniqueMotionClicked(int motionIndex)
        => battleSession.Self.Technique.DecidedMotion(motionIndex);

    /// <summary>技QTEの成功判定を戦闘モデルへ通知する。</summary>
    void OnTechniqueQteSucceeded() => battleSession.Self.Technique.Success();

    /// <summary>技QTEの失敗判定を戦闘モデルへ通知する。</summary>
    void OnTechniqueQteFailed() => battleSession.Self.Technique.Fail();

    /// <summary> 技の例示表示中かどうか </summary>
    /// <param name="show">順番を表示中かどうか</param>
    void OnShowExample(bool show) => battleSession.Self.Technique.SetControlTechnique(!show);

    /// <summary> 技の制御時間が変化したとき </summary>
    /// <param name="current">現在の制御時間</param>
    /// <param name="max">最大制御時間</param>
    void OnControlDurationChanged(float current, float max)
        => qte_Technique.OnControlDurationChanged(current, max);

    void CheckCommandInteraction(float now, float max, float amount)
        => playerCommandInput.CheckCommandInteraction(now);

    /// <summary>毎フレーム、試合セッションの状態更新を行う。</summary>
    void Update()
    {
        battleSession.Tick(Time.deltaTime);
    }
}
