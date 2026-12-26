using System;
using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>戦闘参加者の設定データをアセットとして保持する。</summary>
[CreateAssetMenu(fileName = "CombatantData", menuName = "CombatantData")]
public class CombatantDataSO : ScriptableObject
{
    [SerializeField] CombatantSide side;
    [SerializeField] CombatantData data;
    public CombatantSide Side => side;
    public CombatantData Data => data;
}

/// <summary>体力や威力などの戦闘設定を保持する。</summary>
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
        public static readonly float TechniqueControlDuration = 1.5f;
    }

    /// <summary>各行動のスタミナ費用を定義する。</summary>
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

    [Header("Rest 初期値")]
    [SerializeField] float rest_Duration = 2f;

    [Header("1秒あたりの回復率（0.1 = 最大値の10%）")]
    [SerializeField, Range(0, 1f), Tooltip("最大体力に対する1秒あたりの回復割合。0.1は10%を表します。")] float restRate_Health = 0.1f;
    [SerializeField, Range(0, 1f), Tooltip("最大スタミナに対する1秒あたりの回復割合。0.1は10%を表します。")] float restRate_Stamina = 0.2f;
    public float RestHealthRatePerSecond => restRate_Health;
    public float RestStaminaRatePerSecond => restRate_Stamina;
    public float RestDuration => rest_Duration;

    [Header("Taunt 初期値")]
    [SerializeField, Tooltip("Taunt時間")] float taunt_Duration = 1f;
    public float TauntDuration => taunt_Duration;

    [Header("Break 初期値")]
    [SerializeField] int breakCount = 2;
    [SerializeField] float breakDuration = 3f;
    public int BreakCount => breakCount;
    public float BreakDuration => breakDuration;

    [Header("Technique 初期値")]
    [SerializeField, Tooltip("5連撃")] int technique_Count = 5;
    [SerializeField] float technique_MaxMalutiplier = 1.25f;
    [SerializeField] float technique_MinMultiplier = 0.1f;
    [FormerlySerializedAs("technique_RatePerSecondByTaunt")]
    [SerializeField, Tooltip("煽りを最後まで続けた場合の技倍率の上昇量。0.25なら倍率が0.25増加します。")] float technique_IncreasePerTaunt = 0.25f;
    public int TechniqueCount => technique_Count;
    public float TechniqueIncreasePerTaunt => technique_IncreasePerTaunt;
    public float TechniqueMaxMultiplier => technique_MaxMalutiplier;
    public float TechniqueMinMultiplier => technique_MinMultiplier;
}