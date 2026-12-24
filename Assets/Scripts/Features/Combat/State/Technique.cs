namespace CombatState
{
    using System;

    public class Technique
    {
        public event Action TechniqueStarted;
        public event Action<int> MotionSelected;
        public event Action TechniqueSucceeded;
        public event Action TechniqueFailed;

        [Obsolete("Use TechniqueStarted instead.")]
        public event Action TechniqueStart
        {
            add => TechniqueStarted += value;
            remove => TechniqueStarted -= value;
        }

        [Obsolete("Use MotionSelected instead.")]
        public event Action<int> MotionButtonClicked
        {
            add => MotionSelected += value;
            remove => MotionSelected -= value;
        }

        [Obsolete("Use TechniqueSucceeded instead.")]
        public event Action TechniqueSuccess
        {
            add => TechniqueSucceeded += value;
            remove => TechniqueSucceeded -= value;
        }

        [Obsolete("Use TechniqueFailed instead.")]
        public event Action TechniqueFail
        {
            add => TechniqueFailed += value;
            remove => TechniqueFailed -= value;
        }

        public void StartTechnique() => TechniqueStarted?.Invoke();
        public void DecidedMotion(int i) => MotionSelected?.Invoke(i);
        public void Success() => TechniqueSucceeded?.Invoke();
        public void Fail() => TechniqueFailed?.Invoke();
    }
}
