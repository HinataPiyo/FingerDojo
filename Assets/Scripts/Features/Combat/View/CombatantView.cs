using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class CombatantView : MonoBehaviour
{
    [SerializeField] Animator anim;
    [SerializeField] HealthSlider healthSlider;

    [Header("UI Callback")]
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
    TechniqueController technique;

    // --- Events ---
    System.Action<bool> fingerStrikeHandler;
    System.Action<bool> breakHandler;
    System.Action<bool> tauntHandler;
    System.Action counterHandler;
    System.Action counterSuccessHandler;
    System.Action counterFailHandler;
    System.Action<bool> restHandler;
    System.Action<float, float, float> healthHandler;
    System.Action<int> breakCountHandler;


    /// <summary>
    /// ロジックをバインドするためのメソッド
    /// </summary>
    /// <param name="context"></param>
    /// <param name="technique"></param>
    public void Bind(CombatantContext context, TechniqueController technique)
    {
        this.context = context;
        this.technique = technique;

        // Finger strike animation
        fingerStrikeHandler = active => anim.SetBool("FingerStrike", active);
        context.FingerStrike.OnFingerStrike += fingerStrikeHandler;

        // Break animation
        breakHandler = active => anim.SetBool("Break", active);
        breakCountHandler = count => text_BreakCount.text = count.ToString();
        context.Break.OnBreakOut += breakHandler;
        text_BreakCount.text = context.Break.BreakCount.ToString();
        context.Break.OnBreakCountChanged += breakCountHandler;

        // Taunt animation
        tauntHandler = active => anim.SetBool("Taunt", active);
        context.Taunt.OnTauntChanged += tauntHandler;

        // Counter animation
        counterHandler = () => {
            anim.SetTrigger("Counter");
            anim.ResetTrigger("Counter_Fail");
        };
        counterSuccessHandler = () =>
        {
            Instantiate(effect_Counter, pos_Effect_Counter.position, Quaternion.identity);
            text_Counter.SetActive(true);
            anim.SetTrigger("Counter_Success");
        };
        counterFailHandler = () => anim.SetTrigger("Counter_Fail");

        context.Counter.OnCounterChanged += counterHandler;
        context.Counter.OnCounterSuccess += counterSuccessHandler;
        context.Counter.OnCounterFail += counterFailHandler;

        // Rest animation
        restHandler = active => {
            anim.SetBool("Rest", active);
            effect_Rest.SetActive(active);
        };
        context.Rest.OnRestChanged += restHandler;

        // Health UI update
        healthHandler = (cur, max, amt) =>
        {
            onApplyDamageUI?.Invoke(transform.position, amt);
            healthSlider.HitSetHealthUI(cur, max);
            anim.SetTrigger("Hit");
        };
        healthSlider.RefreshSetHealthUI(context.Stats.Health, context.Stats.MaxHealth);
        context.Stats.HealthChanged += healthHandler;

        context.CommandChanged += OnCommandChanged;
    }

    void OnCommandChanged(StateType previous, StateType current)
    {
        if (previous != StateType.FingerStrike && current != StateType.FingerStrike) return;
        anim.SetBool("FingerStrike", current == StateType.FingerStrike);
    }

    public void Unbind()
    {
        if (context == null) return;

        context.FingerStrike.OnFingerStrike -= fingerStrikeHandler;
        context.Break.OnBreakOut -= breakHandler;
        context.Break.OnBreakCountChanged -= breakCountHandler;
        context.CommandChanged -= OnCommandChanged;
        context.Counter.OnCounterChanged -= counterHandler;
        context.Counter.OnCounterSuccess -= counterSuccessHandler;
        context.Counter.OnCounterFail -= counterFailHandler;
        context.Rest.OnRestChanged -= restHandler;
        context.Stats.HealthChanged -= healthHandler;
        context.Break.OnBreakCountChanged -= breakCountHandler;
        context.Taunt.OnTauntChanged -= tauntHandler;
        // context.OnTechnique -= () => anim.SetTrigger("Technique");

        context = null;
        technique = null;
    }
}
