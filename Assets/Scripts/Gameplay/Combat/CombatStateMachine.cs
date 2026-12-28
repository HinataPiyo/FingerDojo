using System;

/// <summary>戦闘参加者の主状態と、時間で終了する状態の経過時間を管理する。</summary>
public sealed class CombatStateMachine
{
    readonly Func<StateType, float> durationFor;
    readonly Action<StateType> onExpired;
    float elapsed;
    float duration;

    public StateType CurrentState { get; private set; } = StateType.None;
    /// <summary>現在の状態が終了するまでの残り時間を返す。</summary>
    public float RemainingDuration => Math.Max(0f, duration - elapsed);
    public event Action<StateType, StateType> StateChanged;

    /// <summary>
    /// 状態管理
    /// </summary>
    /// <param name="durationFor">継続時間を返す関数</param>
    /// <param name="onExpired">状態終了時の処理</param>
    public CombatStateMachine(Func<StateType, float> durationFor, Action<StateType> onExpired)
    {
        this.durationFor = durationFor;
        this.onExpired = onExpired;
    }

    /// <summary>
    /// 状態を変更しようとする
    /// </summary>
    /// <param name="next">次の状態</param>
    /// <returns>変更できたか</returns>
    public bool TryTransitionTo(StateType next)
        => TryTransitionTo(next, durationFor(next));

    /// <summary>遷移条件を確認し、状態と経過時間を更新して通知する。</summary>
    public bool TryTransitionTo(StateType next, float durationOverride)
    {
        if (CurrentState == next) return false;
        if (CurrentState == StateType.BreakOut && next == StateType.Hit) return false;

        StateType previous = CurrentState;
        CurrentState = next;
        elapsed = 0f;
        duration = Math.Max(0f, durationOverride);
        StateChanged?.Invoke(previous, next);
        return true;
    }

    /// <summary>
    /// 状態を進める
    /// </summary>
    /// <param name="deltaTime">経過時間</param>
    /// <returns>状態が変化したか</returns>
    public bool Tick(float deltaTime)
    {
        if (CurrentState == StateType.None || duration <= 0f) return false;
        // 指撃と技の成功状態は、アニメーションまたは連撃の完了通知で終了する。
        if (CurrentState == StateType.FingerStrike || CurrentState == StateType.Technique
            || CurrentState == StateType.TechniqueSuccess) return false;

        elapsed += deltaTime;
        if (elapsed < duration) return false;

        StateType expiredState = CurrentState;
        onExpired(expiredState);
        // 終了通知が別の状態へ遷移した場合、その遷移を上書きしない。
        if (CurrentState == expiredState) TryTransitionTo(StateType.None);
        return true;
    }
}
