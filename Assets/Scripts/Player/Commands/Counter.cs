using UnityEngine;
using UnityEngine.UI;

namespace Command
{
    /// <summary>
    /// カウンターコマンドを管理するクラス
    /// </summary>
    public class Counter : MonoBehaviour, IPlayerModule, ICommand
    {
        [SerializeField] Button button;
        static readonly BattleState buttonState = BattleState.Counter;
        public PlayerStateController p_module { get; private set; }

        public void Initialize(PlayerStateController p)
        {
            p_module = p;
            button.onClick.AddListener(() => p_module.StateChange(buttonState, this));
        }

        public void Execute()
        {
            // Counterは攻撃連打ではないため、敵の連続攻撃読み状態を解除する。
            GameManager.Instance.EnemyHealth.DecisionController.RegisterPlayerCommand(3, false);
            GameUIManager.Instance.SetCMDInteractable(false);
            AudioManager.Instance.PlaySE("counter_befor");
            p_module.P_Animator.SetTrigger("Counter");
        }
    }
}