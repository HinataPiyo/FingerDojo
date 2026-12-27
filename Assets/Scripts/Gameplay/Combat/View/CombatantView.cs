using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CombatState;

/// <summary>戦闘モデルの変化をアニメーションとUIへ反映する。</summary>
public class CombatantView : MonoBehaviour
{
    [SerializeField] Animator anim;
    [SerializeField] SliderController healthSlider;
    [SerializeField] SliderController staminaSlider;
    [SerializeField] SliderController techniqueSlider;

    [SerializeField] GameObject text_StaminaDanger;
    const float StaminaDangerRatio = 0.2f;

    [Header("UI Callback")]
    [SerializeField, Tooltip("ランダムな位置にずらす範囲")] float offsetRange = 1f;
    [SerializeField] UnityEvent<Vector2, float> onApplyDamageUI;
    [SerializeField] UnityEvent<Vector2> onMissUI;
    [SerializeField] UnityEvent<Vector2> onBreakOutUI;
    [SerializeField] UnityEvent<Vector2> onCounterUI;

    [Header("Hit Effect")]
    [SerializeField] GameObject effect_Hit;

    [Header("Technique Effect")]
    [SerializeField] GameObject effect_Technique;
    [SerializeField] Transform pos_Effect_Technique;
    [SerializeField] GameObject text_Technique;

    [Header("Rest Effect")]
    [SerializeField] GameObject effect_Rest;

    [Header("Counter Effect")]
    [SerializeField] GameObject effect_Counter;
    [SerializeField] Transform pos_Effect_Counter;

    [Header("Break Effect")]
    [SerializeField] TextMeshProUGUI text_BreakCount;
    [SerializeField] GameObject effect_Break;

    CombatantContext context;
    CombatActionResolver resolver;
    FingerStrikeImpactRelay fingerStrikeImpactRelay;
    EventSubscriptionScope subscriptions;
    CombatPresentationPool effectPool;
    int lastTechniqueTextValue = int.MinValue;

    /// <summary>一時エフェクトの所有プールを必要時に作成する。</summary>
    CombatPresentationPool EffectPool => effectPool ??= new CombatPresentationPool(transform);


