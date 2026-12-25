using System;
using System.Collections.Generic;

namespace FingerDojo.EnemyAI.Core
{
    public enum EnemyDifficulty { Easy, Normal, Hard, Master, Transcendent }
    public enum OpponentIntent { None, Attack, Counter, Rest, Taunt, Technique }

    public interface IRandomSource { float Next01(); }
    public sealed class SystemRandomSource : IRandomSource
    {
        readonly Random random;
        public SystemRandomSource(int seed) { random = new Random(seed); }
        public float Next01() => (float)random.NextDouble();
    }

    [Serializable]
    public sealed class DifficultyRules
    {
        public EnemyDifficulty Difficulty;
        public float ThinkDelay, Telegraph;
        public float TechniqueMotionSuccess;
        public float StaminaMaxMultiplier = 1f, StaminaCostMultiplier = 1f, RestMultiplier = 1f, RestHealthMultiplier = 1f;
        public float AttackWeight = 70f, RestWeight = 20f, TauntWeight = 5f, TechniqueWeight = 5f;
        public float ThreatFromTaunt = 15f;
        public float DoubleAttackChance;
        public bool CounterAsNormalAction;
        public float ReactiveCounterChance;
    }

    public readonly struct OpponentObservation
    {
        public readonly float DeltaTime, Stamina, MaxStamina, PlayerStamina;
        public readonly bool CanAct, PlayerIsTaunting, PlayerIsUsingTechnique, PlayerIsAttacking;
        public OpponentObservation(float dt, float stamina, float maxStamina, float playerStamina,
            bool canAct, bool playerTaunting, bool playerTechnique, bool playerAttacking)
        { DeltaTime=dt; Stamina=stamina; MaxStamina=maxStamina; PlayerStamina=playerStamina;
          CanAct=canAct; PlayerIsTaunting=playerTaunting; PlayerIsUsingTechnique=playerTechnique; PlayerIsAttacking=playerAttacking; }
    }

    public sealed class PlayerPatternTracker
    {
        readonly Queue<float> attacks = new Queue<float>();
        float clock;
        public void Reset() { attacks.Clear(); clock=0f; }
        public void Tick(float dt) { clock+=Math.Max(0f,dt); while(attacks.Count>0 && clock-attacks.Peek()>4f) attacks.Dequeue(); }
        public void RecordPlayerAttack() { attacks.Enqueue(clock); while(attacks.Count>0 && clock-attacks.Peek()>4f) attacks.Dequeue(); }
        public bool Repeating => attacks.Count>=3;
    }

    public sealed class EnemyTechniqueSequence
    {
        readonly IRandomSource random;
        public EnemyTechniqueSequence(IRandomSource random) { this.random=random; }
        public bool RollFour(float chance)
        { for(int i=0;i<4;i++) if(random.Next01()>=Clamp(chance)) return false; return true; }
        static float Clamp(float value) => Math.Max(0f,Math.Min(1f,value));
    }

    public sealed class OpponentDecisionEngine
    {
        readonly DifficultyRules rules; readonly IRandomSource random;
        float thinkRemaining, threat;
        public OpponentDecisionEngine(DifficultyRules rules, IRandomSource random) { this.rules=rules; this.random=random; thinkRemaining=rules.ThinkDelay; }
        public void Reset() { thinkRemaining=rules.ThinkDelay; threat=0f; }
        public void AddTauntThreat() => threat=Math.Min(100f,threat+rules.ThreatFromTaunt);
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
        static void Add(List<OpponentIntent> items,List<float> weights,OpponentIntent item,float weight)
        { if(weight>0f) { items.Add(item); weights.Add(weight); } }
    }
}
