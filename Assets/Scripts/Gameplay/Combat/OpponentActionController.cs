using System;
using System.Collections;
using UnityEngine;
using CombatState;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Presentation;

/// <summary>敵の行動予約、連撃、フェイントと技の進行を管理する。</summary>
public sealed class OpponentActionController
{
    readonly BattleSession battleSession;
    readonly OpponentAIService opponentAI;
    readonly Action<IEnumerator> startCoroutine;
    float attackTelegraphRemaining;
    bool opponentAttackPending;
    bool opponentTechniqueResolving;
    bool opponentCounterPending;
    float opponentCounterDelayRemaining;
    int attackHitsRemaining;
    readonly TechniqueCycleState techniqueCycle = new();
    int clashCheckedSequence = -1, clashPlayerSequence = -1, counterTargetSequence = -1;
    bool feintInProgress, feintSucceeded, feintFollowUpPending;
    float feintFollowUpRemaining;
    const float FeintObservationLimit = 1.5f;

    /// <summary>試合とAI、技進行のコルーチン実行先を接続する。</summary>
    public OpponentActionController(BattleSession session, OpponentAIService ai, Action<IEnumerator> startCoroutine)
    {
        battleSession = session;
        opponentAI = ai;
        this.startCoroutine = startCoroutine;
    }

    /// <summary>フェイント中のCounter成功を記録する。</summary>
    public void OnCounterSucceeded() { if (feintInProgress) feintSucceeded = true; }
    /// <summary>未開始の反応Counterを取り消す。</summary>
    public void CancelPendingCounter() { opponentCounterPending = false; counterTargetSequence = -1; }
    /// <summary>入力待ちの反応とフェイント予約を解除する。</summary>
    public void ClearReservations()
    {
        CancelPendingCounter();
        opponentCounterDelayRemaining = 0f;
        clashCheckedSequence = clashPlayerSequence = -1;
        feintInProgress = feintSucceeded = feintFollowUpPending = false;
        feintFollowUpRemaining = 0f;
    }
    /// <summary>終局後に未実行の攻撃を解除する。</summary>
    public void EndMatch()
    {
        ClearReservations();
        opponentAttackPending = false;
        attackHitsRemaining = 0;
    }

    /// <summary>プレイヤーの行動を観測し、敵の反応と煽りへの意欲に反映する。</summary>
    public void OnPlayerStateChanged(StateType previous, StateType current)
    {
        if (current == StateType.FingerStrike && previous != StateType.FingerStrike)
        {
            opponentAI?.RecordPlayerAttack();
            // フェイント後の判断が残っていれば、通常反応と二重に予約しない。
            if (feintFollowUpPending) return;
            var opponent = battleSession.Opponent;
            opponentCounterPending = opponent.CurrentState == StateType.None
                && opponentAI != null && opponentAI.ShouldCounterPlayerAttack();
            if (opponentCounterPending)
            {
                // StateChangedはBeginより先に発火するため、直後に発行される番号を記録する。
                counterTargetSequence = battleSession.Self.FingerStrike.SequenceId + 1;
                opponentCounterDelayRemaining = opponentAI.RollReactiveCounterDelay();
            }
        }
        if (current == StateType.Taunt && previous != StateType.Taunt) opponentAI?.AddTauntThreat();
    }

    /// <summary>敵の行動終了を受け、連撃と指撃競合後のCounter予約を更新する。</summary>
    public void OnOpponentStateChanged(StateType previous, StateType current)
    {
        if (previous == StateType.FingerStrike && current != StateType.FingerStrike && clashPlayerSequence >= 0)
        {
            int target = clashPlayerSequence;
            clashPlayerSequence = -1;
            var playerStrike = battleSession.Self.FingerStrike;
            if (current == StateType.None && !battleSession.IsMatchEnded
                && battleSession.Self.CurrentState == StateType.FingerStrike
                && playerStrike.SequenceId == target && playerStrike.Phase == FingerStrikePhase.Startup)
            {
                // アニメーション完了で行動ロックが解けてから、同じ指撃にだけCounterを要求する。
                opponentCounterPending = true;
                counterTargetSequence = target;
                opponentCounterDelayRemaining = 0f;
            }
        }
        if (feintInProgress && previous == StateType.Counter && current != StateType.Counter)
        {
            // 成功・被弾・Breakでは次行動を予約しない。自然終了時だけ観測へ進む。
            feintFollowUpPending = current == StateType.None && !feintSucceeded
                && battleSession != null && !battleSession.IsMatchEnded;
            feintFollowUpRemaining = FeintObservationLimit;
            feintInProgress = false;
            feintSucceeded = false;
        }
        if (current != StateType.FingerStrike)
        {
            opponentAttackPending = false;
            if (previous == StateType.FingerStrike && current == StateType.None && attackHitsRemaining > 0
                && battleSession != null && !battleSession.IsMatchEnded)
            {
                // 連撃は前段のImpactアニメーション完了後にだけ次段を開始する。
                if (battleSession.RequestAction(CombatantSide.Opponent, StateType.FingerStrike))
                {
                    attackHitsRemaining--;
                    opponentAttackPending = true;
                    attackTelegraphRemaining = opponentAI.RollTelegraphDelay();
                }
                else attackHitsRemaining = 0;
            }
            else if (previous == StateType.FingerStrike) attackHitsRemaining = 0;
        }
        if (current != StateType.Technique) opponentTechniqueResolving = false;
    }

