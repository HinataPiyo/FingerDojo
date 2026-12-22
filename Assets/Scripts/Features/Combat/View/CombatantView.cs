using UnityEngine;

public class CombatantView : MonoBehaviour
{
    [SerializeField] Animator anim;
    [SerializeField] HealthSlider healthSlider;
    CombatantContext context;
    TechniqueController technique;
    public void Bind(CombatantContext context, TechniqueController technique)
    {
        this.context = context;
        this.technique = technique;

        context.OnFingerStrikeStandby += () => anim.SetBool("FingerStrike", true);
        context.OnFingerStrikeImpact += () => anim.SetBool("FingerStrike", false);
        
        context.OnCounter += () => anim.SetTrigger("Counter");
        context.OnRest += () => anim.SetTrigger("Rest");
        // context.OnTaunt += () => anim.SetTrigger("Taunt");
        // context.OnTechnique += () => anim.SetTrigger("Technique");

        context.Stats.HealthChanged += (cur, max, amt) =>{
            healthSlider.HitSetHealthUI(cur, max);
            anim.SetTrigger("Hit");
        };
        healthSlider.RefreshSetHealthUI(context.Stats.Health, context.Stats.MaxHealth);
    }

    public void Unbind()
    {
        if (context == null) return;
        
        context.OnFingerStrikeStandby -= () => anim.SetBool("FingerStrike", true);
        context.OnFingerStrikeImpact -= () => anim.SetBool("FingerStrike", false);
        context.OnCounter -= () => anim.SetTrigger("Counter");
        context.OnRest -= () => anim.SetTrigger("Rest");
        // context.OnTaunt -= () => anim.SetTrigger("Taunt");
        // context.OnTechnique -= () => anim.SetTrigger("Technique");

        context = null;
        technique = null;
    }
}