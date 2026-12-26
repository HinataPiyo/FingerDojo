using System;
using UnityEngine;

/// <summary>戦闘空間上のダメージとMissの表示を生成する。</summary>
public class WorldCanvasController : MonoBehaviour
{
    [SerializeField] TakeDamageUI damageUI;
    [SerializeField] GameObject missUI;
    [SerializeField] GameObject breakOutUI;
    [SerializeField] GameObject counterUI;
    CombatPresentationPool pool;

    /// <summary>表示時に必要になった場合だけプールを作成する。</summary>
    CombatPresentationPool Pool => pool ??= new CombatPresentationPool(transform);

    /// <summary>指定位置にダメージ表示を生成して値を設定する。</summary>
    public void ShowDamage(Vector2 pos, float amount)
    {
        if (damageUI == null) return;
        var instance = Pool.Rent(damageUI.gameObject, pos, transform);
        if (instance != null) instance.GetComponent<TakeDamageUI>().SetDamageUI(amount);
    }
    
    /// <summary>指定位置にミス表示を生成する。</summary>
    public void ShowMiss(Vector2 pos) => Pool.Rent(missUI, pos, transform);
    /// <summary>指定位置にブレイクアウト表示を生成する。</summary>
    public void ShowBreakOut(Vector2 pos) => Pool.Rent(breakOutUI, pos, transform);
    /// <summary>指定位置にカウンター表示を生成する。</summary>
    public void ShowCounter(Vector2 pos) => Pool.Rent(counterUI, pos, transform);

    /// <summary>シーン破棄時に貸出中を含む表示物を破棄する。</summary>
    void OnDestroy() => pool?.Dispose();

}
