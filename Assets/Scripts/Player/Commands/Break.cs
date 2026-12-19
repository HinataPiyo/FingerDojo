using TMPro;
using UnityEngine;

namespace Command
{
    /// <summary>
    /// 
    /// </summary>
    public class Break : MonoBehaviour, IPlayerModule, ICommand
    {
        [SerializeField] TextMeshProUGUI breakCount_Text;
        public PlayerStateController p_ctrl { get; private set; }
        int nowBreakCount;

        public void Initialize(PlayerStateController p)
        {
            p_ctrl = p;
            ResetBreakCountUI();
        }

        public void Execute()
        {
            GameUIManager.Instance.SetCMDInteractable(false);       // UIを触れなくする
            p_ctrl.P_Animator.SetBool("Break", true);
        }

        /// <summary>
        /// 時間経過後の処理
        /// </summary>
        public void DurationEvent()
        {
            ResetBreakCountUI();     // テキストを初期化
            p_ctrl.P_Animator.SetBool("Break", false);
            p_ctrl.StateChange(BattleState.Idle, null);
        }

        /// <summary>
        /// PlayerがBreakするか確認
        /// </summary>
        public void CheckBreak()
        {
            // if (GameManager.Instance.EnemyHealth.E_State == BattleState.Counter)    // 敵がカウンター状態
            {
                if (p_ctrl.State == BattleState.Break) return;

                nowBreakCount++;
                breakCount_Text.text = (p_ctrl.p_data.Status.MaxBreakCount - nowBreakCount).ToString();

                if (p_ctrl.p_data.Status.MaxBreakCount == nowBreakCount)
                {
                    p_ctrl.StateChange(BattleState.Break, this);
                    nowBreakCount = 0;
                    breakCount_Text.text = "0";
                }
            }
        }

        /// <summary>
        /// Break回数のUIを初期化
        /// </summary>
        public void ResetBreakCountUI()
        {
            breakCount_Text.text = p_ctrl.p_data.Status.MaxBreakCount.ToString();
        }
    }
}