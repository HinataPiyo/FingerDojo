using FingerDojo.EnemyAI.Core;
using UnityEngine;

namespace FingerDojo.EnemyAI.Data
{
    /// <summary>敵AIの難易度設定をアセットとして保持する。</summary>
    [CreateAssetMenu(fileName="EnemyAIDifficulty", menuName="FingerDojo/Enemy AI Difficulty")]
    public sealed class EnemyAIDifficultySO : ScriptableObject
    {
        [SerializeField] EnemyDifficulty difficulty;
        [SerializeField] float thinkDelay, telegraph, attackWeight=70f, restWeight=20f, tauntWeight=5f, techniqueWeight=5f;
        [SerializeField, Range(-1f,1f)] float reactiveCounterChance=-1f, techniqueMotionSuccess=-1f;
        [SerializeField, Range(-1f,1f)] float doubleAttackChance=-1f;
        [SerializeField, Tooltip("0.5ならCombatantDataの最大スタミナの50%。")]
        float staminaMaxMultiplier=1f;
        [SerializeField, Tooltip("0.5なら各行動の標準スタミナ費用の50%。")]
        float staminaCostMultiplier=1f;
        [SerializeField, Tooltip("0.5ならRest中の標準回復率の50%。")]
        float restMultiplier=1f;
        [SerializeField, Tooltip("0.15ならRest中の標準HP回復率の15%。")]
        float restHealthMultiplier=-1f;
        /// <summary>設定値から敵AIの判断ルールを生成する。</summary>
        [SerializeField] float threatFromTaunt=15f;
        public DifficultyRules CreateRules()
        {
            DifficultyRules defaults = CreateDefault(difficulty);
            return new DifficultyRules { Difficulty=difficulty, ThinkDelay=Mathf.Max(.1f,thinkDelay>0?thinkDelay:defaults.ThinkDelay),
                Telegraph=Mathf.Max(.05f,telegraph>0?telegraph:defaults.Telegraph), AttackWeight=attackWeight,RestWeight=restWeight,
                TauntWeight=tauntWeight,TechniqueWeight=techniqueWeight,ReactiveCounterChance=reactiveCounterChance>=0?reactiveCounterChance:defaults.ReactiveCounterChance,
                TechniqueMotionSuccess=techniqueMotionSuccess>=0?Mathf.Clamp01(techniqueMotionSuccess):defaults.TechniqueMotionSuccess,
                DoubleAttackChance=doubleAttackChance>=0?doubleAttackChance:defaults.DoubleAttackChance,
                CounterAsNormalAction=difficulty==EnemyDifficulty.Hard,StaminaMaxMultiplier=Mathf.Max(0,staminaMaxMultiplier),
                StaminaCostMultiplier=Mathf.Max(0,staminaCostMultiplier),RestMultiplier=Mathf.Max(0,restMultiplier),
                RestHealthMultiplier=Mathf.Max(0,restHealthMultiplier>=0?restHealthMultiplier:defaults.RestHealthMultiplier),
                ThreatFromTaunt=Mathf.Max(0,threatFromTaunt) };
        }
        /// <summary>難易度に対応する既定ルールを生成する。</summary>
        public static DifficultyRules CreateDefault(EnemyDifficulty difficulty)
        {
            float[] delays={3.6f,3f,2.7f,2.4f,2.2f}; float[] telegraphs={1.4f,1.1f,.9f,.8f,.75f};
            float[] rates={.92f,.95f,.97f,.985f,.995f}; float[] counter={.25f,.35f,.65f,.2f,.25f};
            int i=Mathf.Clamp((int)difficulty,0,4);
            float[] counterDelayMin={.12f,.1f,.08f,.06f,.05f};
            float[] counterDelayMax={.9f,.8f,.7f,.65f,.6f};
            return new DifficultyRules { Difficulty=difficulty, ThinkDelay=delays[i], Telegraph=telegraphs[i],
                ReactiveCounterDelayMin=counterDelayMin[i], ReactiveCounterDelayMax=counterDelayMax[i],
                TechniqueMotionSuccess=rates[i], ReactiveCounterChance=counter[i],
                CounterAsNormalAction=difficulty==EnemyDifficulty.Hard, AttackWeight=70, RestWeight=20,
                TauntWeight=5, TechniqueWeight=5, ThreatFromTaunt=15, StaminaMaxMultiplier=1,
                StaminaCostMultiplier=1, RestMultiplier=1,
                RestHealthMultiplier=new[]{.1f,.125f,.15f,.175f,.2f}[i],
                DoubleAttackChance=difficulty==EnemyDifficulty.Transcendent?.2f:0f };
        }
    }

    /// <summary>選択画面から戦闘へ難易度を引き継ぐ。</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class EnemyDifficultySelection
    {
        public static EnemyDifficulty Selected = EnemyDifficulty.Transcendent;
    }
}
