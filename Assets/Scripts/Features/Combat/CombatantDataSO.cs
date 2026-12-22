using UnityEngine;

[CreateAssetMenu(fileName = "CombatantData", menuName = "CombatantData")]
public class CombatantDataSO : ScriptableObject
{
    [SerializeField] CombatantSide side;
    [SerializeField] CombatantData data;
    public CombatantSide Side => side;
    public CombatantData Data => data;
}

[System.Serializable]
public sealed class CombatantData
{
    [Header("基本ステータス")]
    [SerializeField] int health = 100;
    [SerializeField] int stamina = 50;
    [SerializeField] int power = 10;

    public int Health => health;
    public int Stamina => stamina;
    public int Power => power;

    [Header("1秒間で回復する量%")]
    [SerializeField] float restRate_Health = 1f;
    [SerializeField] float restRate_Stamina = 3f;
    public float RestRateHealth => restRate_Health;
    public float RestRateStamina => restRate_Stamina;

    [Header("Taunt 初期値")]
    [SerializeField, Tooltip("Taunt耐性")] int taunt_Resistance = 100;
    [SerializeField, Tooltip("Taunt時間")] float taunt_Duration = 1f;
    [SerializeField, Tooltip("1度のTaunt量")] float taunt_Amount = 10f;
    public float TauntResistance => taunt_Resistance;
    public float TauntDuration => taunt_Duration;
    public float TauntAmount => taunt_Amount;

    [Header("Break 初期値")]
    [SerializeField] int breakCount = 2;
    public int BreakCount => breakCount;
}