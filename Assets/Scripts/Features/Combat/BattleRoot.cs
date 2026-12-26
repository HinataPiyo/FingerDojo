using System;
using System.Collections;

/// <summary>戦闘参加者の陣営を表す。</summary>
public enum CombatantSide { Self, Opponent }
/// <summary>戦闘参加者の現在の行動状態を表す。</summary>
public enum StateType { None = -1, Hit, FingerStrike, Counter,  CounterSuccess, BreakOut, Rest, Taunt, Technique, TechniqueSuccess, TechniqueFail }

/// <summary>
/// 戦闘の進行を管理するクラス
/// </summary>
public class BattleSession
{
    public CombatantContext Self { get; }
    public CombatantContext Opponent { get; }
    public CombatActionResolver ActionResolver { get; } = new();
    public float OpponentStaminaCostMultiplier { get; set; } = 1f;
    public bool IsMatchEnded => Self.Stats.Health <= 0f || Opponent.Stats.Health <= 0f;

    /// <summary>戦闘データと連撃コルーチンの実行先を設定する。</summary>
    public BattleSession(CombatantData self, CombatantData opp, Action<IEnumerator> startCoroutine, float opponentStaminaMaxMultiplier = 1f, float opponentRestMultiplier = 1f, float opponentStaminaCostMultiplier = 1f, float opponentRestHealthMultiplier = 1f)
    {
        if (startCoroutine == null) throw new ArgumentNullException(nameof(startCoroutine));

        Self = new CombatantContext(CombatantSide.Self, self);
        Opponent = new CombatantContext(CombatantSide.Opponent, opp, opponentStaminaMaxMultiplier, opponentRestMultiplier, opponentStaminaCostMultiplier, opponentRestHealthMultiplier);
        OpponentStaminaCostMultiplier = Math.Max(0f, opponentStaminaCostMultiplier);
        Self.FingerStrike.ImpactResolved += () => { if (!IsMatchEnded) ActionResolver.OnFingerStrikeHit(Self, Opponent); };
        Opponent.FingerStrike.ImpactResolved += () => { if (!IsMatchEnded) ActionResolver.OnFingerStrikeHit(Opponent, Self); };
        Self.FingerStrike.SequenceCompleted += () => CompleteFingerStrike(Self);
        Opponent.FingerStrike.SequenceCompleted += () => CompleteFingerStrike(Opponent);
        Self.Technique.TechniqueApplyDamage += () => startCoroutine(ActionResolver.OnTechniqueSuccessSequence(Self, Opponent));
        Self.Technique.TechniqueFailed += () => ActionResolver.OnTechniqueMiss(Self);
        Opponent.Technique.TechniqueApplyDamage += () => startCoroutine(ActionResolver.OnTechniqueSuccessSequence(Opponent, Self));
        Opponent.Technique.TechniqueFailed += () => ActionResolver.OnTechniqueMiss(Opponent);
    }

    /// <summary>指定した陣営の戦闘モデルを取得する。</summary>
    public CombatantContext Get(CombatantSide side) => side == CombatantSide.Self ? Self : Opponent;

    /// <summary>UI表示とRequestActionが共有する行動受付条件。</summary>
    public bool CanRequestAction(CombatantSide actor, StateType action, bool active = true)
    {
        if (IsMatchEnded) return false;
        var combatant = Get(actor);
        var opponent = Get(actor == CombatantSide.Self ? CombatantSide.Opponent : CombatantSide.Self);

        if (action == StateType.FingerStrike && !active)
            return combatant.CurrentState == StateType.FingerStrike
                && combatant.FingerStrike.IsSequenceActive
                && !combatant.FingerStrike.IsImpactRequested;
        if (action == StateType.Counter && (combatant.CounterRetaliationActive || opponent.CounterRetaliationActive)) return false;
        if (combatant.CurrentState != StateType.None) return false;

        switch (action)
        {
            case StateType.FingerStrike:
            case StateType.Counter:
            case StateType.Rest:
            case StateType.Taunt:
            case StateType.Technique:
                break;
            default:
                return false;
        }

        float cost = GetStaminaCost(action) * (actor == CombatantSide.Opponent ? OpponentStaminaCostMultiplier : 1f);
        return combatant.Stats.Stamina >= cost;
    }

    /// <summary>
    /// requestされた行動を処理する
    /// </summary>
    public bool RequestAction(CombatantSide actor, StateType action, bool active = true)
    {
        var combatant = Get(actor);
        if (action == StateType.FingerStrike && !active)
        {
            if (!CanRequestAction(actor, action, false)) return false;
            return combatant.FingerStrike.RequestImpact();
        }

        // PlayerCommandInputはNone以外を行動中として扱う。AI経由も同じ制約にし、
        // 攻撃予兆中などに別行動で現在状態を上書きできないようにする。
        if (!CanRequestAction(actor, action)) return false;
        // 行動ごとのコストを実行前に確認し、受理できる行動だけスタミナを消費する。
        float staminaCost = GetStaminaCost(action) * (actor == CombatantSide.Opponent ? OpponentStaminaCostMultiplier : 1f);
        switch (action)
        {
            case StateType.FingerStrike:
                if (combatant.CurrentState == StateType.FingerStrike) return false;
                if (!combatant.TryTransitionTo(action)) return false;
                combatant.Stats.ApplyDecreaseStamina(staminaCost);
                combatant.FingerStrike.Begin();
                return true;
            case StateType.Rest:
                combatant.TryTransitionTo(action);
                combatant.Rest.StartRest();
                return true;
            case StateType.Counter:
            {
                if (!combatant.TryTransitionTo(action)) return false;
                combatant.Stats.ApplyDecreaseStamina(staminaCost);
                combatant.Counter.StartCounter();
                return true;
            }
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

    /// <summary>両者の戦闘状態を経過時間分進める。</summary>
    public void Tick(float deltaTime)
    {
        if (IsMatchEnded) return;
        Self.Tick(deltaTime);
        Opponent.Tick(deltaTime);
    }

    /// <summary>指撃が継続中なら完了状態へ戻す。</summary>
    void CompleteFingerStrike(CombatantContext combatant)
    {
        if (combatant.CurrentState == StateType.FingerStrike)
            combatant.TryTransitionTo(StateType.None);
    }
}
