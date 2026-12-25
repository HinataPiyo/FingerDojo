namespace CombatState
{
    using System;

    public class Technique
    {
        readonly float duration;
        float remaining;
        bool isActive;
        public bool IsControlTechnique { get; private set;}
        public event Action TechniqueStarted;
        public event Action TechniqueEnded;
        public event Action<int> MotionSelected;
        public event Action TechniqueSucceeded;
        public event Action TechniqueFailed;
        public event Action<float, float> OnControlDurationChanged;
        public event Action TechniqueApplyDamage;

        public Technique()
        {
            duration = CombatantData.ActiveTime.TechniqueControlDuration;
        }

        /// <summary>
        /// 技を操作可能にするかどうか
        /// </summary>
        /// <param name="active">操作可能にするか</param>
        public void SetControlTechnique(bool active)
        {
            IsControlTechnique = isActive && active;
            if (IsControlTechnique) OnControlDurationChanged?.Invoke(remaining, duration);
        }

        /// <summary>
        /// 技を開始する
        /// </summary>
        public void StartTechnique()
        {
            if (isActive) return;
            isActive = true;
            IsControlTechnique = false;
            remaining = duration;
            TechniqueStarted?.Invoke();
        }

        /// <summary>
        /// モーションを決定する（操作中のみ）
        /// </summary>
        /// <param name="i">選択したモーション</param>
        public void DecidedMotion(int i)
        {
            if (isActive && IsControlTechnique) MotionSelected?.Invoke(i);
        }

        /// <summary>
        /// 技が成功したときに呼ぶ
        /// </summary>
        public void Success()
        {
            if (!EndTechnique()) return;
            TechniqueSucceeded?.Invoke();
        }

        /// <summary>
        /// 技が失敗したときに呼ぶ
        /// </summary>
        public void Fail()
        {
            if (!EndTechnique()) return;
            TechniqueFailed?.Invoke();
        }

        /// <summary>
        /// 技をキャンセルする
        /// </summary>
        public void Cancel() => EndTechnique();

        /// <summary>
        /// 技を終了する
        /// </summary>
        /// <returns>終了できたか</returns>
        bool EndTechnique()
        {
            if (!isActive) return false;
            isActive = false;
            IsControlTechnique = false;
            TechniqueEnded?.Invoke();
            return true;
        }

        /// <summary>
        /// 技のコマンドを押下できる時間
        /// </summary>
        public void UpdateControlDuration(float dt)
        {
            if (!isActive || !IsControlTechnique || dt <= 0f) return;
            remaining = Math.Max(0f, remaining - dt);
            OnControlDurationChanged?.Invoke(remaining, duration);
            if (remaining <= 0f) Fail();
        }

        public void NotifyApplyDamage() => TechniqueApplyDamage?.Invoke();
    }
}
