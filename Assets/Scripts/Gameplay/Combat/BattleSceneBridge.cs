using UnityEngine;
using System;
using CombatState;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;
using FingerDojo.EnemyAI.Presentation;

/// <summary>
/// BattleScene上のデータ、入力、QTE、表示を試合セッションへ接続する。
/// 有効化中のイベント購読を所有し、無効化時にまとめて解除する。
/// </summary>
public sealed class BattleSceneBridge : MonoBehaviour
{
    [Header("Self")]
    [SerializeField] PlayerCommandInput playerCommandInput = null!;
    [SerializeField] FingerStrikeQTE qte_FingerStrike = null!;
    [SerializeField] TechniqueQTE qte_Technique = null!;
    [SerializeField] CombatantView selfView = null!;
    [SerializeField] CombatantDataSO selfData = null!;


    [Header("Opponent")]
    [SerializeField] CombatantView opponentView = null!;
    [SerializeField] CombatantDataSO opponentData = null!;
    [SerializeField] EnemyAIDifficultySO[] difficultyProfiles = Array.Empty<EnemyAIDifficultySO>();

    OpponentActionController opponentActions;

    BattleSession battleSession;
    EventSubscriptionScope subscriptions;
    bool resultPublished;
    bool selfResting;
    bool opponentResting;
    bool selfTaunting;
    bool opponentTaunting;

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
        resultPublished = false;
        // 新しいMatchのRootを生成
        int difficultyIndex = Mathf.Clamp((int)EnemyDifficultySelection.Selected, 0, 4);
        DifficultyRules rules = difficultyProfiles != null && difficultyProfiles.Length > difficultyIndex && difficultyProfiles[difficultyIndex] != null
            ? difficultyProfiles[difficultyIndex].CreateRules()
            : EnemyAIDifficultySO.CreateDefault(EnemyDifficultySelection.Selected);
        battleSession = new BattleSession(selfData.Data, opponentData.Data, routine => StartCoroutine(routine),
            rules.StaminaMaxMultiplier, rules.RestMultiplier, rules.StaminaCostMultiplier, rules.RestHealthMultiplier);
        var opponentAI = new OpponentAIService(rules, Environment.TickCount);
        opponentActions = new OpponentActionController(battleSession, opponentAI, routine => StartCoroutine(routine));
    }

    /// <summary>セッション、QTE、入力、表示間のイベントを登録する。</summary>
    void BindSession()
    {
        UnbindSession();
        subscriptions = new EventSubscriptionScope();

        subscriptions.Subscribe<Action>(
            h => battleSession.Opponent.Counter.OnCounterSuccess += h,
            h => battleSession.Opponent.Counter.OnCounterSuccess -= h,
            () => opponentActions.OnCounterSucceeded());

        subscriptions.Subscribe<Action<bool>>(
            h => battleSession.Self.Taunt.OnTauntChanged += h,
            h => battleSession.Self.Taunt.OnTauntChanged -= h,
            active => OnTauntAudioChanged(CombatantSide.Self, active));
        subscriptions.Subscribe<Action<bool>>(
            h => battleSession.Opponent.Taunt.OnTauntChanged += h,
            h => battleSession.Opponent.Taunt.OnTauntChanged -= h,
            active => OnTauntAudioChanged(CombatantSide.Opponent, active));

        subscriptions.Subscribe<Action<bool>>(
            h => battleSession.Self.Rest.OnRestChanged += h,
            h => battleSession.Self.Rest.OnRestChanged -= h,
            active => OnRestAudioChanged(CombatantSide.Self, active));
        subscriptions.Subscribe<Action<bool>>(
            h => battleSession.Opponent.Rest.OnRestChanged += h,
            h => battleSession.Opponent.Rest.OnRestChanged -= h,
            active => OnRestAudioChanged(CombatantSide.Opponent, active));

        subscriptions.Subscribe<Action<StateType, StateType>>(
            h => battleSession.Self.StateChanged += h,
            h => battleSession.Self.StateChanged -= h,
            OnSelfStateChanged);
        subscriptions.Subscribe<Action<StateType, StateType>>(
            h => battleSession.Opponent.StateChanged += h,
            h => battleSession.Opponent.StateChanged -= h,
            OnOpponentStateChanged);
        subscriptions.Subscribe<Action<float, float>>(
            h => battleSession.Self.Stats.HealthChanged += h,
            h => battleSession.Self.Stats.HealthChanged -= h,
            OnHealthChanged);
        subscriptions.Subscribe<Action<float, float>>(
            h => battleSession.Opponent.Stats.HealthChanged += h,
            h => battleSession.Opponent.Stats.HealthChanged -= h,
            OnHealthChanged);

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
        playerCommandInput.Bind(battleSession);
        selfView.Bind(battleSession.Self, battleSession.ActionResolver);
        opponentView.Bind(battleSession.Opponent, battleSession.ActionResolver);
    }

    /// <summary>イベント購読を逆順に解除し、入力と表示のバインドを外す。</summary>
    void UnbindSession()
    {
        selfResting = false;
        opponentResting = false;
        selfTaunting = false;
        opponentTaunting = false;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetRestRest(false);
            AudioManager.Instance.SetTauntAudio(false);
        }
        opponentActions?.ClearReservations();
        subscriptions?.Dispose();
        subscriptions = null;
        playerCommandInput?.Unbind();
        selfView?.Unbind();
        opponentView?.Unbind();
    }

    /// <summary>両者の休憩状態を集約し、片方が休憩中ならオーラ音を維持する。</summary>
    void OnRestAudioChanged(CombatantSide side, bool active)
    {
        if (side == CombatantSide.Self) selfResting = active;
        else opponentResting = active;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetRestRest(!resultPublished && (selfResting || opponentResting));
    }

    /// <summary>両者の煽り状態を集約し、どちらかが煽っている間は音声を維持する。</summary>
    void OnTauntAudioChanged(CombatantSide side, bool active)
    {
        if (side == CombatantSide.Self) selfTaunting = active;
        else opponentTaunting = active;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetTauntAudio(!resultPublished && (selfTaunting || opponentTaunting));
    }

    /// <summary>指撃が開始された場合に指撃QTEを表示する。</summary>
    /// <param name="active">指撃開始なら true、終了通知なら false。</param>
    void OnFingerStrikeRequested(bool active)
    {
        // 終局後の遅延通知から入力UIが再表示されることを防ぐ。
        if (active && !battleSession.IsMatchEnded) qte_FingerStrike.StartQTE();
    }

    /// <summary>指撃QTEの判定確定を受け、演出をImpactへ進める。</summary>
    /// <param name="grade">QTEが確定した評価。</param>
    void OnFingerStrikeTimingDecided(FingerStrikeQTE.TimingGrade grade)
    {
        if (battleSession.IsMatchEnded) return;
        FingerStrikeTimingGrade combatGrade;
        switch (grade)
        {
            case FingerStrikeQTE.TimingGrade.Bad: combatGrade = FingerStrikeTimingGrade.Bad; break;
            case FingerStrikeQTE.TimingGrade.Good: combatGrade = FingerStrikeTimingGrade.Good; break;
            case FingerStrikeQTE.TimingGrade.Great: combatGrade = FingerStrikeTimingGrade.Great; break;
            default: combatGrade = FingerStrikeTimingGrade.Perfect; break;
        }
        battleSession.Self.FingerStrike.SetTimingGrade(combatGrade);
        // 判定確定までに敵がCounterを開始していなければ、今回の反応要求は失効させる。
        opponentActions?.CancelPendingCounter();
        // 実行中のフェイントと終了後の観測はCounterの状態遷移で管理する。
        battleSession.RequestAction(CombatantSide.Self, StateType.FingerStrike, false);
    }

    /// <summary>戦闘モデルからの技開始通知を技QTEへ伝える。</summary>
    void OnTechniqueStarted() => qte_Technique.StartTechnique();

    /// <summary>技の成功・失敗・中断時に操作パネルを閉じる。</summary>
    void OnTechniqueEnded() => qte_Technique.StopTechnique();

    /// <summary>技QTEで選択されたモーション番号を戦闘モデルへ渡す。</summary>
    /// <param name="motionIndex">選択されたモーション番号。</param>
    void OnTechniqueMotionClicked(int motionIndex)
        => battleSession.Self.Technique.DecidedMotion(motionIndex);

    /// <summary>技QTEの成功判定を戦闘モデルへ通知する。</summary>
    void OnTechniqueQteSucceeded() { if (!battleSession.IsMatchEnded) battleSession.Self.Technique.Success(); }

    /// <summary>技QTEの失敗判定を戦闘モデルへ通知する。</summary>
    void OnTechniqueQteFailed() { if (!battleSession.IsMatchEnded) battleSession.Self.Technique.Fail(); }

    /// <summary> 技の例示表示中かどうか </summary>
    /// <param name="show">順番を表示中かどうか</param>
    void OnShowExample(bool show) => battleSession.Self.Technique.SetControlTechnique(!show);

    /// <summary> 技の制御時間が変化したとき </summary>
    /// <param name="current">現在の制御時間</param>
    /// <param name="max">最大制御時間</param>
    void OnControlDurationChanged(float current, float max)
        => qte_Technique.OnControlDurationChanged(current, max);

    /// <summary>体力が尽きた際に進行中の入力を停止し、勝敗を一度だけ通知する。</summary>
    void OnHealthChanged(float current, float max)
    {
        if (current > 0f || resultPublished || !battleSession.IsMatchEnded) return;
        // HealthChangedは致死ダメージの適用中にも複数の購読先へ届くため、先に確定する。
        resultPublished = true;
        // 終局後は休憩の時間更新が止まるため、ここでループ音を停止する。
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetRestRest(false);
            AudioManager.Instance.SetTauntAudio(false);
        }
        opponentActions?.EndMatch();
        battleSession.Self.FingerStrike.Cancel();
        battleSession.Opponent.FingerStrike.Cancel();
        qte_Technique?.StopTechnique();
        // 停止ボタンはQTE本体と別のGameObjectなので、表示管理側からまとめて閉じる。
        qte_FingerStrike?.CancelQTE();

        if (GameManager.Instance == null)
        {
            Debug.LogError("勝敗を通知できません。シーンに GameManager を配置してください。", this);
            return;
        }
        // 両者がすでに倒れている場合はプレイヤーの敗北を優先する。
        if (battleSession.Self.Stats.Health <= 0f) GameManager.Instance.GameOver();
        else GameManager.Instance.GameClear();
    }

    /// <summary>毎フレーム、試合セッションの状態更新を行う。</summary>
    void Update()
    {
        // Update自体はtimeScaleが0でも呼ばれるため、戦闘とAIの更新を止める。
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        battleSession.Tick(Time.deltaTime);
        opponentActions?.Tick(Time.deltaTime);
    }

    /// <summary>入力側の状態変化を演出と敵の反応へ接続する。</summary>
    void OnSelfStateChanged(StateType previous, StateType current)
    {
        PlayStateSound(previous, current);
        opponentActions?.OnPlayerStateChanged(previous, current);
    }

    /// <summary>敵の状態変化を演出と行動進行へ接続する。</summary>
    void OnOpponentStateChanged(StateType previous, StateType current)
    {
        PlayStateSound(previous, current);
        opponentActions?.OnOpponentStateChanged(previous, current);
    }

    /// <summary>受理された行動の開始と成功、ブレイク成立の効果音を一度だけ再生する。</summary>
    static void PlayStateSound(StateType previous, StateType current)
    {
        if (previous == current || AudioManager.Instance == null) return;
        switch (current)
        {
            case StateType.FingerStrike: AudioManager.Instance.FingerStrikeButtonClick(); break;
            case StateType.Counter: AudioManager.Instance.Counter_Before(); break;
            case StateType.TechniqueSuccess: AudioManager.Instance.Technique_Success(); break;
            case StateType.BreakOut: AudioManager.Instance.BreakOut(); break;
        }
    }


}
