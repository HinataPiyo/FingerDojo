using UnityEngine;
using UnityEngine.UI;

namespace Command
{
    /// <summary>
    /// Player攻撃コマンドを管理するクラス
    /// </summary>
    public class Attack : MonoBehaviour, IPlayerModule, ICommand
    {
        static readonly BattleState buttonState = BattleState.Attack;
        [SerializeField] Button button;

        [Header("QTE用UI")]
        [SerializeField] TimingBarController timingBarCtrl;
        [SerializeField] CommandTimingQTE cmd_TimingQTE;

        public PlayerStateController p_module { get; private set; }

        public void Initialize(PlayerStateController p)
        {
            p_module = p;
            button.onClick.AddListener(() => p_module.StateChange(buttonState, this));
        }

        public void Execute()
        {
            GameManager.Instance.EnemyHealth.E_Counter.CheckCounterAction();      // 敵がカウンターをするか判定
            // 難易度ギミック用に、今回の入力が連続攻撃履歴へ加算されることを通知する。
            GameManager.Instance.EnemyHealth.DecisionController.RegisterPlayerCommand(0, true);
            AudioManager.Instance.PlaySE("sigekibutton_click");
            p_module.P_Animator.SetBool("Attack", true);
            GameUIManager.Instance.SetCMDInteractable(false);

            // タイミングバーを出現
            timingBarCtrl.gameObject.SetActive(true);
            cmd_TimingQTE.gameObject.SetActive(true);
        }
    }
}