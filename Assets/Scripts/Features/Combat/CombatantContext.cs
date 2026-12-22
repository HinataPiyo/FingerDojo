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
    // public BreakController Break { get; } = new();
    
    // --- Commands ---
    public event Action OnFingerStrikeStandby;
    public event Action OnFingerStrikeImpact;

    public event Action OnCounter;
    public event Action OnRest;
    public event Action OnTaunt;
    public event Action OnTechnique;

    public CombatantContext(CombatantSide side, CombatantData data)
    {
        Side = side;
        Data = data;

        FingerStrike = new FingerStrike(Data.Power);
        Stats = new CombatantStats(Data.Health);
    }

    public void PublishFingerStrikeStandby()
    {
        OnFingerStrikeStandby?.Invoke();
    }

    public void PublishFingerStrikeImpact()
    {
        OnFingerStrikeImpact?.Invoke();
    }
    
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
