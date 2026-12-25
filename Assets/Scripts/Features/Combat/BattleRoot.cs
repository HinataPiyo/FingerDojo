using UnityEngine.InputSystem;
using System;
using System.Collections;

public enum CombatantSide { Self, Opponent }
public enum StateType { None = -1, Hit, FingerStrike, Counter,  CounterSuccess, BreakOut, Rest, Taunt, Technique, TechniqueSuccess, TechniqueFail }

/// <summary>
/// 戦闘の進行を管理するクラス
/// </summary>
public class BattleSession
{
    public CombatantContext Self { get; }
    public CombatantContext Opponent { get; }
    public CombatActionResolver ActionResolver { get; } = new();

    /// <summary>戦闘データと連撃コルーチンの実行先を設定する。</summary>
    public BattleSession(CombatantData self, CombatantData opp, Action<IEnumerator> startCoroutine)
    {
        if (startCoroutine == null) throw new ArgumentNullException(nameof(startCoroutine));

        Self = new CombatantContext(CombatantSide.Self, self);
        Opponent = new CombatantContext(CombatantSide.Opponent, opp);
        Self.Technique.TechniqueApplyDamage += () => startCoroutine(ActionResolver.OnTechniqueHit(Self, Opponent));
        Self.Technique.TechniqueFailed += () => ActionResolver.OnTechniqueMiss(Self);
        Opponent.Technique.TechniqueApplyDamage += () => startCoroutine(ActionResolver.OnTechniqueHit(Opponent, Self));
        Opponent.Technique.TechniqueFailed += () => ActionResolver.OnTechniqueMiss(Opponent);
    }

    public CombatantContext Get(CombatantSide side) => side == CombatantSide.Self ? Self : Opponent;

    /// <summary>
    /// requestされた行動を処理する
    /// </summary>
    public bool RequestAction(CombatantSide actor, StateType action, bool active = true)
    {
        var combatant = Get(actor);
        if (action == StateType.FingerStrike && !active)
        {
            if (combatant.CurrentState != StateType.FingerStrike) return false;
            combatant.FingerStrike.Notify(false);
            combatant.TryTransitionTo(StateType.None);
            ActionResolver.OnFingerStrikeHit(combatant, Get(actor == CombatantSide.Self ? CombatantSide.Opponent : CombatantSide.Self));
            return true;
        }

        if (combatant.CurrentState == StateType.Rest || combatant.CurrentState == StateType.BreakOut) return false;
        // 行動ごとのコストを実行前に確認し、受理できる行動だけスタミナを消費する。
        float staminaCost = GetStaminaCost(action);
        if (combatant.Stats.Stamina < staminaCost) return false;
        switch (action)
        {
            case StateType.FingerStrike:
                if (combatant.CurrentState == StateType.FingerStrike) return false;
                if (!combatant.TryTransitionTo(action)) return false;
                combatant.Stats.ApplyDecreaseStamina(staminaCost);
                combatant.FingerStrike.Notify(true);
                return true;
            case StateType.Rest:
                combatant.TryTransitionTo(action);
                combatant.Rest.StartRest();
                return true;
            case StateType.Counter:
                if (!combatant.TryTransitionTo(action)) return false;
                combatant.Stats.ApplyDecreaseStamina(staminaCost);
                combatant.Counter.StartCounter();
                return true;
            case StateType.Taunt:
                if (!combatant.TryTransitionTo(action)) return false;
                combatant.Stats.ApplyDecreaseStamina(staminaCost);
                combatant.Taunt.StartTaunt();
                return true;
            case StateType.Technique:
                if (!combatant.TryTransitionTo(action)) return false;
                combatant.Stats.ApplyDecreaseStamina(staminaCost);
                combatant.Technique.StartTechnique();
                return true;
            default: return false;
        }
    }

    /// <summary>
    /// 行動のスタミナコストを返す
    /// </summary>
    /// <param name="action">行動</param>
    /// <returns>スタミナコスト</returns>
    public static float GetStaminaCost(StateType action)
    {
        switch (action)
        {
            case StateType.FingerStrike: return CombatantData.StaminaCostByAction.FingerStrike;
            case StateType.Counter: return CombatantData.StaminaCostByAction.Counter;
            case StateType.BreakOut: return CombatantData.StaminaCostByAction.Break;
            case StateType.Taunt: return CombatantData.StaminaCostByAction.Taunt;
            case StateType.Technique: return CombatantData.StaminaCostByAction.Technique;
            default: return 0f;
        }
    }

    public void Tick(float deltaTime)
    {
        Self.Tick(deltaTime);
        Opponent.Tick(deltaTime);
        if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed && Opponent.CurrentState != StateType.Counter)
            RequestAction(CombatantSide.Opponent, StateType.Counter);
        else if(Keyboard.current != null && Keyboard.current.bKey.isPressed)
            RequestAction(CombatantSide.Opponent, StateType.FingerStrike);
        else if(Keyboard.current != null && Keyboard.current.vKey.isPressed)
            RequestAction(CombatantSide.Opponent, StateType.FingerStrike, false);
    }
}