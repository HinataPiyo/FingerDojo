namespace CombatState
{
    using System;

    public class Technique
    {
        readonly float duration;
        float remaining;
        public float Multiplier { get; private set; }
        float minMultiplier;
        float maxMultiplier;
        readonly float increaseRatePerSecond;
        bool isActive;
        public bool CounterWindowOpen { get; private set; }
        public bool AttackSequenceActive { get; private set; }
        public bool IsControlTechnique { get; private set;}
        public event Action TechniqueStarted;
        public event Action TechniqueEnded;
        public event Action<int> MotionSelected;
        public event Action TechniqueSucceeded;
        public event Action TechniqueFailed;
        public event Action<float, float> OnControlDurationChanged;
        public event Action TechniqueApplyDamage;

        public event Action<float, float, float> TechniqueMultiplierChanged;

        /// <summary>技倍率と、煽り1回分の上昇量・継続時間を設定する。</summary>
        public Technique(float minMultiplier, float maxMultiplier, float increasePerTaunt, float tauntDuration)
        {
            if (!(tauntDuration > 0f) || float.IsInfinity(tauntDuration))
                throw new ArgumentOutOfRangeException(nameof(tauntDuration), "Taunt duration must be positive and finite.");

            duration = CombatantData.ActiveTime.TechniqueControlDuration;
            Multiplier = minMultiplier;
            this.minMultiplier = minMultiplier;
            this.maxMultiplier = maxMultiplier;
            increaseRatePerSecond = increasePerTaunt / tauntDuration;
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
            CounterWindowOpen = false;
            AttackSequenceActive = false;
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
            CounterWindowOpen = false;
            AttackSequenceActive = false;
            if (!EndTechnique()) return;
            TechniqueFailed?.Invoke();
            ResetMultiplierByTaunt();
        }

        /// <summary>
        /// 技をキャンセルする
        /// </summary>
        public void Cancel() { CounterWindowOpen = false; AttackSequenceActive = false; EndTechnique(); }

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

        public void NotifyApplyDamage()
        {
            if (AttackSequenceActive) return;
            AttackSequenceActive = true;
            CounterWindowOpen = false;
            TechniqueApplyDamage?.Invoke();
        }
        public void CompleteAttackSequence() { AttackSequenceActive = false; CounterWindowOpen = false; }
        public void OpenCounterWindow() { if (AttackSequenceActive) CounterWindowOpen = true; }
        public void CloseCounterWindow() => CounterWindowOpen = false;

    #region Tauntによる増加
        public void ResetMultiplierByTaunt()
        {
            Multiplier = minMultiplier;
            TechniqueMultiplierChanged?.Invoke(Multiplier, minMultiplier, maxMultiplier);
        }

        /// <summary>
        /// 煽りの経過時間に比例して技倍率を増加させる。
        /// </summary>
        /// <param name="dt">煽りが継続した時間（秒）。</param>
        public void IncreaseMultiplierByTaunt(float dt)
        {
            if (dt <= 0f) return;
            Multiplier += increaseRatePerSecond * dt;
            if (Multiplier > maxMultiplier) Multiplier = maxMultiplier;
            TechniqueMultiplierChanged?.Invoke(Multiplier, minMultiplier, maxMultiplier);
        }
    #endregion
    }
}
