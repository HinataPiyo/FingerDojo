using EnemyAction;
using UnityEngine;

/// <summary>
/// 敵の手を管理するクラス
/// </summary>
public class EnemyHealth : MonoBehaviour, IEnemyModule, IDamageble
{
    [Header("Effect")]
    [SerializeField] GameObject takeDamageUI;
    [SerializeField] GameObject effect_Hit;

    [Header("Hand Position")]
    [SerializeField] Transform handPos;


    [Header("UI")]
    [SerializeField] HealthSlider healthSlider;

    public EnemyStateController e_ctrl { get; private set; }
    Break cmd_Break;
    Counter cmd_Counter;
    CounterSuccess cmd_CounterSuccess;
    Refresh cmd_Refresh;

    float health;
    
    public float GetCurrentHealth => health;
    public Counter E_Counter => cmd_Counter;

    public void Initialize(EnemyStateController e)
    {
        e_ctrl = e;
        cmd_Break = GetComponent<Break>();
        cmd_Counter = GetComponent<Counter>();
        cmd_CounterSuccess = GetComponent<CounterSuccess>();
        cmd_Refresh = GetComponent<Refresh>();

        // Sceneの初期化後に、敵のBreak回数表示をプロフィールに合わせて初期化する。
        cmd_Break.ResetBreakCountUI();
    }

    /// <summary>
    /// 初期化処理
    /// </summary>
    public void Initialize(EenmyDifficultyListSO.Data data)
    {
        health = e_ctrl.e_profile.Status.Health;
        healthSlider.HitSetHealthUI(health, e_ctrl.e_profile.Status.Health);
    }

    /// <summary>
    /// ダメージの受け取り処理
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (GameManager.Instance.isGameEnd) return;

        cmd_Break.CheckBreak();             // ブレイク状態を更新する
        bool isCounter = cmd_CounterSuccess.CheckCounter();         // カウンター状態を更新する
        if (isCounter) return;              // カウンターが成功したら

        health -= damage;
        healthSlider.HitSetHealthUI(health, e_ctrl.e_profile.Status.Health);

        GameObject obj = Instantiate(takeDamageUI, handPos.position, Quaternion.identity, GameUIManager.Instance.WorldCanvas);
        obj.GetComponent<TakeDamageUI>().SetDamageUI(damage);

        if (health <= 0)
        {
            Die();
        }
        else
        {
            Hit();
        }
    }

    public void Hit()
    {
        cmd_Refresh.CancelRefresh();        // もしリフレッシュ中ならキャンルする
        if (e_ctrl.State == BattleState.Idle)
        {
            // ステートチェンジ
            e_ctrl.StateChange(BattleState.Hit, null);
        }

        Instantiate(effect_Hit, handPos.position, Quaternion.identity);     // Hitエフェクト
        AudioManager.Instance.PlaySE("hit");
        // CameraShake.Instance.Shake(0.2f, 1f, 5f);       // カメラシェイク
    }

    /// <summary>
    /// 死亡時の処理
    /// </summary>
    public void Die()
    {
        GameManager.Instance.GameClear();
    }
    
    /// <summary>
    /// 回復
    /// </summary>
    public float Healing(float amount)
    {
        if (GameManager.Instance.isGameEnd || amount <= 0f) return 0f;

        // 上限適用後の実回復量を返し、呼び出し側の回復予算と実HPの増分を一致させる。
        float previousHealth = health;
        health += amount;
        health = Mathf.Clamp(health, 0, e_ctrl.e_profile.Status.Health);
        healthSlider.RefreshSetHealthUI(health, e_ctrl.e_profile.Status.Health);
        return health - previousHealth;
    }
}