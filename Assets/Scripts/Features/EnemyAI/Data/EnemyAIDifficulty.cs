using FingerDojo.EnemyAI.Core;
using UnityEngine;

namespace FingerDojo.EnemyAI.Data
{
    /// <summary>
    /// 敵の行動選択、反応、スタミナ収支を難易度別のアセットとして調整する。
    /// 戦闘開始時に設定をDifficultyRulesへ変換し、AIの判断と戦闘セッションの能力補正に渡す。
    /// 同じ戦闘処理を使いながら、Inspectorから難易度ごとのテンポと行動傾向を調整できる。
    /// </summary>
    [CreateAssetMenu(fileName="EnemyAIDifficulty", menuName="FingerDojo/Enemy AI Difficulty")]
    public sealed class EnemyAIDifficultySO : ScriptableObject
    {
        /// <summary>対応する難易度を指定する。未設定の確率や時間の既定値を選ぶ基準にもなる。</summary>
        [SerializeField] EnemyDifficulty difficulty;
        // 思考間隔は次の通常行動を選ぶ頻度、予告時間は敵の指撃を開始してからImpact要求までの間隔を調整する。
        [Header("Weights")]
        [SerializeField, Tooltip("通常行動を選び直すまでの秒数。0以下では難易度の既定値を使う。")] float thinkDelay;
        [SerializeField, Tooltip("敵の指撃の予告からImpact要求までの秒数。0以下では既定値を使う。")] float telegraph;
        /// <summary>通常判断までの待ち時間を範囲で指定する。未設定時は固定値を使用する。</summary>
        [SerializeField, Min(-1f)] float thinkDelayMin = -1f, thinkDelayMax = -1f;
        /// <summary>指撃開始からImpact要求までの予告時間を範囲で指定する。</summary>
        [SerializeField, Min(-1f)] float telegraphMin = -1f, telegraphMax = -1f;
        // 重みは相対値。例えば70と20はそれぞれ固定の百分率ではなく、候補全体に対する比率になる。
        /// <summary>攻撃、休憩、挑発、技の通常行動候補の相対的な選ばれやすさ。</summary>
        [SerializeField] float attackWeight=70f, restWeight=20f, tauntWeight=5f, techniqueWeight=5f;
        /// <summary>EasyからHardの通常Counter候補に加える相対重み。</summary>
        [SerializeField, Min(0f)] float normalCounterWeight = 5f;
        /// <summary>攻撃のない状況でCounterを見せるフェイントの相対重み。</summary>
        [SerializeField, Min(0f)] float feintWeight;
        /// <summary>フェイント後にHPまたはスタミナがこの割合を下回れば休憩を優先する。</summary>
        [SerializeField, Range(0f, 1f)] float feintRecoveryRatio = .65f;
        /// <summary>双方の指撃予備動作が重なった際、即時ImpactからCounterを狙う確率。</summary>
        [SerializeField, Range(0f, 1f)] float clashCounterChance = -1f;
        /// <summary>技を選ぶまでの各段階で、煽りを続ける条件付き確率。</summary>
        [SerializeField, Range(0f, 1f)] float tauntContinueFirst = -1f, tauntContinueSecond = -1f,
            tauntContinueThird = -1f, tauntContinueFourth = -1f;
        /// <summary>攻撃観測時のCounter発動率と、技の各モーションの成功率。技は4回すべての成功で成立する。</summary>
        [Header("Chances")]
        // 負の値は難易度の既定確率を使用する。0は発動しない設定として扱う。
        [SerializeField, Range(-1f,1f)] float reactiveCounterChance=-1f;
        [SerializeField, Range(-1f,1f)] float techniqueMotionSuccess=-1f;
        /// <summary>指撃開始を観測してからCounterを要求するまでの最短秒数。負の値では既定値を使う。</summary>
        [SerializeField, Tooltip("指撃開始からCounter要求までの最短秒数。負の値は難易度の既定値。")]
        float reactiveCounterDelayMin = -1f;
        /// <summary>Counter反応時間の最長秒数。最短秒数以上に補正して使用する。</summary>
        [SerializeField, Tooltip("指撃開始からCounter要求までの最長秒数。負の値は難易度の既定値。")]
        float reactiveCounterDelayMax = -1f;
        /// <summary>連続指撃を選ぶ確率。負の値では難易度の既定値を使用する。</summary>
        [Header("Multipliers")]
        [SerializeField, Range(-1f,1f)] float doubleAttackChance=-1f;
        /// <summary>戦闘データの最大スタミナに掛ける倍率。0.5なら最大値を半分にする。</summary>
        [SerializeField, Tooltip("0.5ならCombatantDataの最大スタミナの50%。")]
        float staminaMaxMultiplier=1f;
        /// <summary>各行動の標準スタミナ費用に掛ける倍率。値を上げるほど連続行動の負担が増える。</summary>
        [SerializeField, Tooltip("0.5なら各行動の標準スタミナ費用の50%。")]
        float staminaCostMultiplier=1f;
        /// <summary>Rest中の標準スタミナ回復率に掛ける倍率。HP回復は別の倍率で調整する。</summary>
        [SerializeField, Tooltip("0.5ならRest中の標準回復率の50%。")]
        float restMultiplier=1f;
        /// <summary>Rest中の標準HP回復率に掛ける倍率。負の値では難易度の既定値を使用する。</summary>
        [SerializeField, Tooltip("0.15ならRest中の標準HP回復率の15%。")]
        float restHealthMultiplier=-1f;
        /// <summary>プレイヤーの挑発開始時に敵の攻撃意欲へ加算する量。意欲は時間経過で減衰し、攻撃の重みに加わる。</summary>
        [SerializeField] float threatFromTaunt=15f;
        /// <summary>
        /// アセットの設定を実行用ルールへ変換する。
        /// 未指定の確率や時間に既定値を適用し、倍率が負にならないよう補正する。
        /// EasyからHardではCounterを通常行動候補にも追加する。
        /// </summary>
        public DifficultyRules CreateRules()
        {
            DifficultyRules defaults = CreateDefault(difficulty);
            var rules = new DifficultyRules { Difficulty=difficulty, ThinkDelay=Mathf.Max(.1f,thinkDelay>0?thinkDelay:defaults.ThinkDelay),
                Telegraph=Mathf.Max(.05f,telegraph>0?telegraph:defaults.Telegraph), AttackWeight=attackWeight,RestWeight=restWeight,
                TauntWeight=tauntWeight,TechniqueWeight=techniqueWeight,ReactiveCounterChance=reactiveCounterChance>=0?reactiveCounterChance:defaults.ReactiveCounterChance,
                TechniqueMotionSuccess=techniqueMotionSuccess>=0?Mathf.Clamp01(techniqueMotionSuccess):defaults.TechniqueMotionSuccess,
                DoubleAttackChance=doubleAttackChance>=0?doubleAttackChance:defaults.DoubleAttackChance,
                ReactiveCounterDelayMin=reactiveCounterDelayMin>=0?reactiveCounterDelayMin:defaults.ReactiveCounterDelayMin,
                ReactiveCounterDelayMax=Mathf.Max(reactiveCounterDelayMin>=0?reactiveCounterDelayMin:defaults.ReactiveCounterDelayMin,
                    reactiveCounterDelayMax>=0?reactiveCounterDelayMax:defaults.ReactiveCounterDelayMax),
                CounterAsNormalAction=UsesNormalCounter(difficulty),StaminaMaxMultiplier=Mathf.Max(0,staminaMaxMultiplier),
                NormalCounterWeight=Mathf.Max(0f,normalCounterWeight),
                FeintWeight=Mathf.Max(0f,feintWeight), FeintRecoveryRatio=Mathf.Clamp01(feintRecoveryRatio),
                ClashCounterChance=clashCounterChance < 0f ? defaults.ClashCounterChance : Mathf.Clamp01(clashCounterChance),
                TauntContinueFirst=tauntContinueFirst < 0f ? defaults.TauntContinueFirst : Mathf.Clamp01(tauntContinueFirst),
                TauntContinueSecond=tauntContinueSecond < 0f ? defaults.TauntContinueSecond : Mathf.Clamp01(tauntContinueSecond),
                TauntContinueThird=tauntContinueThird < 0f ? defaults.TauntContinueThird : Mathf.Clamp01(tauntContinueThird),
                TauntContinueFourth=tauntContinueFourth < 0f ? defaults.TauntContinueFourth : Mathf.Clamp01(tauntContinueFourth),
                StaminaCostMultiplier=Mathf.Max(0,staminaCostMultiplier),RestMultiplier=Mathf.Max(0,restMultiplier),
                RestHealthMultiplier=Mathf.Max(0,restHealthMultiplier>=0?restHealthMultiplier:defaults.RestHealthMultiplier),
                ThreatFromTaunt=Mathf.Max(0,threatFromTaunt) };
            // 旧アセットの固定秒数は、新しい範囲が未設定の場合に引き続き使用する。
            rules.ThinkDelayMin = thinkDelayMin > 0f && thinkDelayMax > 0f ? thinkDelayMin : rules.ThinkDelay;
            rules.ThinkDelayMax = thinkDelayMin > 0f && thinkDelayMax > 0f ? Mathf.Max(thinkDelayMin, thinkDelayMax) : rules.ThinkDelay;
            rules.TelegraphMin = telegraphMin > 0f && telegraphMax > 0f ? telegraphMin : rules.Telegraph;
            rules.TelegraphMax = telegraphMin > 0f && telegraphMax > 0f ? Mathf.Max(telegraphMin, telegraphMax) : rules.Telegraph;
            return rules;
        }

