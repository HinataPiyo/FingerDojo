using UnityEngine;

/// <summary>戦闘参加者の設定データをアセットとして保持する。</summary>
[CreateAssetMenu(fileName = "CombatantData", menuName = "CombatantData")]
public class CombatantDataSO : ScriptableObject
{
    [SerializeField] CombatantSide side;
    [SerializeField] CombatantData data;
    public CombatantSide Side => side;
    public CombatantData Data => data;
}
