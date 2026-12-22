namespace CombatState
{
    public class FingerStrike
    {
        int power;
        public FingerStrike(int power) => this.power = power;
        public float CalculatePower()
        {
            return power;
        }
    }
}