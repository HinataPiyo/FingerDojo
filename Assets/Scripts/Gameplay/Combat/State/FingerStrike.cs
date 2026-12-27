namespace CombatState
{
    /// <summary>指撃の予備動作から完了までの段階を表す。</summary>
    public enum FingerStrikePhase { Idle, Startup, ImpactRequested, ImpactCommitted, Completed, Cancelled }
    /// <summary>指撃QTEの評価を表す。</summary>
    public enum FingerStrikeTimingGrade { Bad, Good, Great, Perfect }

    /// <summary>指撃の進行と命中確定を管理する。</summary>
    public class FingerStrike
    {
        readonly int power;
        FingerStrikePhase phase;
        int sequenceId;
        FingerStrikeTimingGrade timingGrade;

        public event System.Action ImpactResolved;
        public event System.Action<int> ImpactRequested;
        public event System.Action SequenceCompleted;
        public event System.Action<bool> OnFingerStrike;
        /// <summary>監視時間を超えたとき、表示側のAnimator診断を要求する。</summary>
        public event System.Action<int, FingerStrikePhase> EventTimedOut;

        /// <summary>キャンセル前の攻撃番号と段階を診断側へ通知する。</summary>
        public void NotifyEventTimeout() => EventTimedOut?.Invoke(sequenceId, phase);

        /// <summary>指撃の基本威力を保持する。</summary>
        public FingerStrike(int power) => this.power = power;

        public FingerStrikePhase Phase => phase;
        public int SequenceId => sequenceId;
        public bool IsSequenceActive => phase == FingerStrikePhase.Startup
            || phase == FingerStrikePhase.ImpactRequested
            || phase == FingerStrikePhase.ImpactCommitted;
        public bool IsImpactRequested => phase == FingerStrikePhase.ImpactRequested
            || phase == FingerStrikePhase.ImpactCommitted;

        /// <summary>新しい指撃の番号を発行して予備動作を開始する。</summary>
        public void Begin()
        {
            sequenceId++;
            // QTEを使わない敵の攻撃は基本Powerを使用する。
            timingGrade = FingerStrikeTimingGrade.Perfect;
            phase = FingerStrikePhase.Startup;
            Notify(true);
        }

        /// <summary>進行中の攻撃にQTE結果を記録する。Impact確定後の変更は受け付けない。</summary>
        public void SetTimingGrade(FingerStrikeTimingGrade grade)
        {
            if (phase == FingerStrikePhase.Startup) timingGrade = grade;
        }

        /// <summary>指撃の開始または終了を表示へ通知する。</summary>
        void Notify(bool active) => OnFingerStrike?.Invoke(active);

        /// <summary>Startup/QTE終了時にImpactへ進める。ダメージはまだ確定しない。</summary>
        public bool RequestImpact()
        {
            if (phase != FingerStrikePhase.Startup) return false;
            phase = FingerStrikePhase.ImpactRequested;
            Notify(false);
            ImpactRequested?.Invoke(sequenceId);
            return true;
        }

        /// <summary>Impact AnimationEventから呼び、同じ攻撃のダメージを一度だけ確定する。</summary>
        public bool CommitImpact(int expectedSequenceId)
        {
            if (expectedSequenceId != sequenceId || phase != FingerStrikePhase.ImpactRequested) return false;
            phase = FingerStrikePhase.ImpactCommitted;
            ImpactResolved?.Invoke();
            return true;
        }

        /// <summary>Impactアニメーション終端で行動ロックを解放する。</summary>
        public bool CompleteSequence(int expectedSequenceId)
        {
            if (expectedSequenceId != sequenceId || phase != FingerStrikePhase.ImpactCommitted) return false;
            phase = FingerStrikePhase.Completed;
            SequenceCompleted?.Invoke();
            return true;
        }

        /// <summary>Counter/Break/KOなどで未完了攻撃を無効化する。</summary>
        public void Cancel()
        {
            if (!IsSequenceActive) return;
            phase = FingerStrikePhase.Cancelled;
            Notify(false);
        }

        /// <summary>記録したTimingGradeから通常命中ダメージを算出する。</summary>
        public float CalculatePower()
        {
            // Bad=1からPerfect=基本Powerまでを3等分する。
            switch (timingGrade)
            {
                case FingerStrikeTimingGrade.Bad: return 1f;
                case FingerStrikeTimingGrade.Good: return 1f + (power - 1f) / 3f;
                case FingerStrikeTimingGrade.Great: return 1f + (power - 1f) * 2f / 3f;
                default: return power;
            }
        }
    }
}
