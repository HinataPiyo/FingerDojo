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

    // Compatibility aliases for existing callers.
    [Obsolete("Use CurrentState instead.")]
    public StateType CurrentCommand => CurrentState;
    public event Action<StateType, StateType> StateChanged
    {
        add => StateMachine.StateChanged += value;
        remove => StateMachine.StateChanged -= value;
    }
    [Obsolete("Use StateChanged instead.")]
    public event Action<StateType, StateType> CommandChanged
    {
        add => StateMachine.StateChanged += value;
        remove => StateMachine.StateChanged -= value;
    }

    public bool TryTransitionTo(StateType state) => StateMachine.TryTransitionTo(state);

    [Obsolete("Use TryTransitionTo instead.")]
    public bool TrySetCommand(StateType cmd) => TryTransitionTo(cmd);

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
        Stats = new CombatantStats(Data.Health);
        Rest = new Rest(Data.RestDuration);
        Counter = new Counter();
        Break = new Break(Data.BreakCount);
        Taunt = new Taunt();
        Technique = new Technique();
        StateMachine = new CombatStateMachine(GetDuration, OnStateExpired);

        Break.OnBreakOut += PublishBreakOut;
    }


    void PublishBreakOut(bool active)
    {
        if (active) TryTransitionTo(StateType.BreakOut);
        else TryTransitionTo(StateType.None);
    }

    void OnStateExpired(StateType state)
    {
        if (state == StateType.Rest) Rest.StopRest();
        else if (state == StateType.BreakOut) Break.ResetBreakCount();
        else if (state == StateType.Taunt) Taunt.StopTaunt();
        else if (state == StateType.Counter) Counter.CounterFail();
    }

    public void Tick(float dt)
    {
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

        public event Action<float, float, float> HealthChanged; // (current, max, amount)

        public CombatantStats(float maxHealth)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
        }

        public void ApplyDamage(float amount)
        {
            if (amount <= 0f || Health <= 0f) return;
            Health = Math.Max(0f, Health - amount);
            HealthChanged?.Invoke(Health, MaxHealth, amount);
        }
    }
}