    /// <summary>敵AIの行動を処理する。</summary>
    public void Tick(float dt)
    {
        if (battleSession == null || opponentAI == null) return;
        if (battleSession.IsMatchEnded) return;
        opponentAI.Tick(dt);
        var opponent = battleSession.Opponent;
        var self = battleSession.Self;

        if (opponentAttackPending)
        {
            // 双方が予備動作中の最初のフレームだけ抽選し、失敗後は通常の予告を続ける。
            if (opponent.CurrentState == StateType.FingerStrike && self.CurrentState == StateType.FingerStrike
                && opponent.FingerStrike.Phase == FingerStrikePhase.Startup
                && self.FingerStrike.Phase == FingerStrikePhase.Startup
                && clashCheckedSequence != opponent.FingerStrike.SequenceId)
            {
                clashCheckedSequence = opponent.FingerStrike.SequenceId;
                if (opponentAI.RollClashCounter())
                {
                    clashPlayerSequence = self.FingerStrike.SequenceId;
                    attackHitsRemaining = 1; // 競合対応では二段目を続けず、終了後にCounterを検討する。
                    attackTelegraphRemaining = 0f;
                }
            }
            attackTelegraphRemaining -= dt;
            if (attackTelegraphRemaining <= 0f && opponent.CurrentState == StateType.FingerStrike)
            {
                if (battleSession.RequestAction(CombatantSide.Opponent, StateType.FingerStrike, false))
                    attackHitsRemaining--;
                opponentAttackPending = false;
            }
            return;
        }

        // カウンター処理
        if (opponentCounterPending)
        {
            opponentCounterDelayRemaining -= dt;
            if (opponentCounterDelayRemaining <= 0f)
            {
                opponentCounterPending = false;
                // プレイヤーのQTE判定前だけ反応し、他行動中の敵には割り込ませない。
                if (self.CurrentState == StateType.FingerStrike && opponent.CurrentState == StateType.None
                    && self.FingerStrike.Phase == FingerStrikePhase.Startup
                    && (counterTargetSequence < 0 || self.FingerStrike.SequenceId == counterTargetSequence))
                    battleSession.RequestAction(CombatantSide.Opponent, StateType.Counter);
                counterTargetSequence = -1;
            }
            return;
        }

        if (feintFollowUpPending)
        {
            TickFeintFollowUp(dt, self, opponent);
            return;
        }

        // 敵の行動決定
        bool canAct = opponent.CurrentState == StateType.None;
        var observation = new OpponentObservation(dt, opponent.Stats.Stamina, opponent.Stats.MaxStamina,
            self.Stats.Stamina, canAct, self.CurrentState == StateType.Taunt,
            self.CurrentState == StateType.Technique,
            self.CurrentState == StateType.FingerStrike || self.CurrentState == StateType.TechniqueSuccess,
            self.CurrentState == StateType.Counter || self.CurrentState == StateType.CounterSuccess,
            GetRecoverySnapshot(opponent));
        bool gaugeAtMax = opponent.Technique.Multiplier >= opponent.Data.TechniqueMaxMultiplier - 0.0001f;
        // 技を選んだ後に費用が不足した場合は、休憩後も技の選択を維持する。
        float techniqueCost = CombatantData.StaminaCostByAction.Technique * opponent.StaminaCostMultiplier;
        OpponentIntent intent = techniqueCycle.IsTechniqueQueued && canAct
            ? (opponent.Stats.Stamina >= techniqueCost ? OpponentIntent.Technique
                : opponent.Stats.MaxStamina >= techniqueCost && opponent.Stats.RestStaminaRatePerSecond > 0f
                    ? OpponentIntent.Rest : OpponentIntent.None)
            : opponentAI.Decide(observation, techniqueCycle.IsActive, techniqueCycle.TauntCount, gaugeAtMax);
        // 煽り・技の選択に入った後は、技が受理されるまで回数別判断を継続する。
        techniqueCycle.RecordDecision(intent);
        StateType action;

        // 行動を決定
        switch (intent)
        {
            case OpponentIntent.Attack:
                StartOpponentAttack();
                break;
            case OpponentIntent.Counter: action = StateType.Counter; battleSession.RequestAction(CombatantSide.Opponent, action); break;
            case OpponentIntent.Feint:
                // Counter開始通知はRequestAction中に同期発火するため、先に識別を設定する。
                feintInProgress = true;
                feintSucceeded = false;
                if (!battleSession.RequestAction(CombatantSide.Opponent, StateType.Counter)) feintInProgress = false;
                break;
            case OpponentIntent.Rest: battleSession.RequestAction(CombatantSide.Opponent, StateType.Rest); break;
            case OpponentIntent.Taunt:
                // 被弾で途中終了しても開始済みの回数と獲得倍率を維持する。
                if (battleSession.RequestAction(CombatantSide.Opponent, StateType.Taunt)) techniqueCycle.RecordTauntAccepted();
                break;
            case OpponentIntent.Technique:
                if (!opponentTechniqueResolving && battleSession.RequestAction(CombatantSide.Opponent, StateType.Technique))
                {
                    techniqueCycle.Reset();
                    opponentTechniqueResolving = true;
                    startCoroutine(ResolveOpponentTechnique(opponent));
                }
                break;
        }
    }

