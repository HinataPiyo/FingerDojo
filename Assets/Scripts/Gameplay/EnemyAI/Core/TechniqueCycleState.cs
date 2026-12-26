namespace FingerDojo.EnemyAI.Core
{
    /// <summary>敵が煽りから技へ移る判断の進行を保持する。戦闘状態と倍率は戦闘モデルが所有する。</summary>
    public sealed class TechniqueCycleState
    {
        public int TauntCount { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsTechniqueQueued { get; private set; }

        /// <summary>判断結果を記録し、技を選んだ後の再抽選を防ぐ。</summary>
        public void RecordDecision(OpponentIntent intent)
        {
            if (intent == OpponentIntent.Taunt || intent == OpponentIntent.Technique) IsActive = true;
            if (intent == OpponentIntent.Technique) IsTechniqueQueued = true;
        }

        /// <summary>戦闘側が煽りを受理した場合だけ回数を増やす。中断時も維持する。</summary>
        public void RecordTauntAccepted() => TauntCount++;

        /// <summary>技の要求が受理されたら、次の判断に向けて進行を初期化する。</summary>
        public void Reset()
        {
            TauntCount = 0;
            IsActive = false;
            IsTechniqueQueued = false;
        }
    }
}
