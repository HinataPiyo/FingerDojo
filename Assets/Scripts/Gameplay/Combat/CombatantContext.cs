using UnityEngine;
using CombatState;
using System;

/// <summary>
/// 試合ごとに 2つ（Self / Opponent）生成される
/// ヘルス・スタミナ・煽り率・ブレイクカウント・行動状態の保持と通知を行う
/// 「そのキャラ自身」の内部状態を管理する
/// 単体キャラの更新通知を行う
/// </summary>
public sealed class CombatantContext
{
    public CombatantData Data { get; }
    public CombatantSide Side { get; }

    // --- Controllers ---
    public FingerStrike FingerStrike { get; }
    public CombatantStats Stats { get; }
    public Rest Rest { get; }
    public Counter Counter { get; }
    public Break Break { get; }
    public Taunt Taunt { get; }
    public Technique Technique { get; }

    // --- Commands --- 

    public CombatStateMachine StateMachine { get; }
    public StateType CurrentState => StateMachine.CurrentState;
    bool counterRetaliationActive;
    // Impact要求後にAnimatorが中断されても、指撃の行動ロックを永久に残さない。
    const float FingerStrikeEventTimeout = 1.5f;
    float fingerStrikeEventElapsed;
    int monitoredStrikeSequence = -1;
    /// <summary>反撃連撃中の再Counter禁止状態を保持し、変更を通知する。</summary>
    public bool CounterRetaliationActive
    {
        get => counterRetaliationActive;
        set
        {
            if (counterRetaliationActive == value) return;
            counterRetaliationActive = value;
            ActionAvailabilityChanged?.Invoke();
        }
    }
    public float StaminaCostMultiplier { get; }
    /// <summary>状態遷移以外で行動受付条件が変化したときに通知する。</summary>
    public event Action ActionAvailabilityChanged;

    public event Action<StateType, StateType> StateChanged
    {
        add => StateMachine.StateChanged += value;
        remove => StateMachine.StateChanged -= value;
    }

    /// <summary>戦闘状態の遷移を要求する。</summary>
    public bool TryTransitionTo(StateType state) => StateMachine.TryTransitionTo(state);
    /// <summary>戦闘状態の遷移を要求する。</summary>
    public bool TryTransitionTo(StateType state, float durationOverride) => StateMachine.TryTransitionTo(state, durationOverride);

    /// <summary>状態に対応する継続時間を返す。</summary>
    float GetDuration(StateType command)
    {
        switch (command)
        {
            case StateType.FingerStrike: return 1f;
            case StateType.Counter: return CombatantData.ActiveTime.Counter;
            case StateType.BreakOut: return Data.BreakDuration;
            case StateType.Rest: return Data.RestDuration;
            case StateType.Taunt: return Data.TauntDuration;
            case StateType.Hit: return CombatantData.ActiveTime.Hit;
            case StateType.TechniqueSuccess: return CombatantData.ActiveTime.TechniqueSuccess;
            case StateType.TechniqueFail: return CombatantData.ActiveTime.TechniqueFail;
            default: return 0f;
        }
    }

    /// <summary>戦闘データから能力値と行動状態を初期化する。</summary>
    public CombatantContext(CombatantSide side, CombatantData data, float staminaMaximumMultiplier = 1f, float restMultiplier = 1f, float staminaCostMultiplier = 1f, float restHealthMultiplier = 1f)
    {
        Side = side;
        Data = data;
        StaminaCostMultiplier = Math.Max(0f, staminaCostMultiplier);

        FingerStrike = new FingerStrike(Data.Power);
        Stats = new CombatantStats(Data.Health, Data.Stamina * Math.Max(0f, staminaMaximumMultiplier), Data.RestHealthRatePerSecond * Math.Max(0f, restHealthMultiplier), Data.RestStaminaRatePerSecond * Math.Max(0f, restMultiplier));
        Stats.DamageTaken += OnDamageTaken;
        Rest = new Rest(Data.RestDuration);
        Counter = new Counter();
        Break = new Break(Data.BreakCount);
        Taunt = new Taunt();
        Technique = new Technique(Data.TechniqueMinMultiplier, Data.TechniqueMaxMultiplier, Data.TechniqueIncreasePerTaunt, Data.TauntDuration);
        StateMachine = new CombatStateMachine(GetDuration, OnStateExpired);

        Break.OnBreakOut += PublishBreakOut;
        Technique.TechniqueSucceeded += OnTechniqueSucceeded;
        Technique.TechniqueFailed += OnTechniqueFailed;
        StateMachine.StateChanged += OnStateChanged;
    }

