using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// BattleScene最上のクラス
/// </summary>
public sealed class BattleSceneBridge : MonoBehaviour
{
    [Header("Self")]
    [SerializeField] PlayerCommandInput playerCommandInput = null!;
    [SerializeField] FingerStrikeQTE qte_FingerStrike = null!;
    [SerializeField] CombatantView selfView = null!;
    [SerializeField] CombatantDataSO selfData = null!;


    [Header("Opponent")]
    [SerializeField] CombatantView opponentView = null!;
    [SerializeField] CombatantDataSO opponentData = null!;

    [Header("UI Callback")]
    [SerializeField] UnityEvent<Vector2, float> onApplyDamageUI;

    BattleRoot battleRoot;

    void Awake()
    {
        StartNewMatch();
    }

    /// <summary>
    /// 新しい試合を開始する
    /// </summary>
    void StartNewMatch()
    {
        // 既存購読を切る
        selfView.Unbind();
        opponentView.Unbind();

        // 新しいMatchのRootを生成
        battleRoot = new BattleRoot(selfData.Data, opponentData.Data);

        // SelfのQTE登録
        battleRoot.Self.OnFingerStrikeStandby += () => qte_FingerStrike.StartQTE();
        qte_FingerStrike.OnTimingDecided += (grade) => playerCommandInput.OnCommand(CommandType.FingerStrikeImpact);

        // 双方を同じViewクラスでバインド
        playerCommandInput.Bind(battleRoot);
        selfView.Bind(battleRoot.Self, battleRoot.Technique);
        opponentView.Bind(battleRoot.Opponent, battleRoot.Technique);

        // 双方に共通するイベントを登録
        battleRoot.Self.Stats.HealthChanged += (cur, max, amt) => onApplyDamageUI?.Invoke(selfView.transform.position, amt);
        battleRoot.Opponent.Stats.HealthChanged += (cur, max, amt) => onApplyDamageUI?.Invoke(opponentView.transform.position, amt);
    }

    void Update()
    {
        battleRoot.Tick(Time.deltaTime);
    }
}