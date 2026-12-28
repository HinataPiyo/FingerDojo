using System;
using FingerDojo.EnemyAI.Core;

namespace FingerDojo.EnemyAI.Presentation
{
    /// <summary>敵AIの判断、履歴と抽選をまとめて提供する。</summary>
    public sealed class OpponentAIService
    {
        readonly OpponentDecisionEngine engine;
        readonly EnemyTechniqueSequence technique;
        readonly PlayerPatternTracker patterns = new PlayerPatternTracker();
        readonly IRandomSource random;
        public DifficultyRules Rules { get; }
        /// <summary>難易度ルールと乱数源を共有するAI処理を組み立てる。</summary>
        public OpponentAIService(DifficultyRules rules,int seed)
        { Rules=rules; random=new SystemRandomSource(seed); engine=new OpponentDecisionEngine(rules,random); technique=new EnemyTechniqueSequence(random); }
        /// <summary>観測値から敵の行動意図を取得する。</summary>
        public OpponentIntent Decide(OpponentObservation observation, bool techniqueCycle = false, int tauntCount = 0, bool atMax = false) =>
            engine.Decide(observation, techniqueCycle, tauntCount, atMax);
        /// <summary>行動履歴と攻撃意欲を進める。通常判断を保留している間も更新する。</summary>
        public void Tick(float deltaTime)
        {
            patterns.Tick(deltaTime);
            engine.Tick(deltaTime);
        }
        /// <summary>プレイヤーの攻撃を履歴に記録する。</summary>
        public void RecordPlayerAttack() => patterns.RecordPlayerAttack();
        /// <summary>煽りによる攻撃意欲を加算する。</summary>
        public void AddTauntThreat()=>engine.AddTauntThreat();
        /// <summary>難易度の成功率で技の1モーションを抽選する。</summary>
        public bool RollTechniqueMotion()=>technique.RollMotion(Rules.TechniqueMotionSuccess);
        /// <summary>二段攻撃を確率抽選する。</summary>
        public bool RollDoubleAttack()=>random.Next01()<Rules.DoubleAttackChance;
        /// <summary>指撃の競合時に即時ImpactからCounterを狙うか一度抽選する。</summary>
        public bool RollClashCounter()=>random.Next01()<Rules.ClashCounterChance;
        /// <summary>指撃ごとに予告からImpact要求までの時間を一度だけ抽選する。</summary>
        public float RollTelegraphDelay() =>
            OpponentDecisionEngine.RollTime(random, Rules.TelegraphMin, Rules.TelegraphMax, Rules.Telegraph);
        /// <summary>難易度の範囲から反応遅延を抽選する。</summary>
        public float RollReactiveCounterDelay()
        {
            float min = Math.Max(0f, Rules.ReactiveCounterDelayMin);
            float max = Math.Max(min, Rules.ReactiveCounterDelayMax);
            return min + (max - min) * random.Next01();
        }
        /// <summary>反復履歴と難易度に基づき反応Counterを判定する。</summary>
        public bool ShouldCounterPlayerAttack()
        {
            if (Rules.Difficulty >= EnemyDifficulty.Master && patterns.Repeating) return true;
            return random.Next01() < Rules.ReactiveCounterChance;
        }
    }
}