    /// <summary>技成功状態へ移行し、連撃開始を通知する。</summary>
    void OnTechniqueSucceeded()
    {
        if (TryTransitionTo(StateType.TechniqueSuccess))
        {
            Technique.NotifyApplyDamage();
        }
    }
    /// <summary>技失敗状態へ移行する。</summary>
    void OnTechniqueFailed() => TryTransitionTo(StateType.TechniqueFail);

    /// <summary>状態を離れた行動の予約や表示を解除する。</summary>
    void OnStateChanged(StateType previous, StateType current)
    {
        // 攻撃中にCounter/Break/Hit等へ遷移した場合は、遅れて届くImpact通知を無効化する。
        // 通常の完了遷移(FingerStrike -> None)はSequenceCompletedが先に無効化する。
        if (previous == StateType.FingerStrike && current != StateType.FingerStrike && FingerStrike.IsSequenceActive)
            FingerStrike.Cancel();

        // Rest を時間満了以外の理由で離れた場合も、View 側の Rest 表示を解除する。
        // 被弾による Hit 遷移では Rest の満了処理が実行されなくなるため、状態遷移時に終了通知する。
        if (previous == StateType.Rest && current != StateType.Rest)
            Rest.StopRest();

        // Tauntの終了通知は満了/被弾など終了理由に依存させず、状態を離れる出口で一度だけ送る。
        if (previous == StateType.Taunt && current != StateType.Taunt)
            Taunt.StopTaunt();

        // Counterが時間満了前にHit等で中断された場合も、受付状態と表示を閉じる。
        if (previous == StateType.Counter && current != StateType.Counter)
            Counter.CounterFail();

        // 一旦、攻撃を受けても中断しない
        // if (previous == StateType.Technique) Technique.Cancel();
    }

    /// <summary>被弾時の休憩表示と致死時の演出を整理する。</summary>
    void OnDamageTaken(float amount, bool isRandomPosition)
    {
        // Technique 系など、Hit 状態へ遷移しないダメージでも Rest 表示を終了する。
        if (CurrentState == StateType.Rest)
            Rest.StopRest();

        // KO後はBattleSession.Tickが止まるため、状態遷移を伴わない致死ダメージでも表示を解除する。
        if (Stats.Health <= 0f)
        {
            Taunt.StopTaunt();
            Counter.CounterFail();
        }
    }

    /// <summary>ブレイク成立時の費用と状態遷移を処理する。</summary>
    void PublishBreakOut(bool active)
    {
        // ブレイク成立時に定義済みコストを消費してから BreakOut 状態へ移行する。
        if (active)
        {
            CombatEffects.Play(CombatEffectCue.BreakOut);
            Stats.ApplyDecreaseStamina(CombatantData.StaminaCostByAction.Break * StaminaCostMultiplier);
            TryTransitionTo(StateType.BreakOut);
        }
        else TryTransitionTo(StateType.None);
    }

    /// <summary>時間満了した状態の終了処理を通知する。</summary>
    void OnStateExpired(StateType state)
    {
        if (state == StateType.BreakOut) Break.ResetBreakCount();
        else if (state == StateType.Counter) Counter.CounterFail();
    }

    /// <summary>回復、技操作、煽りと状態時間を更新する。</summary>
    public void Tick(float dt)
    {
        if (Stats.Health <= 0f) return;
        UpdateFingerStrikeEventGuard(dt);
        // Rest 状態の経過時間分だけ、CombatantStats の体力とスタミナを回復する。
        // フレームが長くても休憩の残り時間を超えて回復しない。
        if (CurrentState == StateType.Rest) Stats.ApplyRest(Math.Min(dt, StateMachine.RemainingDuration));

        // 技操作中の更新
        if (Technique.IsControlTechnique && CurrentState == StateType.Technique)
        {
            // 技の残り時間を更新
            Technique.UpdateControlDuration(dt);
            if (CurrentState != StateType.Technique) return;        // 技終了時は抜ける
        }

        if (CurrentState == StateType.Taunt)
            Technique.IncreaseMultiplierByTaunt(Math.Min(dt, StateMachine.RemainingDuration));

        // 毎フレームのログ生成を避け、状態の監視は StateChanged に任せる。
        StateMachine.Tick(dt);
    }

