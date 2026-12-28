#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;
using FingerDojo.EnemyAI.Presentation;
using UnityEditor;
using UnityEngine;

/// <summary>敵の設定を直接編集し、実行用ルールとプレイヤー行動への反応を確認する。</summary>
[CustomEditor(typeof(EnemyAIDifficultySO))]
public sealed class EnemyAIDifficultyEditor : Editor
{
    enum PlayerScenario { Idle, FingerStrike, RepeatedFingerStrike, Taunt, Technique, Rest, Counter }

    PlayerScenario scenario;
    bool enemyBusy;
    float stamina = 50f;
    float threat;
    float healthRatio = 1f;
    float impactSeconds = .5f;
    int seed = 1234;
    bool previewOpen = true, timelineOpen;
    float simulationSeconds = 30f, attackInterval = 1.5f, actionLockSeconds = 1f;
    string[] timeline;

    /// <summary>設定の保存と、保存予定値を使ったプレビューを描画する。</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("敵AI 難易度設定", EditorStyles.boldLabel);
        Field("difficulty", "難易度");
        EditorGUILayout.Space();
        Section("行動テンポ");
        Field("thinkDelay", "思考間隔（秒）");
        Field("telegraph", "指撃の予告（秒）");
        Field("thinkDelayMin", "思考最短（秒）");
        Field("thinkDelayMax", "思考最長（秒）");
        Field("telegraphMin", "予告最短（秒）");
        Field("telegraphMax", "予告最長（秒）");
        EditorGUILayout.HelpBox("範囲が未設定なら固定値を使用します。予告満了後にImpactアニメーションを開始します。", MessageType.Info);
        Section("通常行動の重み");
        Field("attackWeight", "攻撃");
        Field("restWeight", "休憩");
        Field("tauntWeight", "挑発");
        Field("techniqueWeight", "技");
        EditorGUILayout.HelpBox("挑発と技の重みは煽り・技の判断に入る頻度を決めます。入った後は回数別確率で選びます。", MessageType.Info);
        Field("normalCounterWeight", "Counter（Easy〜Hard）");
        Field("feintWeight", "フェイント");
        Field("feintRecoveryRatio", "フェイント後の休憩基準");
        Section("反応Counter");
        Field("reactiveCounterChance", "反応確率");
        Field("clashCounterChance", "指撃競合時の即時Impact→Counter率");
        Field("reactiveCounterDelayMin", "反応までの最短秒数");
        Field("reactiveCounterDelayMax", "反応までの最長秒数");
        EditorGUILayout.HelpBox("指撃開始からCounter要求までの待ち時間を範囲内で抽選します。負の値は既定値を使用します。", MessageType.Info);
        Section("技と連撃");
        Field("tauntContinueFirst", "1回目の煽り継続確率");
        Field("tauntContinueSecond", "2回目の煽り継続確率");
        Field("tauntContinueThird", "3回目の煽り継続確率");
        Field("tauntContinueFourth", "4回目の煽り継続確率");
        Field("techniqueMotionSuccess", "技の各モーション成功率");
        Field("doubleAttackChance", "二段攻撃率");
        Section("スタミナと挑発");
        Field("staminaMaxMultiplier", "最大スタミナ倍率");
        Field("staminaCostMultiplier", "消費倍率");
        Field("restMultiplier", "休憩スタミナ回復倍率");
        Field("restHealthMultiplier", "休憩HP回復倍率");
        Field("threatFromTaunt", "挑発による攻撃意欲");
        serializedObject.ApplyModifiedProperties();

