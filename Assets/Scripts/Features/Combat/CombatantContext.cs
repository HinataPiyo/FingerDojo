using UnityEngine;
using CombatState;
using System;
using NUnit.Framework.Constraints;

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

    // --- Commands --- 

    public StateType CurrentCommand { get; private set; } = StateType.None;
    public event Action<StateType, StateType> CommandChanged;
    float commandElapsed;
    float commandDuration;

    public bool TrySetCommand(StateType cmd)
    {
        if (CurrentCommand == cmd) return false;
        var previous = CurrentCommand;
        CurrentCommand = cmd;
        commandElapsed = 0f;
        commandDuration = GetDuration(cmd);
        CommandChanged?.Invoke(previous, cmd);
        return true;
    }

    float GetDuration(StateType command)
    {
        switch (command)
        {
            case StateType.FingerStrike: return CombatantData.ActiveTime.FingerStrike;
            case StateType.Counter: return CombatantData.ActiveTime.Counter;
            case StateType.BreakOut: return Data.BreakDuration;
            case StateType.Rest: return Data.RestDuration;
            case StateType.Taunt: return Data.TauntDuration;
            case StateType.Hit: return CombatantData.ActiveTime.Hit;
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

        Break.OnBreakOut += PublishBreakOut;
    }

    void PublishBreakOut(bool active)
    {
        if (active) TrySetCommand(StateType.BreakOut);
        else TrySetCommand(StateType.None);
    }

    public void Tick(float dt)
    {
        if (CurrentCommand != StateType.None && commandDuration > 0f)
        {
            commandElapsed += dt;
            if (commandElapsed >= commandDuration)
            {
                if (CurrentCommand == StateType.Rest) Rest.StopRest();
                else if (CurrentCommand == StateType.BreakOut) Break.ResetBreakCount();
                else if (CurrentCommand == StateType.Taunt) Taunt.StopTaunt();

                if(Side == CombatantSide.Self && CurrentCommand == StateType.FingerStrike) return;
                
                TrySetCommand(StateType.None);
                return;
            }
        }

        Debug.Log($"CurrentCommand: {CurrentCommand}, Side: {Side}");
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
