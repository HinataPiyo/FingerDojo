using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum CombatantSide { Self, Opponent }
public enum StateType { None = -1, Hit, FingerStrike, Counter,  CounterSuccess, BreakOut, Rest, Taunt, Technique, TechniqueSuccess, TechniqueFail }

/// <summary>Owns combat rules and routes commands from any actor/controller.</summary>
public class BattleSession
{
    public CombatantContext Self { get; }
    public CombatantContext Opponent { get; }
    public CombatActionResolver Technique { get; } = new();
    public CombatActionResolver ActionResolver => Technique;

    public BattleSession(CombatantData self, CombatantData opp)
    {
        Self = new CombatantContext(CombatantSide.Self, self);
        Opponent = new CombatantContext(CombatantSide.Opponent, opp);
    }

    public CombatantContext Get(CombatantSide side) => side == CombatantSide.Self ? Self : Opponent;

    /// <summary>
    /// Requests an action from a combatant and applies the existing acceptance rules.
    /// </summary>
    public bool RequestAction(CombatantSide actor, StateType action, bool active = true)
    {
        var combatant = Get(actor);
        if (action == StateType.FingerStrike && !active)
        {
            if (combatant.CurrentState != StateType.FingerStrike) return false;
            combatant.FingerStrike.Notify(false);
            combatant.TryTransitionTo(StateType.None);
            Technique.OnFingerStrikeHit(combatant, Get(actor == CombatantSide.Self ? CombatantSide.Opponent : CombatantSide.Self));
            return true;
        }

        if (combatant.CurrentState == StateType.Rest || combatant.CurrentState == StateType.BreakOut) return false;
        switch (action)
        {
            case StateType.FingerStrike:
                if (combatant.CurrentState == StateType.FingerStrike) return false;
                combatant.TryTransitionTo(action);
                combatant.FingerStrike.Notify(true);
                return true;
            case StateType.Rest:
                combatant.TryTransitionTo(action);
                combatant.Rest.StartRest();
                return true;
            case StateType.Counter:
                combatant.TryTransitionTo(action);
                combatant.Counter.StartCounter();
                return true;
            case StateType.Taunt:
                combatant.TryTransitionTo(action);
                combatant.Taunt.StartTaunt();
                return true;
            case StateType.Technique:
                combatant.TryTransitionTo(action);
                combatant.Technique.StartTechnique();
                return true;
            default: return false;
        }
    }

    [Obsolete("Use RequestAction instead.")]
    public bool TryRequestCommand(CombatantSide actor, StateType command, bool active = true)
        => RequestAction(actor, command, active);

    public void SubmitQteInput(CombatantSide actor, int inputId) { }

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

/// <summary>Compatibility name retained for existing scene and external callers.</summary>
[Obsolete("Use BattleSession instead.")]
public sealed class BattleRoot : BattleSession
{
    public BattleRoot(CombatantData self, CombatantData opp) : base(self, opp) { }
}
