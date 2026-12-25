using UnityEngine;
using System;
using System.Collections;
using CombatState;
using System.Runtime.CompilerServices;

public enum DamageKind { FingerStrike, Counter, Technique, InterruptedAttack }

/// <summary>
/// 試合ごとに一つ生成
/// 「発動者（caster）」と「対象（target）」の2者間ルール
/// 技フェーズの遷移通知などを行う
/// QTEのやり直し、ブレイク切れとの競合判定、成功時の「対象側煽り率リセット」の指示
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class CombatActionResolver
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    static WaitForSeconds TechniqueNextDamageDelay = new(0.05f);
    /// <summary>指撃の命中時にカウンターを判定し、結果に応じたダメージを処理する。</summary>
    public void OnFingerStrikeHit(CombatantContext attacker, CombatantContext defender)
    {
        if (defender.CurrentState == StateType.Counter)
        {
            // カウンターが発動する場合の処理
            OnCounterHit(defender, attacker);
            return;
        }

        CameraShake.Instance.ShakeFingerStrike();
        var resolver = new CombatResolver(attacker, defender, DamageKind.FingerStrike);
        resolver.ApplyDamage();
    }

    /// <summary>カウンター成功を通知し、元の攻撃者に確定した反撃を適用する。</summary>
    /// <param name="attacker">カウンターを行った側。</param>
    /// <param name="defender">元の指撃の攻撃者。</param>
    public void OnCounterHit(CombatantContext attacker, CombatantContext defender)
    {
        CameraShake.Instance.ShakeFingerStrike();
        defender.FingerStrike.Notify(false);
        attacker.Counter.CounterSuccess();
        var resolver = new CombatResolver(attacker, defender, DamageKind.Counter);
        resolver.ApplyDamage();
    }

    /// <summary>技の連撃を0.1秒間隔で適用し、最後にブレイク判定を行う。</summary>
    public IEnumerator OnTechniqueHit(CombatantContext attacker, CombatantContext defender)
    {
        int count = attacker.Data.TechniqueCount;
        var resolver = new CombatResolver(attacker, defender, DamageKind.Technique);

        for (int i = 0; i < count; i++)
        {
            CameraShake.Instance.ShakeFingerStrike();
            resolver.ApplyDamage();
            if (i + 1 < count) yield return TechniqueNextDamageDelay;
        }

        attacker.Technique.ResetMultiplierByTaunt();

        // 技成功時ブレイクは一旦行わないようにする
        // bool broken = defender.Break.BreakCountDown();
        // if (!broken) defender.TryTransitionTo(StateType.Hit);
    }

    /// <summary>技の入力ミス・時間切れによるブレイクカウントを処理する。</summary>
    public void OnTechniqueMiss(CombatantContext combatant)
    {
        CameraShake.Instance.ShakeFingerStrike();
        combatant.Break.BreakCountDown();
    }
}


/// <summary>
/// ダメージ計算を行うクラス
/// </summary>
public sealed class CombatResolver
{
    readonly CombatantContext attacker;
    readonly CombatantContext defender;
    readonly DamageKind kind;

    public CombatResolver(CombatantContext attacker, CombatantContext defender, DamageKind kind)
    {
        this.attacker = attacker;
        this.defender = defender;
        this.kind = kind;
    }

    /// <summary>
    /// 確定したダメージを種類に応じて適用し、必要なブレイクと状態遷移を処理する。
    /// </summary>
    public void ApplyDamage()
    {
        if (kind == DamageKind.Counter)
        {
            // 反撃は元の攻撃者の攻撃力を基準とし、再度カウンター判定しない。
            float counterDamage = Math.Max(0f, defender.Data.Power * Counter.CounterDamageRatio);
            defender.Stats.ApplyDamage(counterDamage, kind);
            bool broken = defender.Break.BreakCountDown();
            if (!broken) defender.TryTransitionTo(StateType.Hit);
        }
        else if (kind == DamageKind.Technique)
        {
            float finalAmount = Math.Max(0f, attacker.Data.Power * attacker.Technique.Multiplier);
            Debug.Log("Technique damage:" + finalAmount);
            defender.Stats.ApplyDamage(finalAmount, kind);

            Debug.Log("Technique hit");
        }
        else
        {
            float finalAmount = Math.Max(0f, attacker.Data.Power);
            defender.Stats.ApplyDamage(finalAmount, kind);
            if(defender.CurrentState != StateType.Technique)
                defender.TryTransitionTo(StateType.Hit);
        }

        Debug.Log($"<color=red>{kind}</color>");
    }
}
