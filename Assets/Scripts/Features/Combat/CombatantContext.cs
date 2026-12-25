using UnityEngine;
using CombatState;
using System;
using UnityEditor.Build;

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

    public event Action<StateType, StateType> StateChanged
    {
        add => StateMachine.StateChanged += value;
        remove => StateMachine.StateChanged -= value;
    }

    public bool TryTransitionTo(StateType state) => StateMachine.TryTransitionTo(state);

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

    public CombatantContext(CombatantSide side, CombatantData data)
    {
        Side = side;
        Data = data;

        FingerStrike = new FingerStrike(Data.Power);
        Stats = new CombatantStats(Data.Health, Data.Stamina, Data.RestHealthRatePerSecond, Data.RestStaminaRatePerSecond);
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

    void OnTechniqueSucceeded() => TryTransitionTo(StateType.TechniqueSuccess);
    void OnTechniqueFailed() => TryTransitionTo(StateType.TechniqueFail);

    void OnStateChanged(StateType previous, StateType current)
    {
        // 一旦、攻撃を受けても中断しない
        // if (previous == StateType.Technique) Technique.Cancel();
    }

    void PublishBreakOut(bool active)
    {
        // ブレイク成立時に定義済みコストを消費してから BreakOut 状態へ移行する。
        if (active)
        {
            Stats.ApplyDecreaseStamina(CombatantData.StaminaCostByAction.Break);
            TryTransitionTo(StateType.BreakOut);
        }
        else TryTransitionTo(StateType.None);
    }

    void OnStateExpired(StateType state)
    {
        if (state == StateType.Rest) Rest.StopRest();
        else if (state == StateType.BreakOut) Break.ResetBreakCount();
        else if (state == StateType.Taunt) Taunt.StopTaunt();
        else if (state == StateType.Counter) Counter.CounterFail();
        else if (state == StateType.TechniqueSuccess) Technique.NotifyApplyDamage();
    }

    public void Tick(float dt)
    {
        // Rest 状態の経過時間分だけ、CombatantStats の体力とスタミナを回復する。
        if (CurrentState == StateType.Rest) Stats.ApplyRest(dt);

        // 技操作中の更新
        if (Technique.IsControlTechnique && CurrentState == StateType.Technique)
        {
            // 技の残り時間を更新
            Technique.UpdateControlDuration(dt);
            if (CurrentState != StateType.Technique) return;        // 技終了時は抜ける
        }

        if (CurrentState == StateType.Taunt)
            Technique.IncreaseMultiplierByTaunt(Math.Min(dt, StateMachine.RemainingDuration));

        if (StateMachine.Tick(dt)) return;

        Debug.Log($"CurrentState: {CurrentState}, Side: {Side}");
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
        public event Action<float, float, float> StaminaChanged; // (current, max)

        public CombatantStats(float maxHealth, float maxStamina, float restHealthRatePerSecond, float restStaminaRatePerSecond)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
            MaxStamina = maxStamina;
            Stamina = maxStamina;
            RestHealthRatePerSecond = restHealthRatePerSecond;
            RestStaminaRatePerSecond = restStaminaRatePerSecond;
        }

        public void ApplyDamage(float amount, DamageKind kind)
        {
            if (amount <= 0f || Health <= 0f) return;
            float previousHealth = Health;
            Health = Math.Max(0f, Health - amount);
            float actualDamage = previousHealth - Health;
            if (actualDamage <= 0f) return;

            HealthChanged?.Invoke(Health, MaxHealth);
            
            bool isRandomPosition = kind == DamageKind.Technique;
            DamageTaken?.Invoke(actualDamage, isRandomPosition);
        }

        public void ApplyDecreaseStamina(float amount)
        {
            Stamina = Math.Max(0f, Stamina - amount);
            StaminaChanged?.Invoke(Stamina, MaxStamina, amount);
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
            Health += healthRecovered;
            Stamina += staminaRecovered;
            Health = Math.Min(MaxHealth, Health);
            Stamina = Math.Min(MaxStamina, Stamina);

            StaminaChanged?.Invoke(Stamina, MaxStamina, staminaRecovered);
            if (Health != previousHealth) HealthChanged?.Invoke(Health, MaxHealth);
        }
    }
}
