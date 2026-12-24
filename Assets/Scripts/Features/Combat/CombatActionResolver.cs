using UnityEngine;
using System;

/// <summary>
/// 試合ごとに一つ生成
/// 「発動者（caster）」と「対象（target）」の2者間ルール
/// 技フェーズの遷移通知などを行う
/// QTEのやり直し、ブレイク切れとの競合判定、成功時の「対象側煽り率リセット」の指示
/// </summary>
public class CombatActionResolver
{
    // 指撃が命中したとき
    public void OnFingerStrikeHit(CombatantContext attacker, CombatantContext defender)
    {
        CameraShake.Instance.ShakeFingerStrike();
        var resolver = new CombatResolver(attacker, defender, DamageKind.FingerStrike);
        resolver.ApplyDamage();
    }

    // 技のQTE成功で巨大ビームが着弾したとき
    public void OnBeamImpact(CombatantContext attacker, CombatantContext defender)
    {
        var resolver = new CombatResolver(attacker, defender, DamageKind.Beam);
        resolver.ApplyDamage();
    }
}

/// <summary>Compatibility alias for callers using the former resolver name.</summary>
[Obsolete("Use CombatActionResolver instead.")]
public sealed class TechniqueController : CombatActionResolver { }

public enum DamageKind { FingerStrike, Counter, Beam, InterruptedAttack }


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
    /// ダメージを適用する
    /// </summary>
    /// <param name="request">ダメージ情報</param>
    public void ApplyDamage()
    {
        // 例：ブレイク中の被ダメージ倍率（仮置き・未決定のため後から差し替え可能）
        // float multiplier = defender.Break.State != BreakState.None ? 1.0f : 1.0f;

        // 例：技発動中に相手が復帰して攻撃を受けた場合の特殊ルール（仕様書の要確認項目）
        // if (request.Kind == DamageKind.InterruptedAttack)
        // {
        //     defender.Break.TryApplyCounterOrInterruptDecrement(); // 実装はルール確定後に合わせる
        // }

        float multiplier = 1.0f;
        float finalAmount = Math.Max(0f, attacker.Data.Power * multiplier);

        if(defender.CurrentState == StateType.Counter)
        {
            // カウンター成功
            attacker.FingerStrike.Notify(false);
            defender.Counter.CounterSuccess();

            attacker.Stats.ApplyDamage(finalAmount * CombatState.Counter.CounterDamageRatio);
            bool broken = attacker.Break.BreakCountDown();
            if(!broken) attacker.TryTransitionTo(StateType.Hit);
        }
        else if(defender.CurrentState == StateType.Technique)
        {
            defender.Stats.ApplyDamage(finalAmount * CombatState.Counter.CounterDamageRatio);
            bool broken = defender.Break.BreakCountDown();
            if(!broken) defender.TryTransitionTo(StateType.Hit);
        }
        else
        {
            defender.Stats.ApplyDamage(finalAmount);
            defender.TryTransitionTo(StateType.Hit);
        }            
    }
}
