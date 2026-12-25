using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;

namespace FingerDojo.EnemyAI.Presentation
{
    public sealed class OpponentAIService
    {
        readonly OpponentDecisionEngine engine;
        readonly EnemyTechniqueSequence technique;
        readonly PlayerPatternTracker patterns = new PlayerPatternTracker();
        readonly IRandomSource random;
        public DifficultyRules Rules { get; }
        public OpponentAIService(DifficultyRules rules,int seed)
        { Rules=rules; random=new SystemRandomSource(seed); engine=new OpponentDecisionEngine(rules,random); technique=new EnemyTechniqueSequence(random); }
        public OpponentIntent Decide(OpponentObservation observation) => engine.Decide(observation);
        public void Tick(float deltaTime) => patterns.Tick(deltaTime);
        public void RecordPlayerAttack() => patterns.RecordPlayerAttack();
        public void AddTauntThreat()=>engine.AddTauntThreat();
        public bool RollTechnique()=>technique.RollFour(Rules.TechniqueMotionSuccess);
        public bool RollDoubleAttack()=>random.Next01()<Rules.DoubleAttackChance;
        public bool ShouldCounterPlayerAttack()
        {
            if (Rules.Difficulty >= EnemyDifficulty.Master && patterns.Repeating) return true;
            return random.Next01() < Rules.ReactiveCounterChance;
        }
    }
}
