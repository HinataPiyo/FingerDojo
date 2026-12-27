using TMPro;
using UnityEngine;

/// <summary>
/// ダメージを受けたときに表示されるUIを管理するクラス
/// </summary>
public class TakeDamageUI : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI damage_Text;

    /// <summary>
    /// ダメージ量を表示
    /// </summary>
    public void SetDamageUI(float damage)
    {
        // 整数表示に丸めてからTMPへ渡し、一時文字列を生成しない。
        damage_Text.SetText("{0:0}", Mathf.RoundToInt(damage));
    }
}
