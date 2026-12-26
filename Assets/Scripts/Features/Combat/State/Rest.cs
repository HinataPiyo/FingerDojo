namespace CombatState
{
    /// <summary>休憩の開始と終了を表示へ通知する。</summary>
    public class Rest
    {
        float duration;
        float elapsed;
        bool isResting;
        /// <summary>休憩の設定時間を保持する。</summary>
        public Rest(float d) => duration = d;

        public event System.Action<bool> OnRestChanged;

        /// <summary>休憩を開始して表示へ通知する。</summary>
        public void StartRest()
        {
            if (isResting) return;
            isResting = true;
            OnRestChanged?.Invoke(true);
        }

        /// <summary>休憩を終了して表示へ通知する。</summary>
        public void StopRest()
        {
            if (!isResting) return;
            isResting = false;
            OnRestChanged?.Invoke(false);
        }

        /// <summary>経過時間を加算し、休憩時間が残っているか返す。</summary>
        public bool IsResting(float dt)
        {
            if(duration > 0) elapsed += dt;
            return elapsed < duration;
        }
    }
}
