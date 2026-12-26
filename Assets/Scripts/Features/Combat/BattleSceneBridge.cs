using UnityEngine;
using System;
using System.Collections;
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
    [SerializeField] TechniquteQTE qte_Technique = null!;
    [SerializeField] CombatantView selfView = null!;
    [SerializeField] CombatantDataSO selfData = null!;


    [Header("Opponent")]
    [SerializeField] CombatantView opponentView = null!;
    [SerializeField] CombatantDataSO opponentData = null!;
    [SerializeField] EnemyAIDifficultySO[] difficultyProfiles = Array.Empty<EnemyAIDifficultySO>();

    OpponentAIService opponentAI;
    float attackTelegraphRemaining;
    bool opponentAttackPending;
    bool opponentTechniqueResolving;
    bool opponentCounterPending;
    float opponentCounterDelayRemaining;
    int attackHitsRemaining;
    int opponentTauntCount;
    bool opponentTechniqueCycle, opponentTechniqueQueued;
    int clashCheckedSequence = -1, clashPlayerSequence = -1, counterTargetSequence = -1;
    bool feintInProgress, feintSucceeded, feintFollowUpPending;
    float feintFollowUpRemaining;
    const float FeintObservationLimit = 1.5f;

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
        opponentTauntCount = 0;
        opponentTechniqueCycle = false;
        opponentTechniqueQueued = false;
        // 新しいMatchのRootを生成
        int difficultyIndex = Mathf.Clamp((int)EnemyDifficultySelection.Selected, 0, 4);
        DifficultyRules rules = difficultyProfiles != null && difficultyProfiles.Length > difficultyIndex && difficultyProfiles[difficultyIndex] != null
            ? difficultyProfiles[difficultyIndex].CreateRules()
            : EnemyAIDifficultySO.CreateDefault(EnemyDifficultySelection.Selected);
        battleSession = new BattleSession(selfData.Data, opponentData.Data, routine => StartCoroutine(routine),
            rules.StaminaMaxMultiplier, rules.RestMultiplier, rules.StaminaCostMultiplier, rules.RestHealthMultiplier);
        opponentAI = new OpponentAIService(rules, Environment.TickCount);
    }

    /// <summary>セッション、QTE、入力、表示間のイベントを登録する。</summary>
    void BindSession()
    {
        UnbindSession();
        subscriptions = new EventSubscriptionScope();

        subscriptions.Subscribe<Action>(
            h => battleSession.Opponent.Counter.OnCounterSuccess += h,
            h => battleSession.Opponent.Counter.OnCounterSuccess -= h,
            () => { if (feintInProgress) feintSucceeded = true; });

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
        opponentCounterPending = false;
        opponentCounterDelayRemaining = 0f;
        clashCheckedSequence = clashPlayerSequence = counterTargetSequence = -1;
        feintInProgress = feintSucceeded = feintFollowUpPending = false;
        feintFollowUpRemaining = 0f;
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
        if (active) qte_FingerStrike.StartQTE();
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
        opponentCounterPending = false;
        counterTargetSequence = -1;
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
        opponentAttackPending = false;
        opponentCounterPending = false;
        attackHitsRemaining = 0;
        battleSession.Self.FingerStrike.Cancel();
        battleSession.Opponent.FingerStrike.Cancel();
        qte_Technique?.StopTechnique();
        if (qte_FingerStrike != null) qte_FingerStrike.gameObject.SetActive(false);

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
        battleSession.Tick(Time.deltaTime);
        TickOpponentAI(Time.deltaTime);
    }

    /// <summary>プレイヤーの行動を観測し、敵の反応と煽りへの意欲に反映する。</summary>
    void OnSelfStateChanged(StateType previous, StateType current)
    {
        PlayStateSound(previous, current);
        if (current == StateType.FingerStrike && previous != StateType.FingerStrike)
        {
            opponentAI?.RecordPlayerAttack();
            // フェイント後の判断が残っていれば、通常反応と二重に予約しない。
            if (feintFollowUpPending) return;
            var opponent = battleSession.Opponent;
            opponentCounterPending = opponent.CurrentState == StateType.None
                && opponentAI != null && opponentAI.ShouldCounterPlayerAttack();
            if (opponentCounterPending)
            {
                // StateChangedはBeginより先に発火するため、直後に発行される番号を記録する。
                counterTargetSequence = battleSession.Self.FingerStrike.SequenceId + 1;
                opponentCounterDelayRemaining = opponentAI.RollReactiveCounterDelay();
            }
        }
        if (current == StateType.Taunt && previous != StateType.Taunt) opponentAI?.AddTauntThreat();
    }

    /// <summary>敵の行動終了を受け、連撃と指撃競合後のCounter予約を更新する。</summary>
    void OnOpponentStateChanged(StateType previous, StateType current)
    {
        PlayStateSound(previous, current);
        if (previous == StateType.FingerStrike && current != StateType.FingerStrike && clashPlayerSequence >= 0)
        {
            int target = clashPlayerSequence;
            clashPlayerSequence = -1;
            var playerStrike = battleSession.Self.FingerStrike;
            if (current == StateType.None && !battleSession.IsMatchEnded
                && battleSession.Self.CurrentState == StateType.FingerStrike
                && playerStrike.SequenceId == target && playerStrike.Phase == FingerStrikePhase.Startup)
            {
                // アニメーション完了で行動ロックが解けてから、同じ指撃にだけCounterを要求する。
                opponentCounterPending = true;
                counterTargetSequence = target;
                opponentCounterDelayRemaining = 0f;
            }
        }
        if (feintInProgress && previous == StateType.Counter && current != StateType.Counter)
        {
            // 成功・被弾・Breakでは次行動を予約しない。自然終了時だけ観測へ進む。
            feintFollowUpPending = current == StateType.None && !feintSucceeded
                && battleSession != null && !battleSession.IsMatchEnded;
            feintFollowUpRemaining = FeintObservationLimit;
            feintInProgress = false;
            feintSucceeded = false;
        }
        if (current != StateType.FingerStrike)
        {
            opponentAttackPending = false;
            if (previous == StateType.FingerStrike && current == StateType.None && attackHitsRemaining > 0
                && battleSession != null && !battleSession.IsMatchEnded)
            {
                // 連撃は前段のImpactアニメーション完了後にだけ次段を開始する。
                if (battleSession.RequestAction(CombatantSide.Opponent, StateType.FingerStrike))
                {
                    attackHitsRemaining--;
                    opponentAttackPending = true;
                    attackTelegraphRemaining = opponentAI.RollTelegraphDelay();
                }
                else attackHitsRemaining = 0;
            }
            else if (previous == StateType.FingerStrike) attackHitsRemaining = 0;
        }
        if (current != StateType.Technique) opponentTechniqueResolving = false;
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

    /// <summary>敵AIの行動を処理する。</summary>
    void TickOpponentAI(float dt)
    {
        if (battleSession == null || opponentAI == null) return;
        if (battleSession.IsMatchEnded) return;
        opponentAI.Tick(dt);
        var opponent = battleSession.Opponent;
        var self = battleSession.Self;

        if (opponentAttackPending)
        {
            // 双方が予備動作中の最初のフレームだけ抽選し、失敗後は通常の予告を続ける。
            if (opponent.CurrentState == StateType.FingerStrike && self.CurrentState == StateType.FingerStrike
                && opponent.FingerStrike.Phase == FingerStrikePhase.Startup
                && self.FingerStrike.Phase == FingerStrikePhase.Startup
                && clashCheckedSequence != opponent.FingerStrike.SequenceId)
            {
                clashCheckedSequence = opponent.FingerStrike.SequenceId;
                if (opponentAI.RollClashCounter())
                {
                    clashPlayerSequence = self.FingerStrike.SequenceId;
                    attackHitsRemaining = 1; // 競合対応では二段目を続けず、終了後にCounterを検討する。
                    attackTelegraphRemaining = 0f;
                }
            }
            attackTelegraphRemaining -= dt;
            if (attackTelegraphRemaining <= 0f && opponent.CurrentState == StateType.FingerStrike)
            {
                if (battleSession.RequestAction(CombatantSide.Opponent, StateType.FingerStrike, false))
                    attackHitsRemaining--;
                opponentAttackPending = false;
            }
            return;
        }

        // カウンター処理
        if (opponentCounterPending)
        {
            opponentCounterDelayRemaining -= dt;
            if (opponentCounterDelayRemaining <= 0f)
            {
                opponentCounterPending = false;
                // プレイヤーのQTE判定前だけ反応し、他行動中の敵には割り込ませない。
                if (self.CurrentState == StateType.FingerStrike && opponent.CurrentState == StateType.None
                    && self.FingerStrike.Phase == FingerStrikePhase.Startup
                    && (counterTargetSequence < 0 || self.FingerStrike.SequenceId == counterTargetSequence))
                    battleSession.RequestAction(CombatantSide.Opponent, StateType.Counter);
                counterTargetSequence = -1;
            }
            return;
        }

        if (feintFollowUpPending)
        {
            TickFeintFollowUp(dt, self, opponent);
            return;
        }

        // 敵の行動決定
        bool canAct = opponent.CurrentState == StateType.None;
        var observation = new OpponentObservation(dt, opponent.Stats.Stamina, opponent.Stats.MaxStamina,
            self.Stats.Stamina, canAct, self.CurrentState == StateType.Taunt,
            self.CurrentState == StateType.Technique,
            self.CurrentState == StateType.FingerStrike || self.CurrentState == StateType.TechniqueSuccess,
            self.CurrentState == StateType.Counter || self.CurrentState == StateType.CounterSuccess,
            GetRecoverySnapshot(opponent));
        bool gaugeAtMax = opponent.Technique.Multiplier >= opponent.Data.TechniqueMaxMultiplier - 0.0001f;
        // 技を選んだ後に費用が不足した場合は、休憩後も技の選択を維持する。
        float techniqueCost = CombatantData.StaminaCostByAction.Technique * opponent.StaminaCostMultiplier;
        OpponentIntent intent = opponentTechniqueQueued && canAct
            ? (opponent.Stats.Stamina >= techniqueCost ? OpponentIntent.Technique
                : opponent.Stats.MaxStamina >= techniqueCost && opponent.Stats.RestStaminaRatePerSecond > 0f
                    ? OpponentIntent.Rest : OpponentIntent.None)
            : opponentAI.Decide(observation, opponentTechniqueCycle, opponentTauntCount, gaugeAtMax);
        // 煽り・技の選択に入った後は、技が受理されるまで回数別判断を継続する。
        if (intent == OpponentIntent.Taunt || intent == OpponentIntent.Technique) opponentTechniqueCycle = true;
        if (intent == OpponentIntent.Technique) opponentTechniqueQueued = true;
        StateType action;

        // 行動を決定
        switch (intent)
        {
            case OpponentIntent.Attack:
                StartOpponentAttack();
                break;
            case OpponentIntent.Counter: action = StateType.Counter; battleSession.RequestAction(CombatantSide.Opponent, action); break;
            case OpponentIntent.Feint:
                // Counter開始通知はRequestAction中に同期発火するため、先に識別を設定する。
                feintInProgress = true;
                feintSucceeded = false;
                if (!battleSession.RequestAction(CombatantSide.Opponent, StateType.Counter)) feintInProgress = false;
                break;
            case OpponentIntent.Rest: battleSession.RequestAction(CombatantSide.Opponent, StateType.Rest); break;
            case OpponentIntent.Taunt:
                // 被弾で途中終了しても開始済みの回数と獲得倍率を維持する。
                if (battleSession.RequestAction(CombatantSide.Opponent, StateType.Taunt)) opponentTauntCount++;
                break;
            case OpponentIntent.Technique:
                if (!opponentTechniqueResolving && battleSession.RequestAction(CombatantSide.Opponent, StateType.Technique))
                {
                    opponentTechniqueCycle = false;
                    opponentTechniqueQueued = false;
                    opponentTauntCount = 0;
                    opponentTechniqueResolving = true;
                    StartCoroutine(ResolveOpponentTechnique(opponent));
                }
                break;
        }
    }

    /// <summary>敵指撃を開始し、各段の予告時間を個別に抽選する。</summary>
    void StartOpponentAttack()
    {
        if (!battleSession.RequestAction(CombatantSide.Opponent, StateType.FingerStrike)) return;
        attackHitsRemaining = opponentAI.RollDoubleAttack() ? 2 : 1;
        opponentAttackPending = true;
        attackTelegraphRemaining = opponentAI.RollTelegraphDelay();
    }

    /// <summary>戦闘データに難易度補正を適用した休憩回復速度をAIへ渡す。</summary>
    static RecoverySnapshot GetRecoverySnapshot(CombatantContext opponent)
    {
        var stats = opponent.Stats;
        return new RecoverySnapshot(stats.Health, stats.MaxHealth, stats.Stamina, stats.MaxStamina,
            stats.RestHealthRatePerSecond, stats.RestStaminaRatePerSecond, opponent.Data.RestDuration,
            CombatantData.StaminaCostByAction.FingerStrike * opponent.StaminaCostMultiplier);
    }

    /// <summary>フェイント後の相手状態を観測し、受付可能な行動を一度だけ要求する。</summary>
    void TickFeintFollowUp(float dt, CombatantContext self, CombatantContext opponent)
    {
        if (opponent.CurrentState != StateType.None || battleSession.IsMatchEnded)
        {
            feintFollowUpPending = false;
            return;
        }
        feintFollowUpRemaining -= dt;
        if (feintFollowUpRemaining <= 0f) { feintFollowUpPending = false; return; }
        bool startup = self.CurrentState == StateType.FingerStrike
            && self.FingerStrike.Phase == FingerStrikePhase.Startup;
        bool busy = self.CurrentState != StateType.None && self.CurrentState != StateType.Rest
            && self.CurrentState != StateType.Taunt;
        float healthRatio = opponent.Stats.MaxHealth > 0f ? opponent.Stats.Health / opponent.Stats.MaxHealth : 0f;
        float cost = opponent.StaminaCostMultiplier;
        var next = OpponentDecisionEngine.ChooseFeintFollowUp(startup, busy, opponent.Stats.Stamina,
            opponent.Stats.MaxStamina, healthRatio, CombatantData.StaminaCostByAction.FingerStrike * cost,
            CombatantData.StaminaCostByAction.Counter * cost, opponentAI.Rules.FeintRecoveryRatio,
            opponentAI.Rules, GetRecoverySnapshot(opponent));
        if (next == FeintFollowUp.Wait) return;
        feintFollowUpPending = false;
        switch (next)
        {
            case FeintFollowUp.Counter:
                // QTE確定時に既存の反応予約と同様に失効させる。
                opponentCounterPending = true;
                counterTargetSequence = self.FingerStrike.SequenceId;
                opponentCounterDelayRemaining = opponentAI.RollReactiveCounterDelay();
                break;
            case FeintFollowUp.Rest:
                battleSession.RequestAction(CombatantSide.Opponent, StateType.Rest);
                break;
            case FeintFollowUp.Attack:
                StartOpponentAttack();
                break;
        }
    }

    /// <summary>敵Techniqueの4モーションを順に表示し、各モーション後に成功率を判定する。</summary>
    IEnumerator ResolveOpponentTechnique(CombatantContext opponent)
    {
        const float enemyMotionDuration = 0.35f; // Enemy Technique motion clipは約0.333〜0.35秒。

        for (int motionIndex = 0; motionIndex < EnemyTechniqueSequence.MotionCount; motionIndex++)
        {
            if (battleSession.IsMatchEnded || opponent.CurrentState != StateType.Technique)
                yield break;

            opponent.Technique.PlayMotion(motionIndex);
            yield return new WaitForSeconds(enemyMotionDuration);

            if (battleSession.IsMatchEnded || opponent.CurrentState != StateType.Technique)
                yield break;

            // 失敗した段で直ちにTechniqueFailへ移り、後続モーションは再生しない。
            if (!opponentAI.RollTechniqueMotion())
            {
                opponent.Technique.Fail();
                yield break;
            }
        }

        if (!battleSession.IsMatchEnded && opponent.CurrentState == StateType.Technique)
            opponent.Technique.Success();
    }
}