    /// <summary>敵指撃を開始し、各段の予告時間を個別に抽選する。</summary>
    void StartOpponentAttack()
    {
        if (!battleSession.RequestAction(CombatantSide.Opponent, StateType.FingerStrike)) return;
        attackHitsRemaining = opponentAI.RollDoubleAttack() ? 2 : 1;
        opponentAttackPending = true;
        attackTelegraphRemaining = opponentAI.RollTelegraphDelay();
    }

    /// <summary>戦闘データに難易度補正を適用した休憩回復速度をAIへ渡す。</summary>
    static RecoverySnapshot GetRecoverySnapshot(CombatantContext opponent)
    {
        var stats = opponent.Stats;
        return new RecoverySnapshot(stats.Health, stats.MaxHealth, stats.Stamina, stats.MaxStamina,
            stats.RestHealthRatePerSecond, stats.RestStaminaRatePerSecond, opponent.Data.RestDuration,
            CombatantData.StaminaCostByAction.FingerStrike * opponent.StaminaCostMultiplier);
    }

    /// <summary>フェイント後の相手状態を観測し、受付可能な行動を一度だけ要求する。</summary>
    void TickFeintFollowUp(float dt, CombatantContext self, CombatantContext opponent)
    {
        if (opponent.CurrentState != StateType.None || battleSession.IsMatchEnded)
        {
            feintFollowUpPending = false;
            return;
        }
        feintFollowUpRemaining -= dt;
        if (feintFollowUpRemaining <= 0f) { feintFollowUpPending = false; return; }
        bool startup = self.CurrentState == StateType.FingerStrike
            && self.FingerStrike.Phase == FingerStrikePhase.Startup;
        bool busy = self.CurrentState != StateType.None && self.CurrentState != StateType.Rest
            && self.CurrentState != StateType.Taunt;
        float healthRatio = opponent.Stats.MaxHealth > 0f ? opponent.Stats.Health / opponent.Stats.MaxHealth : 0f;
        float cost = opponent.StaminaCostMultiplier;
        var next = OpponentDecisionEngine.ChooseFeintFollowUp(startup, busy, opponent.Stats.Stamina,
            opponent.Stats.MaxStamina, healthRatio, CombatantData.StaminaCostByAction.FingerStrike * cost,
            CombatantData.StaminaCostByAction.Counter * cost, opponentAI.Rules.FeintRecoveryRatio,
            opponentAI.Rules, GetRecoverySnapshot(opponent));
        if (next == FeintFollowUp.Wait) return;
        feintFollowUpPending = false;
        switch (next)
        {
            case FeintFollowUp.Counter:
                // QTE確定時に既存の反応予約と同様に失効させる。
                opponentCounterPending = true;
                counterTargetSequence = self.FingerStrike.SequenceId;
                opponentCounterDelayRemaining = opponentAI.RollReactiveCounterDelay();
                break;
            case FeintFollowUp.Rest:
                battleSession.RequestAction(CombatantSide.Opponent, StateType.Rest);
                break;
            case FeintFollowUp.Attack:
                StartOpponentAttack();
                break;
        }
    }

    /// <summary>敵Techniqueの4モーションを順に表示し、各モーション後に成功率を判定する。</summary>
    IEnumerator ResolveOpponentTechnique(CombatantContext opponent)
    {
        const float enemyMotionDuration = 0.35f; // Enemy Technique motion clipは約0.333〜0.35秒。

        for (int motionIndex = 0; motionIndex < EnemyTechniqueSequence.MotionCount; motionIndex++)
        {
            if (battleSession.IsMatchEnded || opponent.CurrentState != StateType.Technique)
                yield break;

            opponent.Technique.PlayMotion(motionIndex);
            yield return new WaitForSeconds(enemyMotionDuration);

            if (battleSession.IsMatchEnded || opponent.CurrentState != StateType.Technique)
                yield break;

            // 失敗した段で直ちにTechniqueFailへ移り、後続モーションは再生しない。
            if (!opponentAI.RollTechniqueMotion())
            {
                opponent.Technique.Fail();
                yield break;
            }
        }

        if (!battleSession.IsMatchEnded && opponent.CurrentState == StateType.Technique)
            opponent.Technique.Success();
    }
}
