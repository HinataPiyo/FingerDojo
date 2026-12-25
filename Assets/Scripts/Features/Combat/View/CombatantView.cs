using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class CombatantView : MonoBehaviour
{
    [SerializeField] Animator anim;
    [SerializeField] SliderController healthSlider;
    [SerializeField] SliderController staminaSlider;
    [SerializeField] SliderController techniqueSlider;

    [Header("UI Callback")]
    [SerializeField] float offsetRange = 1f;
    [SerializeField] UnityEvent<Vector2, float> onApplyDamageUI;

    [Header("Rest Effect")]
    [SerializeField] GameObject effect_Rest;

    [Header("Counter Effect")]
    [SerializeField] GameObject effect_Counter;
    [SerializeField] Transform pos_Effect_Counter;
    [SerializeField] GameObject text_Counter;

    [Header("Break Effect")]
    [SerializeField] TextMeshProUGUI text_BreakCount;
    CombatantContext context;
    CombatActionResolver resolver;
    EventSubscriptionScope subscriptions;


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

        // Finger strike animation
        subscriptions.Subscribe<System.Action<bool>>(
            h => context.FingerStrike.OnFingerStrike += h,
            h => context.FingerStrike.OnFingerStrike -= h,
            OnFingerStrikeChanged);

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
    }

    /// <summary>指撃状態の変化をAnimatorのFingerStrike Boolへ反映する。</summary>
    void OnFingerStrikeChanged(bool active) => anim.SetBool("FingerStrike", active);
    /// <summary>ブレイク状態の変化をAnimatorのBreak Boolへ反映する。</summary>
    void OnBreakChanged(bool active) => anim.SetBool("Break", active);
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
        Instantiate(effect_Counter, pos_Effect_Counter.position, Quaternion.identity);
        text_Counter.SetActive(true);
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
        healthSlider.HitSetSliderUI(current, max);
    }

    /// <summary>被弾時だけダメージ表示と被弾アニメーションを実行する。</summary>
    void OnDamageTaken(float amount, bool isRandomPos)
    {
        Vector2 pos = transform.position;
        if (isRandomPos) pos += Random.insideUnitCircle * offsetRange;
        onApplyDamageUI?.Invoke(pos, amount);
        anim.SetInteger("Motion", -1);
        anim.SetTrigger("Hit");
    }

    void OnStaminaChanged(float now, float max, float amount)
        => staminaSlider.HitSetSliderUI(now, max);

    /// <summary>選択された技モーション番号をAnimatorへ設定する。</summary>
    void OnTechniqueMotionClicked(int motionIndex) => anim.SetInteger("Motion", motionIndex);

    /// <summary>技成功アニメーションを開始する。</summary>
    void OnTechniqueSucceeded()
    {
        anim.SetInteger("Motion", -1);
        anim.SetTrigger("TechniqueSuccess");
    }

    /// <summary>技失敗アニメーションを開始する。</summary>
    void OnTechniqueFailed()
    {
        anim.SetInteger("Motion", -1);
        anim.SetTrigger("TechniqueFail");
    }

    /// <summary>技倍率の範囲、現在値、表示テキストを更新する。</summary>
    void OnTechniqueMultiplierChanged(float val, float min, float max)
    {
        techniqueSlider.RefreshSetSliderUI(val, max, min);
        techniqueSlider.SetText("x" + val.ToString("F2"));
    }

    /// <summary>指撃状態の出入りだけをAnimatorへ反映する。</summary>
    /// <param name="previous">遷移前の状態。</param>
    /// <param name="current">遷移後の状態。</param>
    void OnStateChanged(StateType previous, StateType current)
    {
        if (previous != StateType.FingerStrike && current != StateType.FingerStrike) return;
        anim.SetBool("FingerStrike", current == StateType.FingerStrike);
    }

    public void Unbind()
    {
        subscriptions?.Dispose();
        subscriptions = null;
        context = null;
        resolver = null;
    }
}
