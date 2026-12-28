using System;
using System.Collections.Generic;

namespace FingerDojo.EnemyAI.Core
{
    /// <summary>敵AIの難易度を表す。</summary>
    public enum EnemyDifficulty { Easy, Normal, Hard, Master, Transcendent }
    /// <summary>敵が選択できる行動を表す。</summary>
    public enum OpponentIntent { None, Attack, Counter, Rest, Taunt, Technique, Feint }
    /// <summary>フェイント終了後に観測した状況から選ぶ行動。</summary>
    public enum FeintFollowUp { Wait, Counter, Rest, Attack }

    /// <summary>敵AIが利用する乱数源の契約を定義する。</summary>
    public interface IRandomSource { float Next01(); }
    /// <summary>System.RandomからAI用の乱数を取得する。</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        readonly Random random;
        /// <summary>指定シードで乱数源を初期化する。</summary>
        public SystemRandomSource(int seed) { random = new Random(seed); }
        /// <summary>0以上1未満の乱数を返す。</summary>
        public float Next01() => (float)random.NextDouble();
    }

    /// <summary>難易度ごとの行動重みと倍率を保持する。</summary>
    [Serializable]
    public sealed class DifficultyRules
    {
        public EnemyDifficulty Difficulty;
        public float ThinkDelay, Telegraph;
        public float ThinkDelayMin, ThinkDelayMax, TelegraphMin, TelegraphMax;
        public float FeintWeight, FeintRecoveryRatio = .65f;
        public float ClashCounterChance;
        public float TauntContinueFirst, TauntContinueSecond, TauntContinueThird, TauntContinueFourth;
        public float ReactiveCounterDelayMin, ReactiveCounterDelayMax;
        public float TechniqueMotionSuccess;
        public float StaminaMaxMultiplier = 1f, StaminaCostMultiplier = 1f, RestMultiplier = 1f, RestHealthMultiplier = 1f;
        public float AttackWeight = 70f, RestWeight = 20f, TauntWeight = 5f, TechniqueWeight = 5f;
        public float NormalCounterWeight = 5f;
        public float ThreatFromTaunt = 15f;
        public float DoubleAttackChance;
        public bool CounterAsNormalAction;
        public float ReactiveCounterChance;
    }

    /// <summary>通常行動の抽選候補と、その相対的な重みを表す。</summary>
    public readonly struct ActionWeight
    {
        public readonly OpponentIntent Intent;
        public readonly float Weight;
        /// <summary>行動と抽選用の重みを保持する。</summary>
        public ActionWeight(OpponentIntent intent, float weight) { Intent = intent; Weight = weight; }
    }

    /// <summary>AIの全難易度で共通する判断基準。</summary>
    public static class EnemyAIConstants
    {
        public const float ThreatMax = 100f;
        public const float ThreatDecayPerSecond = 3f;
        public const float RepeatWindowSeconds = 4f;
        public const int RepeatAttackCount = 3;
        public const float RestStaminaThreshold = 5f;
        // 両方が8割以上で行動費用も払える場合は休憩を控える。
        public const float SufficientResourceRatio = .8f;
    }

    /// <summary>行動判断に必要な戦闘状況をまとめる。</summary>
    public readonly struct RecoverySnapshot
    {
        public readonly float Health, MaxHealth, Stamina, MaxStamina, HealthPerSecond, StaminaPerSecond, Duration, ActionCost;
        /// <summary>休憩の実回復量を見積もるための現在値と回復速度を保持する。</summary>
        public RecoverySnapshot(float health, float maxHealth, float stamina, float maxStamina,
            float healthPerSecond, float staminaPerSecond, float duration, float actionCost)
        { Health=health; MaxHealth=maxHealth; Stamina=stamina; MaxStamina=maxStamina;
          HealthPerSecond=healthPerSecond; StaminaPerSecond=staminaPerSecond; Duration=duration; ActionCost=actionCost; }
    }

    /// <summary>通常行動判断に必要な戦闘状況をまとめる。</summary>
    public readonly struct OpponentObservation
    {
        public readonly float DeltaTime, Stamina, MaxStamina, PlayerStamina;
        public readonly bool CanAct, PlayerIsTaunting, PlayerIsUsingTechnique, PlayerIsAttacking, PlayerIsCounter;
        public readonly RecoverySnapshot? Recovery;
        public OpponentObservation(float dt, float stamina, float maxStamina, float playerStamina,
            bool canAct, bool playerTaunting, bool playerTechnique, bool playerAttacking, bool playerCounter = false, RecoverySnapshot? recovery = null)
        { DeltaTime=dt; Stamina=stamina; MaxStamina=maxStamina; PlayerStamina=playerStamina;
          CanAct=canAct; PlayerIsTaunting=playerTaunting; PlayerIsUsingTechnique=playerTechnique; PlayerIsAttacking=playerAttacking; PlayerIsCounter=playerCounter; Recovery=recovery; }
    }

    /// <summary>直近のプレイヤー攻撃履歴を管理する。</summary>
    public sealed class PlayerPatternTracker
    {
        readonly Queue<float> attacks = new Queue<float>();
        float clock;
        /// <summary>記録した攻撃履歴を初期化する。</summary>
        public void Reset() { attacks.Clear(); clock=0f; }
        /// <summary>観測時間を進め、古い攻撃履歴を破棄する。</summary>
        public void Tick(float dt) { clock+=Math.Max(0f,dt); while(attacks.Count>0 && clock-attacks.Peek()>EnemyAIConstants.RepeatWindowSeconds) attacks.Dequeue(); }
        /// <summary>プレイヤーの攻撃時刻を記録する。</summary>
        public void RecordPlayerAttack() { attacks.Enqueue(clock); while(attacks.Count>0 && clock-attacks.Peek()>EnemyAIConstants.RepeatWindowSeconds) attacks.Dequeue(); }
        public bool Repeating => attacks.Count>=EnemyAIConstants.RepeatAttackCount;
    }

    /// <summary>敵の技モーションの成功確率を抽選する。</summary>
    public sealed class EnemyTechniqueSequence
    {
        public const int MotionCount = 4;
        readonly IRandomSource random;
        /// <summary>技の成功判定に使用する乱数源を保持する。</summary>
        public EnemyTechniqueSequence(IRandomSource random) { this.random=random; }
        /// <summary>4回のモーション判定がすべて成功したか返す。</summary>
        public bool RollFour(float chance)
        { for(int i=0;i<MotionCount;i++) if(!RollMotion(chance)) return false; return true; }
        /// <summary>指定された確率で1回の成功を抽選する。</summary>
        public bool RollMotion(float chance) => random.Next01() < Clamp(chance);
        /// <summary>確率を0から1に収める。</summary>
        static float Clamp(float value) => Math.Max(0f,Math.Min(1f,value));
    }

    /// <summary>観測状況と難易度から敵の行動を選ぶ。</summary>
    public sealed class OpponentDecisionEngine
    {
        readonly DifficultyRules rules; readonly IRandomSource random;
        readonly List<ActionWeight> normalWeights = new List<ActionWeight>(6);
        float thinkRemaining, threat;
        public float Threat => threat;
        public float ThinkRemaining => thinkRemaining;
        /// <summary>難易度設定と乱数源を使って行動判断を初期化する。</summary>
        public OpponentDecisionEngine(DifficultyRules rules, IRandomSource random) { this.rules=rules; this.random=random; thinkRemaining=RollThinkDelay(); }
        /// <summary>記録した攻撃履歴を初期化する。</summary>
        public void Reset() { thinkRemaining=RollThinkDelay(); threat=0f; }
        /// <summary>範囲を補正して一度だけ抽選する。未設定なら固定値を使用する。</summary>
        public static float RollTime(IRandomSource random, float min, float max, float fallback)
        {
            if (min <= 0f || max <= 0f) return Math.Max(.05f, fallback);
            min = Math.Max(.05f, min);
            max = Math.Max(min, max);
            return max > min ? min + (max - min) * random.Next01() : min;
        }
        /// <summary>次の通常判断までの待ち時間を抽選する。</summary>
        float RollThinkDelay() => RollTime(random, rules.ThinkDelayMin, rules.ThinkDelayMax, rules.ThinkDelay);
        /// <summary>煽りによる攻撃意欲を加算する。</summary>
        public void AddTauntThreat() => threat=Math.Min(EnemyAIConstants.ThreatMax,threat+rules.ThreatFromTaunt);
        /// <summary>予約中や行動中も試合時間に応じて攻撃意欲を減衰させる。</summary>
        public void Tick(float deltaTime) => threat = Math.Max(0f, threat - Math.Max(0f, deltaTime) * EnemyAIConstants.ThreatDecayPerSecond);
        /// <summary>実行時の抽選とEditorの割合表示で共通の通常行動候補を作る。</summary>
        public static List<ActionWeight> GetNormalWeights(DifficultyRules rules, float threat, bool allowFeint = false, float restScale = 1f, bool preferTaunt = false)
        {
            var result = new List<ActionWeight>();
            FillNormalWeights(result, rules, threat, allowFeint, restScale, preferTaunt);
            return result;
        }
        /// <summary>実行時とEditorで共通の候補を指定リストへ構築する。</summary>
        static void FillNormalWeights(List<ActionWeight> result, DifficultyRules rules, float threat, bool allowFeint, float restScale, bool preferTaunt)
        {
            result.Clear();
            Add(result, OpponentIntent.Attack, rules.AttackWeight + threat);
            // 回復が十分なら休憩の重みを煽り候補へ移し、既存の技倍率・継続抽選を維持する。
            if (!preferTaunt) Add(result, OpponentIntent.Rest, rules.RestWeight * restScale);
            Add(result, OpponentIntent.Taunt, rules.TauntWeight + (preferTaunt ? rules.RestWeight : 0f));
            Add(result, OpponentIntent.Technique, rules.TechniqueWeight);
            if (rules.CounterAsNormalAction) Add(result, OpponentIntent.Counter, rules.NormalCounterWeight);
            if (allowFeint) Add(result, OpponentIntent.Feint, rules.FeintWeight);
        }
        /// <summary>相手の確定済み行動を観測し、危険な状態では次の行動を保留する。</summary>
        public static FeintFollowUp ChooseFeintFollowUp(bool strikeStartup, bool playerBusy,
            float stamina, float maxStamina, float healthRatio, float attackCost, float counterCost, float recoveryRatio,
            DifficultyRules rules = null, RecoverySnapshot? recovery = null)
        {
            if (strikeStartup) return stamina >= counterCost ? FeintFollowUp.Counter : FeintFollowUp.Wait;
            if (playerBusy) return FeintFollowUp.Wait;
            if (recovery.HasValue && HasSufficientResources(recovery.Value)) return FeintFollowUp.Attack;
            if (rules != null && rules.Difficulty < EnemyDifficulty.Master && recovery.HasValue)
            {
                var s = recovery.Value;
                if (stamina < attackCost && NeedsRecoveryRest(rules, stamina, recovery)) return FeintFollowUp.Rest;
                return RecoveryRestScale(rules, s) >= 1f ? FeintFollowUp.Rest : FeintFollowUp.Attack;
            }
            float staminaRatio = maxStamina > 0f ? stamina / maxStamina : 0f;
            if (staminaRatio < recoveryRatio || healthRatio < recoveryRatio || stamina < attackCost)
                return FeintFollowUp.Rest;
            return FeintFollowUp.Attack;
        }
        /// <summary>スタミナが休憩優先の基準を下回るか判定する。</summary>
        public static bool NeedsRest(DifficultyRules rules, float stamina) =>
            stamina < EnemyAIConstants.RestStaminaThreshold * Math.Max(0f, rules.StaminaCostMultiplier);
        /// <summary>HPとSTが十分で、指撃費用も支払えるかを判定する。</summary>
        public static bool HasSufficientResources(RecoverySnapshot s) =>
            s.MaxHealth > 0f && s.MaxStamina > 0f && s.Stamina >= s.ActionCost &&
            s.Health / s.MaxHealth >= EnemyAIConstants.SufficientResourceRatio &&
            s.Stamina / s.MaxStamina >= EnemyAIConstants.SufficientResourceRatio;
        /// <summary>EasyからHardでは有効回復量によって休憩重みを調整する。</summary>
        public static float RecoveryRestScale(DifficultyRules rules, RecoverySnapshot s)
        {
            if (HasSufficientResources(s)) return 0f;
            if (rules.Difficulty >= EnemyDifficulty.Master) return 1f;
            float hpGain = EffectiveGain(s.Health, s.MaxHealth, s.HealthPerSecond, s.Duration);
            float stGain = EffectiveGain(s.Stamina, s.MaxStamina, s.StaminaPerSecond, s.Duration);
            float hpRatio = s.MaxHealth > 0f ? hpGain / s.MaxHealth : 0f;
            float stRatio = s.MaxStamina > 0f ? stGain / s.MaxStamina : 0f;
            // 回復が2%未満なら通常候補から外し、10%で元の重みまで戻す。
            float gain = Math.Max(hpRatio, stRatio);
            if (gain < .02f) return 0f;
            float scale = Math.Min(1f, gain / .1f);
            if (s.MaxHealth > 0f && s.Health / s.MaxHealth <= .4f) scale = Math.Min(2f, scale * 2f);
            return scale;
        }
        /// <summary>上限と不足量を考慮した休憩一回の有効回復量を返す。</summary>
        static float EffectiveGain(float current, float max, float rate, float duration) =>
            Math.Max(0f, Math.Min(max - current, max * Math.Max(0f, rate) * Math.Max(0f, duration)));
        /// <summary>行動費用が不足し、休憩でスタミナを回復できる場合に休憩を優先する。</summary>
        public static bool NeedsRecoveryRest(DifficultyRules rules, float stamina, RecoverySnapshot? recovery)
        {
            if (recovery.HasValue && HasSufficientResources(recovery.Value)) return false;
            if (rules.Difficulty >= EnemyDifficulty.Master || !recovery.HasValue) return NeedsRest(rules, stamina);
            var s = recovery.Value;
            return stamina < s.ActionCost && EffectiveGain(s.Stamina, s.MaxStamina, s.StaminaPerSecond, s.Duration) > 0f;
        }
        /// <summary>観測状態と難易度に基づいて次の行動を選ぶ。</summary>
        public OpponentIntent Decide(OpponentObservation o, bool techniqueCycle = false, int tauntCount = 0, bool atMax = false)
        {
            if(!o.CanAct) return OpponentIntent.None;
            if(o.PlayerIsUsingTechnique) return OpponentIntent.Attack;
            thinkRemaining-=o.DeltaTime; if(thinkRemaining>0f) return OpponentIntent.None; thinkRemaining=RollThinkDelay();
            if(NeedsRecoveryRest(rules,o.Stamina,o.Recovery)) return OpponentIntent.Rest;
            if(techniqueCycle) return ChooseTechniqueCycle(tauntCount, atMax);
            float restScale = o.Recovery.HasValue ? RecoveryRestScale(rules, o.Recovery.Value) : 1f;
            // 判断ごとに候補リストを再利用し、Editorの表示も同じ構築規則を使う。
            bool preferTaunt = o.Recovery.HasValue && HasSufficientResources(o.Recovery.Value);
            FillNormalWeights(normalWeights, rules, threat, !o.PlayerIsAttacking && !o.PlayerIsUsingTechnique && !o.PlayerIsCounter, restScale, preferTaunt);
            var items = normalWeights;
            float total=0; foreach(var item in items) total+=item.Weight;
            if(total<=0f) return OpponentIntent.None;
            float roll=random.Next01()*total;
            for(int i=0;i<items.Count;i++) { roll-=items[i].Weight; if(roll<=0f) return ResolveNormalIntent(items[i].Intent, tauntCount, atMax); }
            return ResolveNormalIntent(items[items.Count-1].Intent, tauntCount, atMax);
        }
        /// <summary>煽りまたは技が候補になったとき、回数別の継続判断を行う。</summary>
        OpponentIntent ResolveNormalIntent(OpponentIntent intent, int count, bool atMax) =>
            intent == OpponentIntent.Taunt || intent == OpponentIntent.Technique ? ChooseTechniqueCycle(count, atMax) : intent;
        /// <summary>指定回数の継続確率を取得し、上限では技を選ぶ。</summary>
        public static float TauntContinuationChance(DifficultyRules r, int count)
        {
            float chance;
            switch (count)
            {
                case 0: chance = r.TauntContinueFirst; break;
                case 1: chance = r.TauntContinueSecond; break;
                case 2: chance = r.TauntContinueThird; break;
                case 3: chance = r.TauntContinueFourth; break;
                default: return 0f;
            }
            return Math.Max(0f, Math.Min(1f, chance));
        }
        /// <summary>技倍率が上限なら技を選び、それ以外は一度だけ煽りを抽選する。</summary>
        public OpponentIntent ChooseTechniqueCycle(int count, bool atMax) =>
            !atMax && random.Next01() < TauntContinuationChance(rules, count) ? OpponentIntent.Taunt : OpponentIntent.Technique;
        /// <summary>正の重みを持つ行動候補を追加する。</summary>
        static void Add(List<ActionWeight> items,OpponentIntent item,float weight)
        { if(weight>0f) items.Add(new ActionWeight(item,weight)); }
    }
}
