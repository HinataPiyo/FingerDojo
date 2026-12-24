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
    // --- ステート変更後（効果継続時間がない状態の場合）の解除時間
    public static class ActiveTime
    {
        public static readonly float FingerStrike = 0.5f;
        public static readonly float Hit = 0.25f;
        public static readonly float Counter = 0.3f;
        public static readonly float TechniqueSuccess = 0.5f;
        public static readonly float TechniqueFail = 0.5f;
    }

    public static class StaminaCostByAction
    {
        public static readonly float FingerStrike = 5f;
        public static readonly float Counter = 3f;
        public static readonly float Break = 10f;
        public static readonly float Taunt = 3f;
        public static readonly float Technique = 5f;
    }
    
    [Header("基本ステータス")]
    [SerializeField] int health = 100;
    [SerializeField] int stamina = 50;
    [SerializeField] int power = 10;

    public int Health => health;
    public int Stamina => stamina;
    public int Power => power;

    [Header("1秒間で回復する量%")]
    [SerializeField] float rest_Duration = 2f;
    [SerializeField] float restRate_Health = 1f;
    [SerializeField] float restRate_Stamina = 3f;
    public float RestRateHealth => restRate_Health;
    public float RestRateStamina => restRate_Stamina;
    public float RestDuration => rest_Duration;

    [Header("Taunt 初期値")]
    [SerializeField, Tooltip("Taunt耐性")] int taunt_Resistance = 100;
    [SerializeField, Tooltip("Taunt時間")] float taunt_Duration = 1f;
    [SerializeField, Tooltip("1度のTaunt量")] float taunt_Amount = 10f;
    public float TauntResistance => taunt_Resistance;
    public float TauntDuration => taunt_Duration;
    public float TauntAmount => taunt_Amount;

    [Header("Break 初期値")]
    [SerializeField] int breakCount = 2;
    [SerializeField] float breakDuration = 3f;
    public int BreakCount => breakCount;
    public float BreakDuration => breakDuration;
}