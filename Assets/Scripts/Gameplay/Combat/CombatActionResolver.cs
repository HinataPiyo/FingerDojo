using UnityEngine;
using System;
using System.Collections;
using CombatState;
using System.Runtime.CompilerServices;

/// <summary>ダメージの発生理由を区別する。</summary>
public enum DamageKind { FingerStrike, Counter, CounterTechnique, Technique, InterruptedAttack }

/// <summary>
/// 試合ごとに一つ生成
/// 「発動者（caster）」と「対象（target）」の2者間ルール
/// 技フェーズの遷移通知などを行う
/// QTEのやり直し、ブレイク切れとの競合判定、成功時の「対象側煽り率リセット」の指示
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class CombatActionResolver
{
    /// <summary>Technique初撃をCounterされた際の反撃1段あたりの固定ダメージ。</summary>
    public const float TechniqueCounterRetaliationDamage = 1f;

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    static WaitForSeconds TechniqueNextDamageDelay = new(0.05f);

    /// <summary>成功演出と連撃を完了してから行動ロックを解除する。Counterは初撃時に判定する。</summary>
    public IEnumerator OnTechniqueSuccessSequence(CombatantContext attacker, CombatantContext defender)
    {
        float successAnimation = CombatantData.ActiveTime.TechniqueSuccess;

        if (successAnimation > 0f) yield return new WaitForSeconds(successAnimation);
        // 待機中にBreak等で状態が変わった場合は、古い技の初撃を発生させない。
        if (attacker.CurrentState == StateType.TechniqueSuccess)
            yield return OnTechniqueHit(attacker, defender);
        else
        {
            attacker.Technique.ResetMultiplierByTaunt();
            attacker.Technique.CompleteAttackSequence();
        }

        // 連撃完了時も、BreakOutなど別の状態へ移っていれば上書きしない。
        if (attacker.Stats.Health > 0f && attacker.CurrentState == StateType.TechniqueSuccess)
            attacker.TryTransitionTo(StateType.None);
    }

    /// <summary>指撃の命中時にカウンターを判定し、結果に応じたダメージを処理する。</summary>
    public void OnFingerStrikeHit(CombatantContext attacker, CombatantContext defender)
    {
        if (defender.CurrentState == StateType.Counter)
        {
            // カウンターが発動する場合の処理
            OnCounterHit(defender, attacker);
            return;
        }

        CombatEffects.Play(CombatEffectCue.FingerStrike);
        var resolver = new CombatResolver(attacker, defender, DamageKind.FingerStrike);
        resolver.ApplyDamage();
    }

    /// <summary>カウンター成功を通知し、元の攻撃者に確定した反撃を適用する。</summary>
    /// <param name="attacker">カウンターを行った側。</param>
    /// <param name="defender">元の指撃の攻撃者。</param>
    public void OnCounterHit(CombatantContext attacker, CombatantContext defender)
    {
        CombatEffects.Play(CombatEffectCue.Counter);
        if (AudioManager.Instance != null) AudioManager.Instance.Counter_Success();
        defender.FingerStrike.Cancel();
        attacker.Counter.CounterSuccess();
        var resolver = new CombatResolver(attacker, defender, DamageKind.Counter);
        resolver.ApplyDamage();
    }

    /// <summary>技の連撃を0.05秒間隔で適用し、初撃だけCounterを判定する。</summary>
    public IEnumerator OnTechniqueHit(CombatantContext attacker, CombatantContext defender)
    {
        int count = attacker.Data.TechniqueCount;
        var resolver = new CombatResolver(attacker, defender, DamageKind.Technique);

        for (int i = 0; i < count; i++)
        {
            if (attacker.Stats.Health <= 0f || defender.Stats.Health <= 0f
                || attacker.CurrentState != StateType.TechniqueSuccess) break;

            // 最初の一撃だけカウンター判定する
            if (i == 0 && defender.CurrentState == StateType.Counter)
            {
                attacker.CounterRetaliationActive = true;
                defender.CounterRetaliationActive = true;
                defender.Counter.CounterSuccess();
                if (AudioManager.Instance != null) AudioManager.Instance.Counter_Success();
                bool broke = attacker.Break.BreakCountDown();
                for (int counterHit = 0; counterHit < 5; counterHit++)
                {
                    if (attacker.Stats.Health <= 0f || defender.Stats.Health <= 0f) break;
                    // 強い演出は初段だけ再生し、BreakOutの演出も上書きしない。
                    if (!broke && counterHit == 0)
                    {
                        CombatEffects.Play(CombatEffectCue.TakeDamage);
                    }
                    attacker.Stats.ApplyDamage(TechniqueCounterRetaliationDamage, DamageKind.CounterTechnique);
                    if (AudioManager.Instance != null) AudioManager.Instance.Hit();
                    if (counterHit < 4) yield return TechniqueNextDamageDelay;
                }
                attacker.Technique.ResetMultiplierByTaunt();
                attacker.Technique.CompleteAttackSequence();
                attacker.CounterRetaliationActive = false;
                defender.CounterRetaliationActive = false;
                yield break;
            }
            // 技の初撃が命中した瞬間に衝撃音を一度再生する。
            // 各段の被ダメージ音はダメージ適用側で再生する。
            if (i == 0 && AudioManager.Instance != null) AudioManager.Instance.Technique_Impacted();
            // 各段のダメージと音は維持し、画面演出の再起動は初段に限定する。
            if (i == 0) CombatEffects.Play(CombatEffectCue.Technique);
            resolver.ApplyDamage();
            if (i + 1 < count) yield return TechniqueNextDamageDelay;
        }

        attacker.Technique.ResetMultiplierByTaunt();
        attacker.Technique.CompleteAttackSequence();

        // 技成功時ブレイクは一旦行わないようにする
        // bool broken = defender.Break.BreakCountDown();
        // if (!broken) defender.TryTransitionTo(StateType.Hit);
    }

    /// <summary>技の入力ミス・時間切れによるブレイクカウントを処理する。</summary>
    public void OnTechniqueMiss(CombatantContext combatant)
    {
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

    /// <summary>攻撃側、対象、ダメージ種別を保持する。</summary>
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
            bool preserveTechniqueSuccess = defender.CurrentState == StateType.TechniqueSuccess;
            float counterDamage = Math.Max(0f, defender.Data.Power * Counter.CounterDamageRatio);
            defender.Stats.ApplyDamage(counterDamage, kind);
            bool broken = defender.Break.BreakCountDown();
            if (!broken && !preserveTechniqueSuccess) defender.TryTransitionTo(StateType.Hit);
        }
        else if (kind == DamageKind.CounterTechnique)
        {
            defender.Stats.ApplyDamage(CombatActionResolver.TechniqueCounterRetaliationDamage, kind);
        }
        else if (kind == DamageKind.Technique)
        {
            float finalAmount = Math.Max(0f, attacker.Data.Power * attacker.Technique.Multiplier);
            defender.Stats.ApplyDamage(finalAmount, kind);
            // 実際にダメージを適用した段ごとに被弾音を再生する。
            if (finalAmount > 0f && AudioManager.Instance != null) AudioManager.Instance.Hit();

        }
        else
        {
            float finalAmount = Math.Max(0f, kind == DamageKind.FingerStrike
                ? attacker.FingerStrike.CalculatePower() : attacker.Data.Power);
            defender.Stats.ApplyDamage(finalAmount, kind);
            if (finalAmount > 0f && AudioManager.Instance != null) AudioManager.Instance.Hit();
            // 通常被弾はダメージを与えるが、すでに開始した攻撃の予兆/解決は中断しない。
            // Technique継続ルールも維持し、Counter/Breakなどの専用中断経路とは分離する。
            // TechniqueSuccess演出中もDamageは通すが、Success状態とAnimationはHitへ上書きしない。
            if (defender.CurrentState != StateType.Technique
                && defender.CurrentState != StateType.TechniqueSuccess
                && defender.CurrentState != StateType.FingerStrike)
                defender.TryTransitionTo(StateType.Hit);
        }

    }
}
