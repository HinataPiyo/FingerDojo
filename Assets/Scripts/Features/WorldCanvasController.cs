using UnityEngine;

/// <summary>戦闘空間上のダメージとMissの表示を生成する。</summary>
public class WorldCanvasController : MonoBehaviour
{
    [SerializeField] TakeDamageUI damageUI;
    [SerializeField] GameObject missUI;

    /// <summary>指定位置にダメージ表示を生成して値を設定する。</summary>
    public void ShowDamage(Vector2 pos, float amount)
    {
        TakeDamageUI ui = Instantiate(damageUI, pos, Quaternion.identity, transform);
        ui.SetDamageUI(amount);
    }
    
    /// <summary>指定位置にミス表示を生成する。</summary>
    public void ShowMiss(Vector2 pos) => Instantiate(missUI, pos, Quaternion.identity, transform);

}
