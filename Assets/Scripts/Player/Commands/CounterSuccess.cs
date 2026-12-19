using UnityEngine;

namespace Command
{
    /// <summary>
    /// カウンターコマンドを管理するクラス
    /// </summary>
    public class CounterSuccess : MonoBehaviour, ICommand
    {
        [Header("Effect")]
        [SerializeField] GameObject effect_Counter_Success;

        [Header("カウンターのエフェクト位置")]
        [SerializeField] Transform counteEffectPos;
        public PlayerStateController p_module { get; private set; }

        public void Initialize(PlayerStateController p)
        {
            p_module = p;
        }

        public void Execute()
        {
            GameUIManager.Instance.ActiveCounterText();
            p_module.P_Animator.SetTrigger("Counter_Success");
            AudioManager.Instance.PlaySE("counter_success");
            GameManager.Instance.StartMomentTime();     // 一瞬止める
            Instantiate(effect_Counter_Success, counteEffectPos.position, Quaternion.identity);      // エフェクトを生成
        }

        public bool CheckCounter()
        {
            // カウンター中だった場合
            if (p_module.State == BattleState.Counter)
            {
                CombatCalculator.instance.PlayerToEnemyCounter();
                p_module.StateChange(BattleState.Counter_Success, this);
                return true;
            }

            return false;
        }
    }
}