using TMPro;
using UnityEngine;

namespace EnemyAction
{
    public class Break : MonoBehaviour, IEnemyModule, ICommand
    {
        [SerializeField] TextMeshProUGUI breakCount_Text;
        public EnemyStateController e_ctrl { get; private set; }
        EnemyHealth e_Health;
        int nowCounterCount;

        public void Initialize(EnemyStateController e)
        {
            e_ctrl = e;
            ResetBreakCountUI();
        }

        public void Execute()
        {
            e_ctrl.E_Animator.SetBool("Break", true);
        }

        /// <summary>
        /// 時間経過後の処理
        /// </summary>
        public void DurationEvent()
        {
            ResetBreakCountUI();     // テキストを初期化
            e_ctrl.E_Animator.SetBool("Break", false);
            e_ctrl.StateChange(BattleState.Idle, null);
        }

        public void CheckBreak()
        {
            // if (GameManager.Instance.PlayerHealth.P_State == BattleState.Counter)
            {
                if (e_ctrl.State == BattleState.Break) return;

                nowCounterCount++;
                breakCount_Text.text = (e_ctrl.e_profile.Status.MaxBreakCount - nowCounterCount).ToString();

                // 最大カウント数を超えていたら
                if (e_ctrl.e_profile.Status.MaxBreakCount == nowCounterCount)
                {
                    StartBreak();        // Breakする
                    breakCount_Text.text = "0";
                }
            }
        }

        /// <summary>
        /// ブレイク開始
        /// </summary>
        void StartBreak()
        {
            // ステートをブレイク状態にする
            e_ctrl.StateChange(BattleState.Break, this);
            nowCounterCount = 0;
        }

        /// <summary>
        /// ブレイク回数のUIを初期化
        /// </summary>
        public void ResetBreakCountUI()
        {
            breakCount_Text.text = e_ctrl.e_profile.Status.MaxBreakCount.ToString();
        }
    }
}