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

    BattleRoot battleRoot;

    public void Bind(BattleRoot root)
    {
        Unbind();
        battleRoot = root;

        btn_FingerStrike.onClick.AddListener(() => OnCommand(CommandType.FingerStrikeStandby));
        btn_Counter.onClick.AddListener(() => OnCommand(CommandType.Counter));
        btn_Rest.onClick.AddListener(() => OnCommand(CommandType.Rest));
        btn_Taunt.onClick.AddListener(() => OnCommand(CommandType.Taunt));
        btn_Technique.onClick.AddListener(() => OnCommand(CommandType.Technique));
    }

    public void Unbind()
    {
        btn_FingerStrike.onClick.RemoveAllListeners();
        btn_Counter.onClick.RemoveAllListeners();
        btn_Rest.onClick.RemoveAllListeners();
        btn_Taunt.onClick.RemoveAllListeners();
        btn_Technique.onClick.RemoveAllListeners();

        battleRoot = null;
    }

    public void OnCommand(CommandType type)
    {
        if(battleRoot == null) return;

        bool accepted = battleRoot.TryRequestCommand(CombatantSide.Self, type);
        if(accepted)
        {
            // 必要なら、「スタミナ不足」「条件未達」などのフィードバックだけ出す[cite: 1]
        }
    }

    void OnDestroy() => Unbind();
}