using UnityEngine;

namespace EnemyAction
{
    public class CounterSuccess : MonoBehaviour, IEnemyModule, ICommand
    {
        [SerializeField] Transform counterPos;
        [SerializeField] GameObject effect_Counter_Success;
        public EnemyStateController e_ctrl { get; private set; }

        public void Initialize(EnemyStateController e)
        {
            e_ctrl = e;
        }

        public void Execute()
        {
            Debug.Log("確認");
            e_ctrl.E_Animator.SetTrigger("Counter_Success");
            GameUIManager.Instance.ActiveCounterText();     // カウンターテキストをアクティブ化
            AudioManager.Instance.PlaySE("counter_success");
            Instantiate(effect_Counter_Success, counterPos.position, Quaternion.identity);      // エフェクトを生成

            // GameManager.Instance.StartMomentTime();     // 一瞬止める
        }

        public bool CheckCounter()
        {
            // カウンター中だった場合
            // 現 : カウンターは「指撃」ボタンが押された時に判定がとられる
            if (e_ctrl.State == BattleState.Counter)
            {
                CombatCalculator.Instance.EnemyToPlayerCounter();
                e_ctrl.StateChange(BattleState.Counter_Success, this);
                return true;
            }

            return false;
        }
    }
}