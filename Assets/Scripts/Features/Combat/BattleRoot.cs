using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public enum CombatantSide { Self, Opponent }
public enum StateType { None = -1, Hit, FingerStrike, Counter,  CounterSuccess, BreakOut, Rest, Taunt, Technique }

/// <summary>Owns combat rules and routes commands from any actor/controller.</summary>
public sealed class BattleRoot
{
    public CombatantContext Self { get; }
    public CombatantContext Opponent { get; }
    public TechniqueController Technique { get; } = new();

    public BattleRoot(CombatantData self, CombatantData opp)
    {
        Self = new CombatantContext(CombatantSide.Self, self);
        Opponent = new CombatantContext(CombatantSide.Opponent, opp);

        // !改修予定
        Opponent.CommandChanged += (prev, next) => {
            if(prev == StateType.FingerStrike && next == StateType.None)
            {
                Opponent.FingerStrike.Notify(false);
                Opponent.TrySetCommand(StateType.None);
                Technique.OnFingerStrikeHit(Opponent, Self);
                Debug.Log("Opponent finger strike ended");
            }
        };
    }

    public CombatantContext Get(CombatantSide side) => side == CombatantSide.Self ? Self : Opponent;

    /// <summary>
    /// 発動するコマンドを試みる
    /// </summary>
    /// <param name="actor">誰が行うか</param>
    public bool TryRequestCommand(CombatantSide actor, StateType command, bool active = true)
    {
        var combatant = Get(actor);
        if (command == StateType.FingerStrike && !active)
        {
            if (combatant.CurrentCommand != StateType.FingerStrike) return false;
            combatant.FingerStrike.Notify(false);
            combatant.TrySetCommand(StateType.None);
            Technique.OnFingerStrikeHit(combatant, Get(actor == CombatantSide.Self ? CombatantSide.Opponent : CombatantSide.Self));
            return true;
        }

        if (combatant.CurrentCommand == StateType.Rest || combatant.CurrentCommand == StateType.BreakOut) return false;
        switch (command)
        {
            case StateType.FingerStrike:
                if (combatant.CurrentCommand == StateType.FingerStrike) return false;
                combatant.TrySetCommand(command);
                combatant.FingerStrike.Notify(true);
                return true;
            case StateType.Rest:
                combatant.TrySetCommand(command);
                combatant.Rest.StartRest();
                return true;
            case StateType.Counter:
                combatant.TrySetCommand(command);
                combatant.Counter.StartCounter();
                return true;
            case StateType.Taunt:
                combatant.TrySetCommand(command);
                combatant.Taunt.StartTaunt();
                return true;
            default: return false;
        }
    }

    public void SubmitQteInput(CombatantSide actor, int inputId) { }

    public void Tick(float deltaTime)
    {
        Self.Tick(deltaTime);
        Opponent.Tick(deltaTime);
        if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed && Opponent.CurrentCommand != StateType.FingerStrike)
            TryRequestCommand(CombatantSide.Opponent, StateType.FingerStrike);
    }
}
