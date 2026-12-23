using System.Data;
using UnityEngine;

namespace CombatState
{
    public class Counter
    {
        public static readonly float CounterDamageRatio = 0.2f;
        public event System.Action OnCounterChanged;
        public event System.Action OnCounterSuccess;
        
        public void StartCounter() => OnCounterChanged?.Invoke();

        public void Success() => OnCounterSuccess?.Invoke();
    }
}