        var asset = (EnemyAIDifficultySO)target;
        var rules = asset.CreateRules();
        if (GUILayout.Button("選択中の難易度の既定値を適用"))
        {
            ApplyDefaults(rules.Difficulty);
            rules = asset.CreateRules();
        }
        EditorGUILayout.Space();
        DrawEffectiveRules(rules);
        previewOpen = EditorGUILayout.Foldout(previewOpen, "プレイヤー行動別プレビュー", true);
        if (previewOpen) DrawScenario(rules);
        timelineOpen = EditorGUILayout.Foldout(timelineOpen, "判断タイムライン（概算）", true);
        if (timelineOpen) DrawTimeline(rules);
    }

    /// <summary>Inspectorの区切り見出しを表示する。</summary>
    static void Section(string title)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
    }

    /// <summary>SerializedProperty経由で編集し、Undoとアセット保存を維持する。</summary>
    void Field(string property, string label)
    {
        var p = serializedObject.FindProperty(property);
        if (p != null) EditorGUILayout.PropertyField(p, new GUIContent(label, p.tooltip));
    }

    /// <summary>明示的な操作時だけ難易度の既定値をアセットへ書き込む。</summary>
    void ApplyDefaults(EnemyDifficulty difficulty)
    {
        var r = EnemyAIDifficultySO.CreateDefault(difficulty);
        serializedObject.Update();
        Set("thinkDelay", r.ThinkDelay); Set("telegraph", r.Telegraph);
        Set("thinkDelayMin", r.ThinkDelayMin); Set("thinkDelayMax", r.ThinkDelayMax);
        Set("telegraphMin", r.TelegraphMin); Set("telegraphMax", r.TelegraphMax);
        Set("feintWeight", r.FeintWeight); Set("feintRecoveryRatio", r.FeintRecoveryRatio);
        Set("attackWeight", r.AttackWeight); Set("restWeight", r.RestWeight);
        Set("tauntWeight", r.TauntWeight); Set("techniqueWeight", r.TechniqueWeight);
        Set("normalCounterWeight", r.NormalCounterWeight);
        Set("reactiveCounterChance", r.ReactiveCounterChance);
        Set("clashCounterChance", r.ClashCounterChance);
        Set("reactiveCounterDelayMin", r.ReactiveCounterDelayMin);
        Set("reactiveCounterDelayMax", r.ReactiveCounterDelayMax);
        Set("techniqueMotionSuccess", r.TechniqueMotionSuccess);
        Set("tauntContinueFirst", r.TauntContinueFirst); Set("tauntContinueSecond", r.TauntContinueSecond);
        Set("tauntContinueThird", r.TauntContinueThird); Set("tauntContinueFourth", r.TauntContinueFourth);
        Set("doubleAttackChance", r.DoubleAttackChance);
        Set("staminaMaxMultiplier", r.StaminaMaxMultiplier);
        Set("staminaCostMultiplier", r.StaminaCostMultiplier);
        Set("restMultiplier", r.RestMultiplier); Set("restHealthMultiplier", r.RestHealthMultiplier);
        Set("threatFromTaunt", r.ThreatFromTaunt);
        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>浮動小数点の設定値を書き込む。</summary>
    void Set(string name, float value) => serializedObject.FindProperty(name).floatValue = value;

    /// <summary>実行時に使う補正後の値と、技全体の成功率を表示する。</summary>
    static void DrawEffectiveRules(DifficultyRules r)
    {
        EditorGUILayout.LabelField("煽り継続 1〜4回目", $"{r.TauntContinueFirst:P0} / {r.TauntContinueSecond:P0} / {r.TauntContinueThird:P0} / {r.TauntContinueFourth:P0}");
        EditorGUILayout.LabelField("4回到達の概算", (r.TauntContinueFirst * r.TauntContinueSecond * r.TauntContinueThird * r.TauntContinueFourth).ToString("P2"));
        Section("実行時の設定");
        EditorGUILayout.LabelField("思考", $"{r.ThinkDelayMin:F2}〜{r.ThinkDelayMax:F2} 秒");
        EditorGUILayout.LabelField("指撃予告", $"{r.TelegraphMin:F2}〜{r.TelegraphMax:F2} 秒");
        EditorGUILayout.LabelField("フェイント重み / 休憩基準", $"{r.FeintWeight:F1} / {r.FeintRecoveryRatio:P0}");
        EditorGUILayout.LabelField("Counter反応", $"{r.ReactiveCounterChance:P1}　{r.ReactiveCounterDelayMin:F2}〜{r.ReactiveCounterDelayMax:F2} 秒");
        EditorGUILayout.LabelField("指撃競合時の即時対応", r.ClashCounterChance.ToString("P1"));
        if (r.ReactiveCounterDelayMin == r.ReactiveCounterDelayMax)
            EditorGUILayout.HelpBox("反応時間が固定です。時間に幅を持たせる場合は最長秒数を増やしてください。", MessageType.Info);
        EditorGUILayout.LabelField("通常Counter", r.CounterAsNormalAction ? "候補に含む" : "反応専用");
        EditorGUILayout.LabelField("技の4段全成功率", Mathf.Pow(r.TechniqueMotionSuccess, EnemyTechniqueSequence.MotionCount).ToString("P1"));
        EditorGUILayout.LabelField("二段攻撃率", r.DoubleAttackChance.ToString("P1"));
        EditorGUILayout.LabelField("最大スタミナ / 費用", $"{r.StaminaMaxMultiplier:F2} 倍 / {r.StaminaCostMultiplier:F2} 倍");
        EditorGUILayout.LabelField("休憩回復 ST / HP", $"{r.RestMultiplier:F2} 倍 / {r.RestHealthMultiplier:F2} 倍");
    }

    /// <summary>条件と乱数シードを指定し、通常抽選と反応の理由を確認する。</summary>
    void DrawScenario(DifficultyRules r)
    {
        scenario = (PlayerScenario)EditorGUILayout.EnumPopup("プレイヤーの行動", scenario);
        enemyBusy = EditorGUILayout.Toggle("敵は行動中", enemyBusy);
        stamina = Mathf.Max(0f, EditorGUILayout.FloatField("敵の現在スタミナ", stamina));
        threat = EditorGUILayout.Slider("現在の攻撃意欲", threat, 0f, EnemyAIConstants.ThreatMax);
        seed = EditorGUILayout.IntField("乱数シード", seed);
        impactSeconds = Mathf.Max(0f, EditorGUILayout.FloatField("指撃の初撃まで（秒）", impactSeconds));
        healthRatio = EditorGUILayout.Slider("敵のHP割合", healthRatio, 0f, 1f);

        if (enemyBusy)
        {
            EditorGUILayout.HelpBox("敵が行動中のため、新しい行動と反応Counterは開始できません。", MessageType.Info);
            return;
        }
        bool strike = scenario == PlayerScenario.FingerStrike || scenario == PlayerScenario.RepeatedFingerStrike;
        bool busy = scenario == PlayerScenario.Counter || scenario == PlayerScenario.Technique || strike;
        float maxStamina = 50f * r.StaminaMaxMultiplier;
        // プレビューは敵の基礎値100HP・50ST・2秒・各10%/秒を仮定する。
        var recovery = new RecoverySnapshot(healthRatio * 100f, 100f, stamina, maxStamina,
            .1f * r.RestHealthMultiplier, .1f * r.RestMultiplier, 2f,
            CombatantData.StaminaCostByAction.FingerStrike * r.StaminaCostMultiplier);
        EditorGUILayout.LabelField("通常Rest重み補正", OpponentDecisionEngine.RecoveryRestScale(r, recovery).ToString("F2"));
        var follow = OpponentDecisionEngine.ChooseFeintFollowUp(strike, busy, stamina,
            Mathf.Max(0f, 50f * r.StaminaMaxMultiplier), healthRatio,
            CombatantData.StaminaCostByAction.FingerStrike * r.StaminaCostMultiplier,
            CombatantData.StaminaCostByAction.Counter * r.StaminaCostMultiplier, r.FeintRecoveryRatio, r, recovery);
        EditorGUILayout.LabelField("フェイント後の判断例", follow.ToString());
        EditorGUILayout.HelpBox("基礎HP100・ST50・休憩2秒・各10%/秒を仮定します。指撃は予備動作中、技・Counterは行動中と仮定します。", MessageType.None);
        if (strike)
        {
            var ai = new OpponentAIService(r, seed);
            int count = scenario == PlayerScenario.RepeatedFingerStrike ? EnemyAIConstants.RepeatAttackCount : 1;
            for (int i = 0; i < count; i++) ai.RecordPlayerAttack();
            bool guaranteed = r.Difficulty >= EnemyDifficulty.Master && count >= EnemyAIConstants.RepeatAttackCount;
            bool selected = ai.ShouldCounterPlayerAttack();
            EditorGUILayout.LabelField("反応抽選", guaranteed ? "反復条件により確定" : r.ReactiveCounterChance.ToString("P1"));
            bool enoughStamina = stamina >= CombatantData.StaminaCostByAction.Counter * r.StaminaCostMultiplier;
            float min = r.ReactiveCounterDelayMin, max = r.ReactiveCounterDelayMax;
            float window = CombatantData.ActiveTime.Counter;
            float overlap = Mathf.Max(0f, Mathf.Min(max, impactSeconds) - Mathf.Max(min, impactSeconds - window));
            float timingChance = max > min ? overlap / (max - min)
                : (min <= impactSeconds && impactSeconds - min <= window ? 1f : 0f);
            float estimated = enoughStamina ? (guaranteed ? 1f : r.ReactiveCounterChance) * timingChance : 0f;
            EditorGUILayout.LabelField("受付時間内に入る概算", estimated.ToString("P1"));
            EditorGUILayout.LabelField("シードによる予約", selected ? "予約する" : "予約しない");
            if (selected)
            {
                float delay = ai.RollReactiveCounterDelay();
                bool inWindow = delay <= impactSeconds && impactSeconds - delay <= CombatantData.ActiveTime.Counter;
                EditorGUILayout.LabelField("抽選された反応待ち", $"{delay:F3} 秒");
                EditorGUILayout.LabelField("スタミナ", enoughStamina ? "受付可能" : "不足");
                EditorGUILayout.LabelField("初撃と受付時間", inWindow ? "受付範囲内" : "受付範囲外");
            }
            EditorGUILayout.HelpBox("反復は直近4秒の攻撃3回を想定。概算は敵が行動可能のままで、予約が取り消されない場合です。初撃時刻はアニメーションイベントに依存します。", MessageType.Info);
        }
        if (scenario == PlayerScenario.Technique)
        {
            EditorGUILayout.HelpBox("敵が行動可能なら、通常の思考待ちより先に攻撃を要求します。", MessageType.Info);
            return;
        }
        if (OpponentDecisionEngine.NeedsRecoveryRest(r, stamina, recovery))
        {
            EditorGUILayout.HelpBox("次の通常判断ではスタミナ不足により休憩を選びます。", MessageType.Info);
            return;
        }
        float effectiveThreat = scenario == PlayerScenario.Taunt ? Mathf.Min(EnemyAIConstants.ThreatMax, threat + r.ThreatFromTaunt) : threat;
        bool allowFeint = scenario == PlayerScenario.Idle || scenario == PlayerScenario.Taunt || scenario == PlayerScenario.Rest;
        var weights = OpponentDecisionEngine.GetNormalWeights(r, effectiveThreat, allowFeint,
            OpponentDecisionEngine.RecoveryRestScale(r, recovery), OpponentDecisionEngine.HasSufficientResources(recovery));
        if (OpponentDecisionEngine.HasSufficientResources(recovery))
            EditorGUILayout.HelpBox("HP・STがともに80%以上で指撃費用を払えるため、休憩の重みを煽り候補へ移します。煽り候補は継続抽選により技になる場合があります。", MessageType.Info);
        float total = 0f;
        foreach (var item in weights) total += item.Weight;
        Section("次の通常抽選の割合");
        if (total <= 0f) { EditorGUILayout.LabelField("重みがないため休憩を選びます。"); return; }
        foreach (var item in weights)
        {
            float share = item.Weight / total;
            Rect rect = EditorGUILayout.GetControlRect();
            EditorGUI.ProgressBar(rect, share, $"{IntentName(item.Intent)}  {share:P1}");
        }
        EditorGUILayout.HelpBox("通常抽選が行われる場合の割合です。反応Counter予約、思考待ち、行動受付により実際の頻度は変わります。", MessageType.None);
    }

    /// <summary>行動名をInspector向けに表示する。</summary>
    static string IntentName(OpponentIntent intent)
    {
        switch (intent)
        {
            case OpponentIntent.Attack: return "攻撃";
            case OpponentIntent.Rest: return "休憩";
            case OpponentIntent.Taunt: return "挑発";
            case OpponentIntent.Technique: return "技";
            case OpponentIntent.Counter: return "Counter";
            case OpponentIntent.Feint: return "フェイント";
            default: return "待機";
        }
    }

    /// <summary>明示的な実行操作で判断履歴を生成し、設定変更時に比較できるようにする。</summary>
    void DrawTimeline(DifficultyRules r)
    {
        simulationSeconds = EditorGUILayout.Slider("時間（秒）", simulationSeconds, 5f, 120f);
        attackInterval = Mathf.Max(.1f, EditorGUILayout.FloatField("指撃の反復間隔", attackInterval));
        actionLockSeconds = Mathf.Max(.05f, EditorGUILayout.FloatField("仮の行動拘束秒数", actionLockSeconds));
        if (GUILayout.Button("現在の設定で判断を試行"))
            timeline = EnemyAIEditorTimeline.Run(r, seed, simulationSeconds, attackInterval, actionLockSeconds);
        EditorGUILayout.HelpBox("AI判断の概算です。指定間隔で指撃を観測し、行動拘束を固定時間と仮定します。ダメージ、HP、実際のAnimationEventは再現しません。", MessageType.Info);
        if (timeline != null)
            foreach (string line in timeline) EditorGUILayout.LabelField(line);
    }
}
#endif
