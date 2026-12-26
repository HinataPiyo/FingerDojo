using Unity.Properties;

namespace CombatState
{
    /// <summary>煽りの開始と終了を表示へ通知する。</summary>
    public class Taunt
    {
        bool isActive;
        public event System.Action<bool> OnTauntChanged;

        /// <summary>煽りを開始し、表示へ通知する。</summary>
        public void StartTaunt()
        {
            if (isActive) return;
            isActive = true;
            OnTauntChanged?.Invoke(true);
        }

        /// <summary>煽りを終了し、表示へ通知する。</summary>
        public void StopTaunt()
        {
            if (!isActive) return;
            isActive = false;
            OnTauntChanged?.Invoke(false);
        }
    }
}