    /// <summary>
    /// キャラクターの状態イベントを購読し、AnimatorとUIへ反映する。
    /// 先に既存購読を解除するため、同じViewへの再バインドでも重複購読しない。
    /// </summary>
    /// <param name="context">表示対象キャラクターの実行時状態。</param>
    /// <param name="resolver">戦闘アクション解決器。現クラスでは保持のみ。</param>
    public void Bind(CombatantContext context, CombatActionResolver resolver)
    {
        Unbind();
        this.context = context;
        this.resolver = resolver;
        subscriptions = new EventSubscriptionScope();
        fingerStrikeImpactRelay = anim.GetComponent<FingerStrikeImpactRelay>();
        if (fingerStrikeImpactRelay == null) fingerStrikeImpactRelay = anim.gameObject.AddComponent<FingerStrikeImpactRelay>();
        fingerStrikeImpactRelay.Bind(
            id => this.context?.FingerStrike.CommitImpact(id),
            id => this.context?.FingerStrike.CompleteSequence(id));

        // Finger strike animation
        subscriptions.Subscribe<System.Action<bool>>(
            h => context.FingerStrike.OnFingerStrike += h,
            h => context.FingerStrike.OnFingerStrike -= h,
            OnFingerStrikeChanged);
        subscriptions.Subscribe<System.Action<int>>(
            h => context.FingerStrike.ImpactRequested += h,
            h => context.FingerStrike.ImpactRequested -= h,
            OnFingerStrikeImpactRequested);
        subscriptions.Subscribe<System.Action<int, FingerStrikePhase>>(
            h => context.FingerStrike.EventTimedOut += h,
            h => context.FingerStrike.EventTimedOut -= h,
            OnFingerStrikeTimeout);

        // Break animation
        subscriptions.Subscribe<System.Action<bool>>(
            h => context.Break.OnBreakOut += h,
            h => context.Break.OnBreakOut -= h,
            OnBreakChanged);
        text_BreakCount.text = context.Break.BreakCount.ToString();
        subscriptions.Subscribe<System.Action<int>>(
            h => context.Break.OnBreakCountChanged += h,
            h => context.Break.OnBreakCountChanged -= h,
            OnBreakCountChanged);

        // Taunt animation
        subscriptions.Subscribe<System.Action<bool>>(
            h => context.Taunt.OnTauntChanged += h,
            h => context.Taunt.OnTauntChanged -= h,
            OnTauntChanged);
        // Viewの再Bind時にもAnimator Boolを戦闘モデルの現在状態へ同期する。
        OnTauntChanged(context.CurrentState == StateType.Taunt);

        // Counter animation
        subscriptions.Subscribe<System.Action>(
            h => context.Counter.OnCounterChanged += h,
            h => context.Counter.OnCounterChanged -= h,
            OnCounterStarted);
        subscriptions.Subscribe<System.Action>(
            h => context.Counter.OnCounterSuccess += h,
            h => context.Counter.OnCounterSuccess -= h,
            OnCounterSucceeded);
        subscriptions.Subscribe<System.Action>(
            h => context.Counter.OnCounterFail += h,
            h => context.Counter.OnCounterFail -= h,
            OnCounterFailed);

        // Rest animation
        subscriptions.Subscribe<System.Action<bool>>(
            h => context.Rest.OnRestChanged += h,
            h => context.Rest.OnRestChanged -= h,
            OnRestChanged);

        // Health UI update
        healthSlider.RefreshSetSliderUI(context.Stats.Health, context.Stats.MaxHealth);
        subscriptions.Subscribe<System.Action<float, float>>(
            h => context.Stats.HealthChanged += h,
            h => context.Stats.HealthChanged -= h,
            OnHealthChanged);
        subscriptions.Subscribe<System.Action<float, bool>>(
            h => context.Stats.DamageTaken += h,
            h => context.Stats.DamageTaken -= h,
            OnDamageTaken);

        // Stamina UI update
        staminaSlider.RefreshSetSliderUI(context.Stats.Stamina, context.Stats.MaxStamina);
        UpdateStaminaDanger(context.Stats.Stamina, context.Stats.MaxStamina);
        subscriptions.Subscribe<System.Action<float, float, float>>(
            h => context.Stats.StaminaChanged += h,
            h => context.Stats.StaminaChanged -= h,
            OnStaminaChanged);

        // Technique UI update
        OnTechniqueMultiplierChanged(context.Technique.Multiplier, context.Data.TechniqueMinMultiplier, context.Data.TechniqueMaxMultiplier);
        subscriptions.Subscribe<System.Action<float, float, float>>(
            h => context.Technique.TechniqueMultiplierChanged += h,
            h => context.Technique.TechniqueMultiplierChanged -= h,
            OnTechniqueMultiplierChanged);

        // Technique animation
        subscriptions.Subscribe<System.Action<int>>(
            h => context.Technique.MotionSelected += h,
            h => context.Technique.MotionSelected -= h,
            OnTechniqueMotionClicked);
        subscriptions.Subscribe<System.Action>(
            h => context.Technique.TechniqueSucceeded += h,
            h => context.Technique.TechniqueSucceeded -= h,
            OnTechniqueSucceeded);
        subscriptions.Subscribe<System.Action>(
            h => context.Technique.TechniqueFailed += h,
            h => context.Technique.TechniqueFailed -= h,
            OnTechniqueFailed);
        subscriptions.Subscribe<System.Action<StateType, StateType>>(
            h => context.StateChanged += h,
            h => context.StateChanged -= h,
            OnStateChanged);

        // シーン接続時に少数だけ準備し、初回の戦闘演出での生成を減らす。
        if (effect_Hit != null) EffectPool.Prewarm(effect_Hit, 1);
        if (effect_Counter != null) EffectPool.Prewarm(effect_Counter, 1);
        if (effect_Technique != null) EffectPool.Prewarm(effect_Technique, 1);
        if (effect_Break != null) EffectPool.Prewarm(effect_Break, 1);
    }

