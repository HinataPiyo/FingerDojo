using System.Data;
using UnityEngine;

namespace CombatState
{
    public class Counter
    {
        public static readonly float CounterDamageRatio = 0.2f;
        public event System.Action OnCounterChanged;
        public event System.Action OnCounterSuccess;
        public event System.Action OnCounterFail;
        
        public void StartCounter() => OnCounterChanged?.Invoke();
        public void CounterSuccess() => OnCounterSuccess?.Invoke();
        public void CounterFail() => OnCounterFail?.Invoke();
    }
}