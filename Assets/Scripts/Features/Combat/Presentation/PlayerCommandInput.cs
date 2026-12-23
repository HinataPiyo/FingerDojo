using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// プレイヤーのボタン押下を処理する
/// </summary>
public class PlayerCommandInput : MonoBehaviour
{
    [Header("FingerStrike")]
    [SerializeField] Button btn_FingerStrike;
    [Header("Counter")]
    [SerializeField] Button btn_Counter;
    [Header("Rest")]
    [SerializeField] Button btn_Rest;
    [Header("Taunt")]
    [SerializeField] Button btn_Taunt;
    [Header("Technique")]
    [SerializeField] Button btn_Technique;

    [Header("Button CanvasGroup")]
    [SerializeField] CanvasGroup btnCanvasGroup;

    BattleRoot battleRoot;
    System.Action<StateType, StateType> OnCommandChanged;

    public void Bind(BattleRoot root)
    {
        Unbind();
        battleRoot = root;

        btn_FingerStrike.onClick.AddListener(() => OnCommand(StateType.FingerStrike, true));
        btn_Counter.onClick.AddListener(() => OnCommand(StateType.Counter));
        btn_Rest.onClick.AddListener(() => OnCommand(StateType.Rest));
        btn_Taunt.onClick.AddListener(() => OnCommand(StateType.Taunt));
        btn_Technique.onClick.AddListener(() => OnCommand(StateType.Technique));

        // 他行動中はボタンを無効化する
        OnCommandChanged += (prev, next) => SetButtonsInteractable(next == StateType.None);
        battleRoot.Self.CommandChanged += OnCommandChanged;
    }

    public void Unbind()
    {
        btn_FingerStrike.onClick.RemoveAllListeners();
        btn_Counter.onClick.RemoveAllListeners();
        btn_Rest.onClick.RemoveAllListeners();
        btn_Taunt.onClick.RemoveAllListeners();
        btn_Technique.onClick.RemoveAllListeners();

        if(battleRoot != null)
            battleRoot.Self.CommandChanged -= OnCommandChanged;
        battleRoot = null;
    }

    public void OnCommand(StateType type, bool active = true)
    {
        if(battleRoot == null) return;

        bool accepted = battleRoot.TryRequestCommand(CombatantSide.Self, type, active);
        if(accepted)
        {
            // 必要なら、「スタミナ不足」「条件未達」などのフィードバックだけ出す[cite: 1]
        }
    }

    public void SetButtonsInteractable(bool interactable) => btnCanvasGroup.interactable = interactable;

    void OnDestroy() => Unbind();
}