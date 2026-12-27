using System.Collections.Generic;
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
    int staminaEligibility;
    bool matchEnded;

    /// <summary>戦闘セッションとボタンを接続し、押下可否を反映する。</summary>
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
        subscriptions.Subscribe<System.Action>(
            h => battleSession.Self.ActionAvailabilityChanged += h,
            h => battleSession.Self.ActionAvailabilityChanged -= h,
            RefreshButtons);
        subscriptions.Subscribe<System.Action>(
            h => battleSession.Opponent.ActionAvailabilityChanged += h,
            h => battleSession.Opponent.ActionAvailabilityChanged -= h,
            RefreshButtons);
        subscriptions.Subscribe<System.Action<float, float, float>>(
            h => battleSession.Self.Stats.StaminaChanged += h,
            h => battleSession.Self.Stats.StaminaChanged -= h,
            OnStaminaChanged);
        subscriptions.Subscribe<System.Action<float, float>>(
            h => battleSession.Self.Stats.HealthChanged += h,
            h => battleSession.Self.Stats.HealthChanged -= h,
            OnHealthChanged);
        subscriptions.Subscribe<System.Action<float, float>>(
            h => battleSession.Opponent.Stats.HealthChanged += h,
            h => battleSession.Opponent.Stats.HealthChanged -= h,
            OnHealthChanged);
        
        commands[StateType.FingerStrike] = btn_FingerStrike;
        commands[StateType.Counter] = btn_Counter;
        commands[StateType.Rest] = btn_Rest;
        commands[StateType.Taunt] = btn_Taunt;
        commands[StateType.Technique] = btn_Technique;
        RefreshButtons();
    }

    /// <summary>ボタンと戦闘イベントの購読を解除する。</summary>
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

    /// <summary>指撃の実行を要求する。</summary>
    void OnFingerStrikeClicked() => OnCommand(StateType.FingerStrike);
    /// <summary>Counterの実行を要求する。</summary>
    void OnCounterClicked() => OnCommand(StateType.Counter);
    /// <summary>休憩の実行を要求する。</summary>
    void OnRestClicked() => OnCommand(StateType.Rest);
    /// <summary>煽りの実行を要求する。</summary>
    void OnTauntClicked() => OnCommand(StateType.Taunt);
    /// <summary>技の実行を要求する。</summary>
    void OnTechniqueClicked() => OnCommand(StateType.Technique);

    /// <summary>状態変更に合わせてボタンの押下可否を更新する。</summary>
    void OnStateChanged(StateType previous, StateType current)
        => RefreshButtons();

    /// <summary>行動費用を満たす条件が変わった場合だけボタンを再評価する。</summary>
    void OnStaminaChanged(float current, float max, float amount)
    {
        if (GetStaminaEligibility(current) != staminaEligibility) RefreshButtons();
    }
    /// <summary>終局状態が変わった場合だけ体力変更をボタンへ反映する。</summary>
    void OnHealthChanged(float current, float max)
    {
        if (battleSession != null && battleSession.IsMatchEnded != matchEnded) RefreshButtons();
    }

    /// <summary>プレイヤーの行動要求を戦闘セッションへ渡す。</summary>
    public void OnCommand(StateType type, bool active = true)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        if(battleSession == null) return;

        battleSession.RequestAction(CombatantSide.Self, type, active);
    }

    /// <summary>スタミナで支払えるコマンドの集合をビットで表す。</summary>
    int GetStaminaEligibility(float stamina)
    {
        int result = 0;
        foreach (var command in commands)
            if (stamina >= BattleSession.GetStaminaCost(command.Key)) result |= 1 << (int)command.Key;
        return result;
    }

    /// <summary>戦闘セッションの受付条件を各ボタンへ反映する。</summary>
    void RefreshButtons()
    {
        if (battleSession == null) return;
        staminaEligibility = GetStaminaEligibility(battleSession.Self.Stats.Stamina);
        matchEnded = battleSession.IsMatchEnded;
        // Sessionの共通可否規則を各ボタンへ投影する。CanvasGroupは終局時だけ閉じる。
        if (btnCanvasGroup != null) btnCanvasGroup.interactable = !battleSession.IsMatchEnded;
        foreach (var kv in commands)
        {
            bool allowed = battleSession.CanRequestAction(CombatantSide.Self, kv.Key);
            if (kv.Value.interactable != allowed) kv.Value.interactable = allowed;
        }
    }

    /// <summary>破棄時にイベント購読を解除する。</summary>
    void OnDestroy() => Unbind();
}