    /// <summary>指撃状態の変化をAnimatorのFingerStrike Boolへ反映する。</summary>
    void OnFingerStrikeChanged(bool active)
    {
        // 新しい攻撃に前回の未消費Triggerを持ち越さない。
        if (active) anim.ResetTrigger("FingerStrikeImpact");
        anim.SetBool("FingerStrike", active);
    }

    /// <summary>通知欠落時に現在と遷移先のAnimator状態を記録する。</summary>
    void OnFingerStrikeTimeout(int sequenceId, FingerStrikePhase phase)
    {
        var current = anim.GetCurrentAnimatorStateInfo(0);
        bool transitioning = anim.IsInTransition(0);
        int next = transitioning ? anim.GetNextAnimatorStateInfo(0).fullPathHash : 0;
        Debug.LogWarning($"FingerStrike Animator: {context?.Side}, {sequenceId}, {phase}, " +
            $"current={current.fullPathHash}, normalized={current.normalizedTime:F2}, " +
            $"transition={transitioning}, next={next}, standby={anim.GetBool("FingerStrike")}", this);
    }
    /// <summary>指撃の番号を中継し、Impactアニメーションを開始する。</summary>
    void OnFingerStrikeImpactRequested(int sequenceId)
    {
        fingerStrikeImpactRelay?.ExpectSequence(sequenceId);
        anim.SetTrigger("FingerStrikeImpact");
    }
    /// <summary>ブレイク状態の変化をAnimatorのBreak Boolへ反映する。</summary>
    void OnBreakChanged(bool active) 
    {
        anim.SetBool("Break", active);

        if(active)
        {
            onBreakOutUI?.Invoke(transform.position);
            EffectPool.Rent(effect_Break, transform.position);
        }
    }
    /// <summary>ブレイク残数を画面上のテキストへ反映する。</summary>
    void OnBreakCountChanged(int count) => text_BreakCount.text = count.ToString();
    /// <summary>煽り状態の変化をAnimatorのTaunt Boolへ反映する。</summary>
    void OnTauntChanged(bool active) => anim.SetBool("Taunt", active);

    /// <summary>カウンター開始演出を再生し、失敗Triggerを解除する。</summary>
    void OnCounterStarted()
    {
        anim.SetTrigger("Counter");
        anim.ResetTrigger("Counter_Fail");
    }

    /// <summary>カウンター成功時のエフェクト、テキスト、アニメーションを表示する。</summary>
    void OnCounterSucceeded()
    {
        // 演出参照が未設定でも成功通知を例外で中断せず、反撃の解決を継続する。
        Vector3 position = pos_Effect_Counter != null ? pos_Effect_Counter.position : transform.position;
        if (effect_Counter != null) EffectPool.Rent(effect_Counter, position);
        onCounterUI?.Invoke(position);
        anim.SetTrigger("Counter_Success");
    }

    /// <summary>カウンター失敗アニメーションを再生する。</summary>
    void OnCounterFailed() => anim.SetTrigger("Counter_Fail");

    /// <summary>休憩状態をAnimatorと休憩エフェクトへ反映する。</summary>
    void OnRestChanged(bool active)
    {
        anim.SetBool("Rest", active);
        effect_Rest.SetActive(active);
    }

    /// <summary>体力の増減を体力バーへ反映する。</summary>
    void OnHealthChanged(float current, float max)
    {
        healthSlider.SetAnimatedValue(current, max);
    }

    /// <summary>被弾時だけダメージ表示と被弾アニメーションを実行する。</summary>
    void OnDamageTaken(float amount, bool isRandomPos)
    {
        Vector2 pos = transform.position;
        if (isRandomPos) pos += Random.insideUnitCircle * offsetRange;
        onApplyDamageUI?.Invoke(pos, amount);
        // FingerStrike/TechniqueSuccess中はDamageを受けても進行中の演出をHitで上書きしない。
        if (context != null && (context.CurrentState == StateType.FingerStrike
            || context.CurrentState == StateType.TechniqueSuccess)) return;
        anim.SetInteger("Motion", -1);
        anim.SetTrigger("Hit");

        EffectPool.Rent(effect_Hit, pos);
    }