        /// <summary>Hardまでは通常行動にもCounterを含め、Master以上では反応時だけ使用する。</summary>
        static bool UsesNormalCounter(EnemyDifficulty difficulty) =>
            difficulty >= EnemyDifficulty.Easy && difficulty <= EnemyDifficulty.Hard;

        /// <summary>配列の添字に依存せず、難易度ごとの既定調整値を読み取る。</summary>
        static DifficultyRules GetDefaultProfile(EnemyDifficulty difficulty)
        {
            switch (difficulty)
            {
                case EnemyDifficulty.Normal:
                    return Profile(difficulty, think: 1.5f, telegraph: 1.275f, motionSuccess: .95f,
                        counterChance: .35f, counterMin: .25f, counterMax: 1.2f, healthRecovery: .25f);
                case EnemyDifficulty.Hard:
                    return Profile(difficulty, think: 1f, telegraph: .9f, motionSuccess: .97f,
                        counterChance: .6f, counterMin: .2f, counterMax: 1.1f, healthRecovery: .4f);
                case EnemyDifficulty.Master:
                    return Profile(difficulty, think: .65f, telegraph: .85f, motionSuccess: .985f,
                        counterChance: .75f, counterMin: .18f, counterMax: 1f, healthRecovery: .6f);
                case EnemyDifficulty.Transcendent:
                    return Profile(difficulty, think: .3f, telegraph: .75f, motionSuccess: .995f,
                        counterChance: .9f, counterMin: .15f, counterMax: .95f, healthRecovery: .8f);
                default:
                    return Profile(EnemyDifficulty.Easy, think: 2f, telegraph: 1.6f, motionSuccess: .92f,
                        counterChance: .15f, counterMin: .35f, counterMax: 1.3f, healthRecovery: .1f);
            }
        }

