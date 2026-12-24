using System;

/// <summary>Owns a combatant's primary state and its frame-based lifetime.</summary>
public sealed class CombatStateMachine
{
    readonly Func<StateType, float> durationFor;
    readonly Action<StateType> onExpired;
    float elapsed;
    float duration;

    public StateType CurrentState { get; private set; } = StateType.None;
    public event Action<StateType, StateType> StateChanged;

    public CombatStateMachine(Func<StateType, float> durationFor, Action<StateType> onExpired)
    {
        this.durationFor = durationFor;
        this.onExpired = onExpired;
    }

    public bool TryTransitionTo(StateType next)
    {
        if (CurrentState == next) return false;
        if (CurrentState == StateType.BreakOut && next == StateType.Hit) return false;

        StateType previous = CurrentState;
        CurrentState = next;
        elapsed = 0f;
        duration = durationFor(next);
        StateChanged?.Invoke(previous, next);
        return true;
    }

    public bool Tick(float deltaTime)
    {
        if (CurrentState == StateType.None || duration <= 0f) return false;
        if (CurrentState == StateType.FingerStrike || CurrentState == StateType.Technique) return true;

        elapsed += deltaTime;
        if (elapsed < duration) return false;

        StateType expiredState = CurrentState;
        onExpired(expiredState);
        TryTransitionTo(StateType.None);
        return true;
    }
}
