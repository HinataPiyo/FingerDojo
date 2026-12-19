using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Command
{
    /// <summary>
    /// 休息コマンドの実行クラス
    /// ButtonUIにアタッチ
    /// </summary>
    public class Refresh : MonoBehaviour, IPlayerModule, ICommand
    {
        static readonly BattleState buttonState = BattleState.Refresh;
        [SerializeField] Button button;

        [Header("Effect")]
        [SerializeField] GameObject effect_Refresh;

        [Header("Hand Position")]
        [SerializeField] Transform refreshPos;

        public PlayerStateController p_module { get; private set; }
        GameObject refresh_Particle;
        Coroutine cor_Refresh;
        public bool isRefresh { get; private set; }

        public void Initialize(PlayerStateController p)
        {
            p_module = p;
            button.onClick.AddListener(() => p_module.StateChange(buttonState, this));
        }

        /// <summary>
        /// 休息コマンドの実行処理
        /// </summary>
        public void Execute()
        {
            // Refreshを選ぶと攻撃連打が途切れるため、敵側の履歴をリセットする。
            GameManager.Instance.EnemyHealth.DecisionController.RegisterPlayerCommand(5, false);
            if (cor_Refresh != null)
            {
                StopCoroutine(cor_Refresh);
                cor_Refresh = null;
            }

            p_module.P_Animator.SetBool("Refresh", true);
            cor_Refresh = StartCoroutine(RefreshFlow());
            GameUIManager.Instance.SetCMDInteractable(false);       // ボタンを押せなくする
            refresh_Particle = Instantiate(effect_Refresh, refreshPos.position, Quaternion.identity);
        }

        /// <summary>
        /// 休息フロー
        /// </summary>
        IEnumerator RefreshFlow()
        {
            isRefresh = true;
            float healPerSecond = p_module.p_data.Status.RefreshAmount / p_module.p_data.Status.RefreshTime;
            float timer = 0f;

            while (timer < p_module.p_data.Status.RefreshTime)
            {
                // 1秒あたりの回復量に基づいて体力を加算します。
                p_module.Heal(healPerSecond);
                timer += Time.deltaTime;
                yield return null;
            }

            RefreshEnd();            
            isRefresh = false;
        }

        /// <summary>
        /// 休息コマンドをキャンセル
        /// </summary>
        public void CancelRefresh()
        {
            if (cor_Refresh != null)
            {
                RefreshEnd();
                StopCoroutine(cor_Refresh);
                cor_Refresh = null;
            }

            isRefresh = false;
        }

        void RefreshEnd()
        {
            Destroy(refresh_Particle);
            p_module.P_Animator.SetBool("Refresh", false);
            p_module.StateChange(BattleState.Idle, null);
        }
    }
}