        /// <summary>難易度別の時間と確率を共通の初期設定へ組み込む。</summary>
        static DifficultyRules Profile(EnemyDifficulty difficulty, float think, float telegraph,
            float motionSuccess, float counterChance, float counterMin, float counterMax, float healthRecovery)
        {
            var rules = new DifficultyRules {
                Difficulty=difficulty, ThinkDelay=think, Telegraph=telegraph,
                ReactiveCounterDelayMin=counterMin, ReactiveCounterDelayMax=counterMax,
                TechniqueMotionSuccess=motionSuccess, ReactiveCounterChance=counterChance,
                CounterAsNormalAction=UsesNormalCounter(difficulty), AttackWeight=70f, RestWeight=20f,
                TauntWeight=5f, TechniqueWeight=5f, NormalCounterWeight=5f, ThreatFromTaunt=15f,
                StaminaMaxMultiplier=1f, StaminaCostMultiplier=1f, RestMultiplier=1f,
                RestHealthMultiplier=healthRecovery,
                DoubleAttackChance=difficulty==EnemyDifficulty.Transcendent ? .2f : 0f
            };
            // Hardを基準に、下位は予告と休憩の余裕を増やし、上位は反応と行動傾向を段階的に調整する。
            switch (difficulty)
            {
                case EnemyDifficulty.Easy:
                    rules.AttackWeight=60; rules.RestWeight=25; rules.TauntWeight=8; rules.TechniqueWeight=7;
                    rules.NormalCounterWeight=3; rules.StaminaMaxMultiplier=.8f; rules.StaminaCostMultiplier=1.2f;
                    rules.RestMultiplier=.8f; rules.ThreatFromTaunt=10; break;
                case EnemyDifficulty.Normal:
                    rules.AttackWeight=65; rules.RestWeight=22; rules.TauntWeight=7; rules.TechniqueWeight=6;
                    rules.NormalCounterWeight=4; rules.StaminaMaxMultiplier=.95f; rules.StaminaCostMultiplier=1.05f;
                    rules.RestMultiplier=.95f; rules.ThreatFromTaunt=12; break;
                case EnemyDifficulty.Hard:
                    rules.StaminaMaxMultiplier=1.1f; rules.StaminaCostMultiplier=.9f; rules.RestMultiplier=1.05f; break;
                case EnemyDifficulty.Master:
                    rules.AttackWeight=65; rules.RestWeight=18; rules.TauntWeight=7; rules.TechniqueWeight=10;
                    rules.NormalCounterWeight=0;
                    rules.StaminaMaxMultiplier=1.25f; rules.StaminaCostMultiplier=.75f;
                    rules.RestMultiplier=1.15f; rules.ThreatFromTaunt=18; rules.DoubleAttackChance=.12f; break;
                case EnemyDifficulty.Transcendent:
                    rules.AttackWeight=60; rules.RestWeight=15; rules.TauntWeight=10; rules.TechniqueWeight=15;
                    rules.NormalCounterWeight=0;
                    rules.StaminaMaxMultiplier=1.4f; rules.StaminaCostMultiplier=.6f;
                    rules.RestMultiplier=1.2f; rules.ThreatFromTaunt=20; break;
            }
            switch (difficulty)
            {
                case EnemyDifficulty.Easy: SetTempo(rules, 1.6f, 2.4f, 1.35f, 1.85f, 2f); break;
                case EnemyDifficulty.Normal: SetTempo(rules, 1.2f, 1.8f, 1.05f, 1.5f, 5f); break;
                case EnemyDifficulty.Hard: SetTempo(rules, .8f, 1.2f, .8f, 1.2f, 10f); break;
                case EnemyDifficulty.Master: SetTempo(rules, .45f, .85f, .65f, 1.05f, 18f); break;
                case EnemyDifficulty.Transcendent: SetTempo(rules, .1f, .5f, .5f, .95f, 25f); break;
            }
            switch (difficulty)
            {
                case EnemyDifficulty.Normal: rules.ClashCounterChance=.05f; break;
                case EnemyDifficulty.Hard: rules.ClashCounterChance=.15f; break;
                case EnemyDifficulty.Master: rules.ClashCounterChance=.30f; break;
                case EnemyDifficulty.Transcendent: rules.ClashCounterChance=.45f; break;
            }
            // 各段階に到達した場合の条件付き継続確率を難易度別に設定する。
            switch (difficulty)
            {
                case EnemyDifficulty.Normal: SetTauntChances(rules, .25f, .17f, .1f, .05f); break;
                case EnemyDifficulty.Hard: SetTauntChances(rules, .35f, .25f, .15f, .09f); break;
                case EnemyDifficulty.Master: SetTauntChances(rules, .42f, .32f, .22f, .14f); break;
                case EnemyDifficulty.Transcendent: SetTauntChances(rules, .5f, .4f, .3f, .2f); break;
                default: SetTauntChances(rules, .15f, .1f, .05f, .02f); break;
            }
            return rules;
        }
        /// <summary>煽りの初回から4回目までの継続確率を設定する。</summary>
        static void SetTauntChances(DifficultyRules r, float first, float second, float third, float fourth)
        {
            r.TauntContinueFirst=first; r.TauntContinueSecond=second;
            r.TauntContinueThird=third; r.TauntContinueFourth=fourth;
        }
        /// <summary>難易度別の予告・思考時間範囲とフェイント重みを設定する。</summary>
        static void SetTempo(DifficultyRules r, float thinkMin, float thinkMax, float impactMin, float impactMax, float feint)
        {
            r.ThinkDelayMin=thinkMin; r.ThinkDelayMax=thinkMax;
            r.TelegraphMin=impactMin; r.TelegraphMax=impactMax;
            r.FeintWeight=feint; r.FeintRecoveryRatio=.65f;
        }
        /// <summary>
        /// EasyからTranscendentまでの既定ルールを生成する。
        /// アセットがない場合の動作と、未指定項目の補完に使用する。
        /// 思考間隔、予告、反応確率、技の成功率などを難易度ごとに設定する。
        /// </summary>
        public static DifficultyRules CreateDefault(EnemyDifficulty difficulty)
        {
            return GetDefaultProfile(difficulty);
        }
    }

    /// <summary>選択画面で指定された難易度を保持し、戦闘開始時の設定選択に使用する。</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class EnemyDifficultySelection
    {
        public static EnemyDifficulty Selected = EnemyDifficulty.Transcendent;
    }
}
