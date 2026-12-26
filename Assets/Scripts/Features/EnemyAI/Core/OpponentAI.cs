using System;
using System.Collections.Generic;

namespace FingerDojo.EnemyAI.Core
{
    /// <summary>敵AIの難易度を表す。</summary>
    public enum EnemyDifficulty { Easy, Normal, Hard, Master, Transcendent }
    /// <summary>敵が選択できる行動を表す。</summary>
    public enum OpponentIntent { None, Attack, Counter, Rest, Taunt, Technique }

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
        public float ReactiveCounterDelayMin, ReactiveCounterDelayMax;
        public float TechniqueMotionSuccess;
        public float StaminaMaxMultiplier = 1f, StaminaCostMultiplier = 1f, RestMultiplier = 1f, RestHealthMultiplier = 1f;
        public float AttackWeight = 70f, RestWeight = 20f, TauntWeight = 5f, TechniqueWeight = 5f;
        public float ThreatFromTaunt = 15f;
        public float DoubleAttackChance;
        public bool CounterAsNormalAction;
        public float ReactiveCounterChance;
    }

    /// <summary>行動判断に必要な戦闘状況をまとめる。</summary>
    public readonly struct OpponentObservation
    {
        public readonly float DeltaTime, Stamina, MaxStamina, PlayerStamina;
        public readonly bool CanAct, PlayerIsTaunting, PlayerIsUsingTechnique, PlayerIsAttacking;
        public OpponentObservation(float dt, float stamina, float maxStamina, float playerStamina,
            bool canAct, bool playerTaunting, bool playerTechnique, bool playerAttacking)
        { DeltaTime=dt; Stamina=stamina; MaxStamina=maxStamina; PlayerStamina=playerStamina;
          CanAct=canAct; PlayerIsTaunting=playerTaunting; PlayerIsUsingTechnique=playerTechnique; PlayerIsAttacking=playerAttacking; }
    }

    /// <summary>直近のプレイヤー攻撃履歴を管理する。</summary>
    public sealed class PlayerPatternTracker
    {
        readonly Queue<float> attacks = new Queue<float>();
        float clock;
        /// <summary>記録した攻撃履歴を初期化する。</summary>
        public void Reset() { attacks.Clear(); clock=0f; }
        /// <summary>観測時間を進め、古い攻撃履歴を破棄する。</summary>
        public void Tick(float dt) { clock+=Math.Max(0f,dt); while(attacks.Count>0 && clock-attacks.Peek()>4f) attacks.Dequeue(); }
        /// <summary>プレイヤーの攻撃時刻を記録する。</summary>
        public void RecordPlayerAttack() { attacks.Enqueue(clock); while(attacks.Count>0 && clock-attacks.Peek()>4f) attacks.Dequeue(); }
        public bool Repeating => attacks.Count>=3;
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
        float thinkRemaining, threat;
        /// <summary>難易度設定と乱数源を使って行動判断を初期化する。</summary>
        public OpponentDecisionEngine(DifficultyRules rules, IRandomSource random) { this.rules=rules; this.random=random; thinkRemaining=rules.ThinkDelay; }
        /// <summary>記録した攻撃履歴を初期化する。</summary>
        public void Reset() { thinkRemaining=rules.ThinkDelay; threat=0f; }
        /// <summary>煽りによる攻撃意欲を加算する。</summary>
        public void AddTauntThreat() => threat=Math.Min(100f,threat+rules.ThreatFromTaunt);
        /// <summary>観測状態と難易度に基づいて次の行動を選ぶ。</summary>
        public OpponentIntent Decide(OpponentObservation o)
        {
            threat=Math.Max(0f,threat-o.DeltaTime*3f);
            if(!o.CanAct) return OpponentIntent.None;
            if(o.PlayerIsUsingTechnique) return OpponentIntent.Attack;
            thinkRemaining-=o.DeltaTime; if(thinkRemaining>0f) return OpponentIntent.None; thinkRemaining=rules.ThinkDelay;
            if(o.Stamina<5f*Math.Max(0f,rules.StaminaCostMultiplier)) return OpponentIntent.Rest;
            var items=new List<OpponentIntent>(); var weights=new List<float>();
            Add(items,weights,OpponentIntent.Attack,rules.AttackWeight+threat);
            Add(items,weights,OpponentIntent.Rest,rules.RestWeight);
            Add(items,weights,OpponentIntent.Taunt,rules.TauntWeight);
            Add(items,weights,OpponentIntent.Technique,rules.TechniqueWeight);
            if(rules.CounterAsNormalAction) Add(items,weights,OpponentIntent.Counter,5f);
            float total=0; foreach(float w in weights) total+=w;
            if(total<=0f) return OpponentIntent.Rest;
            float roll=random.Next01()*total;
            for(int i=0;i<items.Count;i++) { roll-=weights[i]; if(roll<=0f) return items[i]; }
            return items[items.Count-1];
        }
        /// <summary>正の重みを持つ行動候補を追加する。</summary>
        static void Add(List<OpponentIntent> items,List<float> weights,OpponentIntent item,float weight)
        { if(weight>0f) { items.Add(item); weights.Add(weight); } }
    }
}
