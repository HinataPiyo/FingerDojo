#if UNITY_EDITOR
using System.Collections.Generic;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Presentation;
using UnityEngine;

/// <summary>Editorで指定した仮想の指撃間隔に対し、実行用AIの判断履歴を概算する。</summary>
public static class EnemyAIEditorTimeline
{
    /// <summary>
    /// 同じシードでAIサービスを動かし、通常行動、反応予約、開始を時刻順に記録する。
    /// HPと衝突判定は再現せず、行動拘束は指定秒数として扱う。
    /// </summary>
    public static string[] Run(DifficultyRules rules, int seed, float seconds, float attackInterval, float lockSeconds)
    {
        const float step = .05f;
        const int maxLines = 120;
        const float baseStamina = 50f;
        const float baseRestRate = .1f;
        var ai = new OpponentAIService(rules, seed);
        var lines = new List<string>();
        var counts = new Dictionary<OpponentIntent, int>();
        float maxStamina = baseStamina * rules.StaminaMaxMultiplier;
        float stamina = maxStamina, busy = 0f, nextStrike = 0f, counterDelay = -1f, lastStrike = -10f;
        bool resting = false, feintActive = false, feintFollowUp = false;
        bool techniqueCycle = false;
        int tauntCount = 0;
        int reserved = 0, startedCounters = 0, techniqueSuccess = 0, techniqueFail = 0;

        // タイムラインでは被ダメージを再現せず、敵の基礎回復値を仮定する。
        RecoverySnapshot Recovery() => new RecoverySnapshot(100f, 100f, stamina, maxStamina,
            .1f * rules.RestHealthMultiplier, baseRestRate * rules.RestMultiplier, 2f,
            CombatantData.StaminaCostByAction.FingerStrike * rules.StaminaCostMultiplier);

        void Log(float time, string message)
        {
            if (lines.Count < maxLines) lines.Add($"{time:F2}s  {message}  ST {stamina:F1}/{maxStamina:F1}");
        }
        void StartAction(OpponentIntent intent, float time)
        {
            float cost = 0f;
            switch (intent)
            {
                case OpponentIntent.Attack: cost = CombatantData.StaminaCostByAction.FingerStrike; break;
                case OpponentIntent.Counter: cost = CombatantData.StaminaCostByAction.Counter; break;
                case OpponentIntent.Feint: cost = CombatantData.StaminaCostByAction.Counter; break;
                case OpponentIntent.Taunt: cost = CombatantData.StaminaCostByAction.Taunt; break;
                case OpponentIntent.Technique: cost = CombatantData.StaminaCostByAction.Technique; break;
            }
            cost *= rules.StaminaCostMultiplier;
            if (stamina < cost) { Log(time, "スタミナ不足で受付不可"); return; }
            stamina -= cost;
            // 仮想戦闘でも受理された煽りと技だけで段階を進める。
            if (intent == OpponentIntent.Taunt) { techniqueCycle = true; tauntCount++; }
            if (intent == OpponentIntent.Technique) { techniqueCycle = false; tauntCount = 0; }
            busy = lockSeconds;
            resting = intent == OpponentIntent.Rest;
            if (resting) busy = Mathf.Max(lockSeconds, 2f);
            if (intent == OpponentIntent.Attack)
                busy = Mathf.Max(lockSeconds, ai.RollTelegraphDelay());
            if (intent == OpponentIntent.Counter || intent == OpponentIntent.Feint)
            {
                busy = CombatantData.ActiveTime.Counter;
                feintActive = intent == OpponentIntent.Feint;
                if (intent == OpponentIntent.Counter) startedCounters++;
            }
            if (intent == OpponentIntent.Technique)
            {
                bool success = true;
                for (int i = 0; i < EnemyTechniqueSequence.MotionCount; i++)
                    if (!ai.RollTechniqueMotion()) { success = false; break; }
                if (success) techniqueSuccess++; else techniqueFail++;
                Log(time, success ? "技の4段判定成功" : "技のモーション判定失敗");
            }
            if (intent == OpponentIntent.Taunt) ai.AddTauntThreat();
            counts.TryGetValue(intent, out int count);
            counts[intent] = count + 1;
            Log(time, $"{intent} 開始");
        }

        for (int tick = 0; tick * step < seconds; tick++)
        {
            float time = tick * step;
            ai.Tick(step);
            bool wasBusy = busy > 0f;
            busy = Mathf.Max(0f, busy - step);
            if (wasBusy && busy <= 0f && feintActive)
            {
                feintActive = false;
                feintFollowUp = true;
            }
            if (resting && busy > 0f)
                stamina = Mathf.Min(maxStamina, stamina + maxStamina * baseRestRate * rules.RestMultiplier * step);
            if (busy <= 0f) resting = false;

            if (time >= nextStrike)
            {
                nextStrike += Mathf.Max(.1f, attackInterval);
                lastStrike = time;
                ai.RecordPlayerAttack();
                Log(time, "プレイヤー指撃開始");
                if (busy <= 0f && counterDelay < 0f && ai.ShouldCounterPlayerAttack())
                {
                    counterDelay = ai.RollReactiveCounterDelay();
                    reserved++;
                    Log(time, $"Counter予約 {counterDelay:F2}s 後");
                }
            }
            if (counterDelay >= 0f)
            {
                counterDelay -= step;
                if (counterDelay <= 0f)
                {
                    counterDelay = -1f;
                    if (busy <= 0f) StartAction(OpponentIntent.Counter, time);
                }
                continue;
            }
            if (busy > 0f) continue;
            if (feintFollowUp)
            {
                // 仮想の予備動作を0.5秒として近似する。実際のQTEと衝突は再現しない。
                bool startup = time - lastStrike < .5f;
                var follow = OpponentDecisionEngine.ChooseFeintFollowUp(startup, false, stamina,
                    maxStamina, 1f, CombatantData.StaminaCostByAction.FingerStrike * rules.StaminaCostMultiplier,
                    CombatantData.StaminaCostByAction.Counter * rules.StaminaCostMultiplier, rules.FeintRecoveryRatio, rules, Recovery());
                feintFollowUp = false;
                if (follow == FeintFollowUp.Counter)
                {
                    counterDelay = ai.RollReactiveCounterDelay();
                    reserved++;
                    Log(time, "フェイント後にCounter予約");
                }
                else if (follow == FeintFollowUp.Rest) StartAction(OpponentIntent.Rest, time);
                else if (follow == FeintFollowUp.Attack) StartAction(OpponentIntent.Attack, time);
                continue;
            }
            var observation = new OpponentObservation(step, stamina, maxStamina, 50f, true, false, false, false, false, Recovery());
            var intent = ai.Decide(observation, techniqueCycle, tauntCount, tauntCount >= 4);
            if (intent != OpponentIntent.None)
            {
                if (intent == OpponentIntent.Attack) ai.RollDoubleAttack();
                StartAction(intent, time);
            }
        }
        lines.Add($"Counter予約 {reserved} / 開始 {startedCounters}　技成功 {techniqueSuccess} / 失敗 {techniqueFail}");
        foreach (var pair in counts) lines.Add($"{pair.Key} 開始回数 {pair.Value}");
        if (lines.Count >= maxLines) lines.Add("履歴表示は先頭120行まで。集計は全時間を使用。");
        return lines.ToArray();
    }
}
#endif
