namespace CombatState
{
    /// <summary>Counterの開始、成功、失敗を通知する。</summary>
    public class Counter
    {
        public static readonly float CounterDamageRatio = 0.2f;
        bool isActive;
        public event System.Action OnCounterChanged;
        public event System.Action OnCounterSuccess;
        public event System.Action OnCounterFail;

        /// <summary>Counter受付を開始して表示へ通知する。</summary>
        public void StartCounter()
        {
            if (isActive) return;
            isActive = true;
            OnCounterChanged?.Invoke();
        }

        /// <summary>有効なCounterの成功を一度だけ通知する。</summary>
        public void CounterSuccess()
        {
            if (!isActive) return;
            isActive = false;
            OnCounterSuccess?.Invoke();
        }

        /// <summary>未成立のCounterを終了して失敗を通知する。</summary>
        public void CounterFail()
        {
            if (!isActive) return;
            isActive = false;
            OnCounterFail?.Invoke();
        }
    }
}
