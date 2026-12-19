using UnityEngine;

/// <summary>
/// 計算を集約させるスクリプト
/// </summary>
public class CombatCalculator : SceneSingleton<CombatCalculator>
{
    [SerializeField] EnemyStateController e_ctrl;
    [SerializeField] PlayerStateController p_ctrl;

    /// <summary>
    /// プレイヤーから敵にダメージ
    /// </summary>
    /// <param name="power"></param>
    public void PlayerToEnemyAttack(float power)
    {
        e_ctrl.TakeDamage(p_ctrl.p_data.Status.Strength * power);
    }

    /// <summary>
    /// 敵からプレイヤーにダメージ
    /// </summary>
    /// <param name="power"></param>
    public void EnemyToPlayerAttack(float power)
    {
        p_ctrl.TakeDamage(e_ctrl.e_profile.Status.Strength * power);
    }

    /// <summary>
    /// プイレイヤーから敵にカウンター
    /// </summary>
    public void PlayerToEnemyCounter()
    {
        e_ctrl.TakeDamage(p_ctrl.p_data.Status.Strength * 0.25f);
    }

    /// <summary>
    /// プイレイヤーから敵にカウンター
    /// </summary>
    public void EnemyToPlayerCounter()
    {
        p_ctrl.TakeDamage(e_ctrl.e_profile.Status.Strength * 0.25f);
    }
}