    /// <summary>Impact後の完了通知が失われた場合だけ、指撃の行動ロックを解除する。</summary>
    void UpdateFingerStrikeEventGuard(float dt)
    {
        // Counterでキャンセルされた後に通知処理が中断されても、指撃状態を残さない。
        // 通常は同じ呼び出し中にHit/Breakへ遷移するため、この復帰は次フレームの保険となる。
        if (CurrentState == StateType.FingerStrike && (FingerStrike.Phase == FingerStrikePhase.Cancelled
            || FingerStrike.Phase == FingerStrikePhase.Completed))
        {
            TryTransitionTo(StateType.None);
            monitoredStrikeSequence = -1;
            fingerStrikeEventElapsed = 0f;
            return;
        }
        if (CurrentState != StateType.FingerStrike || !FingerStrike.IsImpactRequested)
        {
            monitoredStrikeSequence = -1;
            fingerStrikeEventElapsed = 0f;
            return;
        }
        if (monitoredStrikeSequence != FingerStrike.SequenceId)
        {
            monitoredStrikeSequence = FingerStrike.SequenceId;
            fingerStrikeEventElapsed = 0f;
        }
        fingerStrikeEventElapsed += Math.Max(0f, dt);
        if (fingerStrikeEventElapsed < FingerStrikeEventTimeout) return;

        // 命中済みなら通常の完了通知を通し、未命中ならダメージを発生させずに中止する。
        // 完了通知は連撃やAIの次行動にも接続されているため、命中済みは完了通知を経由する。
        Debug.LogWarning($"FingerStrike AnimationEvent timeout: {Side}, {FingerStrike.SequenceId}, {FingerStrike.Phase}");
        FingerStrike.NotifyEventTimeout();
        if (FingerStrike.Phase == FingerStrikePhase.ImpactCommitted)
            FingerStrike.CompleteSequence(FingerStrike.SequenceId);
        else
        {
            FingerStrike.Cancel();
            TryTransitionTo(StateType.None);
        }
        monitoredStrikeSequence = -1;
        fingerStrikeEventElapsed = 0f;
    }

    /// <summary>
    /// キャラの体力管理を行う
    /// </summary>
    public sealed class CombatantStats
    {
        public float MaxHealth { get; }
        public float Health { get; private set; }

        public float MaxStamina { get; }
        public float Stamina { get; private set; }

        public float RestHealthRatePerSecond { get; }
        public float RestStaminaRatePerSecond { get; }

        public event Action<float, float> HealthChanged; // (current, max)
        public event Action<float, bool> DamageTaken; // 実際に受けたダメージ量
        /// <summary>現在値、最大値、実際の増減量の絶対値を通知する。</summary>
        public event Action<float, float, float> StaminaChanged;

        /// <summary>体力、スタミナと休憩回復率を初期化する。</summary>
        public CombatantStats(float maxHealth, float maxStamina, float restHealthRatePerSecond, float restStaminaRatePerSecond)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
            MaxStamina = maxStamina;
            Stamina = maxStamina;
            RestHealthRatePerSecond = restHealthRatePerSecond;
            RestStaminaRatePerSecond = restStaminaRatePerSecond;
        }

        /// <summary>実際に減った体力を通知し、被弾イベントを発行する。</summary>
        public void ApplyDamage(float amount, DamageKind kind)
        {
            if (amount <= 0f || Health <= 0f) return;
            float previousHealth = Health;
            Health = Math.Max(0f, Health - amount);
            float actualDamage = previousHealth - Health;
            if (actualDamage <= 0f) return;

            HealthChanged?.Invoke(Health, MaxHealth);
            
            bool isRandomPosition = kind == DamageKind.Technique || kind == DamageKind.CounterTechnique;
            DamageTaken?.Invoke(actualDamage, isRandomPosition);
        }

        /// <summary>スタミナを減らして変更を通知する。</summary>
        public void ApplyDecreaseStamina(float amount)
        {
            if (amount <= 0f) return;
            float previous = Stamina;
            Stamina = Math.Max(0f, Stamina - amount);
            if (Stamina != previous) StaminaChanged?.Invoke(Stamina, MaxStamina, previous - Stamina);
        }

        /// <summary>
        /// 秒間回復率を最大値に掛け、経過時間に応じて回復する。0.1 は最大値の10%/秒を表す。
        /// </summary>
        /// <param name="dt">回復する時間（秒）。</param>
        public void ApplyRest(float dt)
        {
            if (dt <= 0f) return;

            float healthRecovered = MaxHealth * RestHealthRatePerSecond * dt;
            float staminaRecovered = MaxStamina * RestStaminaRatePerSecond * dt;
            float previousHealth = Health;
            float previousStamina = Stamina;
            Health += healthRecovered;
            Stamina += staminaRecovered;
            Health = Math.Min(MaxHealth, Health);
            Stamina = Math.Min(MaxStamina, Stamina);

            // 上限到達後は通知せず、回復中の通知量も実際に増えた値に限定する。
            if (Stamina != previousStamina) StaminaChanged?.Invoke(Stamina, MaxStamina, Stamina - previousStamina);
            if (Health != previousHealth) HealthChanged?.Invoke(Health, MaxHealth);
        }
    }
}
