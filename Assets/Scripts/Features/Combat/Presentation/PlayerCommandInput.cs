using System.Collections.Generic;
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

    BattleSession battleSession;
    EventSubscriptionScope subscriptions;
    Dictionary<StateType, Button> commands = new Dictionary<StateType, Button>();

    public void Bind(BattleSession root)
    {
        Unbind();
        battleSession = root;

        btn_FingerStrike.onClick.AddListener(OnFingerStrikeClicked);
        btn_Counter.onClick.AddListener(OnCounterClicked);
        btn_Rest.onClick.AddListener(OnRestClicked);
        btn_Taunt.onClick.AddListener(OnTauntClicked);
        btn_Technique.onClick.AddListener(OnTechniqueClicked);

        // 他行動中はボタンを無効化する
        subscriptions = new EventSubscriptionScope();
        subscriptions.Subscribe<System.Action<StateType, StateType>>(
            h => battleSession.Self.StateChanged += h,
            h => battleSession.Self.StateChanged -= h,
            OnStateChanged);
        
        commands[StateType.FingerStrike] = btn_FingerStrike;
        commands[StateType.Counter] = btn_Counter;
        commands[StateType.Rest] = btn_Rest;
        commands[StateType.Taunt] = btn_Taunt;
        commands[StateType.Technique] = btn_Technique;
    }

    public void Unbind()
    {
        btn_FingerStrike.onClick.RemoveListener(OnFingerStrikeClicked);
        btn_Counter.onClick.RemoveListener(OnCounterClicked);
        btn_Rest.onClick.RemoveListener(OnRestClicked);
        btn_Taunt.onClick.RemoveListener(OnTauntClicked);
        btn_Technique.onClick.RemoveListener(OnTechniqueClicked);

        subscriptions?.Dispose();
        subscriptions = null;
        battleSession = null;
    }

    void OnFingerStrikeClicked() => OnCommand(StateType.FingerStrike);
    void OnCounterClicked() => OnCommand(StateType.Counter);
    void OnRestClicked() => OnCommand(StateType.Rest);
    void OnTauntClicked() => OnCommand(StateType.Taunt);
    void OnTechniqueClicked() => OnCommand(StateType.Technique);

    void OnStateChanged(StateType previous, StateType current)
        => SetButtonsInteractable(current == StateType.None);

    public void OnCommand(StateType type, bool active = true)
    {
        if(battleSession == null) return;

        bool accepted = battleSession.RequestAction(CombatantSide.Self, type, active);
        if(accepted)
        {
            // 必要なら、「スタミナ不足」「条件未達」などのフィードバックだけ出す[cite: 1]
        }
    }

    public void SetButtonsInteractable(bool interactable) => btnCanvasGroup.interactable = interactable;

    public void CheckCommandInteraction(float currentStamina)
    {
        foreach(var kv in commands)
        {
            if(kv.Key == StateType.Rest) continue;

            float cost = BattleSession.GetStaminaCost(kv.Key);
            if(currentStamina < cost) kv.Value.interactable = false;
            else kv.Value.interactable = true;
        }
    }

    void OnDestroy() => Unbind();
}