    /// <summary>スタミナ変更をUIへ反映する。</summary>
    void OnStaminaChanged(float now, float max, float amount)
    {
        staminaSlider.SetAnimatedValue(now, max);
        UpdateStaminaDanger(now, max);
    }

    /// <summary>プレイヤーのスタミナが最大値の20%以下の間だけ警告を表示する。</summary>
    void UpdateStaminaDanger(float current, float max)
    {
        if (text_StaminaDanger == null) return;
        bool visible = context != null && context.Side == CombatantSide.Self
            && max > 0f && current <= max * StaminaDangerRatio;
        if (text_StaminaDanger.activeSelf != visible) text_StaminaDanger.SetActive(visible);
    }

    /// <summary>選択された技モーション番号をAnimatorへ設定する。</summary>
    void OnTechniqueMotionClicked(int motionIndex) => anim.SetInteger("Motion", motionIndex);

    /// <summary>技成功アニメーションを開始する。</summary>
    void OnTechniqueSucceeded()
    {
        anim.SetInteger("Motion", -1);
        anim.SetTrigger("TechniqueSuccess");

        EffectPool.Rent(effect_Technique, pos_Effect_Technique.position);
        text_Technique.SetActive(true);
        CombatEffects.TechniqueBeforeSuccess();
    }

    /// <summary>技失敗アニメーションと発動者位置のMiss表示を開始する。</summary>
    void OnTechniqueFailed()
    {
        anim.SetInteger("Motion", -1);
        anim.SetTrigger("TechniqueFail");
        // 技の失敗通知は発動者のViewだけが受ける。被弾通知とは分離して表示する。
        onMissUI?.Invoke((Vector2)transform.position);
    }

    /// <summary>技倍率の範囲、現在値、表示テキストを更新する。</summary>
    void OnTechniqueMultiplierChanged(float val, float min, float max)
    {
        techniqueSlider.SetImmediateValue(val, max, min);
        // 表示上の小数第2位が変わったときだけ文字列を作成する。
        int displayed = Mathf.RoundToInt(val * 100f);
        if (displayed == lastTechniqueTextValue) return;
        lastTechniqueTextValue = displayed;
        techniqueSlider.SetText("x" + val.ToString("F2"));
    }

    /// <summary>指撃状態の出入りだけをAnimatorへ反映する。</summary>
    /// <param name="previous">遷移前の状態。</param>
    /// <param name="current">遷移後の状態。</param>
    void OnStateChanged(StateType previous, StateType current)
    {
        if (previous != StateType.FingerStrike) return;
        // 攻撃終了・中断後に未消費のImpact要求が再生されないようにする。
        if (current != StateType.FingerStrike) anim.ResetTrigger("FingerStrikeImpact");
        // Counter等の専用中断で攻撃からHitへ移った場合は、通常の被弾演出を再生する。
        if (previous == StateType.FingerStrike && current == StateType.Hit)
        {
            anim.SetInteger("Motion", -1);
            anim.SetTrigger("Hit");
        }
    }

    /// <summary>表示のイベント購読と戦闘モデルへの参照を解除する。</summary>
    public void Unbind()
    {
        lastTechniqueTextValue = int.MinValue;
        effectPool?.Dispose();
        effectPool = null;
        subscriptions?.Dispose();
        subscriptions = null;
        if (fingerStrikeImpactRelay != null) fingerStrikeImpactRelay.Bind(null, null);
        fingerStrikeImpactRelay = null;
        if (text_StaminaDanger != null) text_StaminaDanger.SetActive(false);
        context = null;
        resolver = null;
    }

    /// <summary>シーン破棄時に購読と一時エフェクトを解除する。</summary>
    void OnDestroy() => Unbind();
}
