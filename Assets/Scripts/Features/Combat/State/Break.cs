using UnityEngine;

namespace CombatState
{
    /// <summary>ブレイク残数と成立通知を管理する。</summary>
    public class Break
    {
        public bool IsBroken => BreakCount <= 0;
        public int BreakCount { get; private set; }

        public event System.Action<int> OnBreakCountChanged;
        public event System.Action<bool> OnBreakOut;
        int maxBreak;

        /// <summary>ブレイク残数の上限と現在値を設定する。</summary>
        public Break(int breakCount)
        {
            maxBreak = breakCount;
            BreakCount = maxBreak;
        }

        /// <summary>
        /// ブレイクカウントをリセットする
        /// </summary>
       public void ResetBreakCount()
        {
            BreakCount = maxBreak;
            OnBreakCountChanged?.Invoke(BreakCount);
            OnBreakOut?.Invoke(false);
        }

        /// <summary>
        /// ブレイクカウントを減らす
        /// </summary>
        public bool BreakCountDown()
        {
            if (BreakCount <= 0) return true;
            BreakCount--;
            BreakCount = Mathf.Max(0, BreakCount);
            OnBreakCountChanged?.Invoke(BreakCount);
            bool broken = BreakCount <= 0;
            if(broken) OnBreakOut?.Invoke(true);
            return broken;
        }
    }
}
