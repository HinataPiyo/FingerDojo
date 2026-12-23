namespace CombatState
{
    public class FingerStrike
    {
        int power;
        public FingerStrike(int power) => this.power = power;
        public event System.Action<bool> OnFingerStrike;
        public void Notify(bool active) => OnFingerStrike?.Invoke(active);
        public float CalculatePower()
        {
            return power;
        }
    }
}