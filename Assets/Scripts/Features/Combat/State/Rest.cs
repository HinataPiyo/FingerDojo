namespace CombatState
{
    public class Rest
    {
        float duration;
        float elapsed;
        public Rest(float d) => duration = d;

        public event System.Action<bool> OnRestChanged;

        public void StartRest() => OnRestChanged?.Invoke(true);
        public void StopRest() => OnRestChanged?.Invoke(false);

        public bool IsResting(float dt)
        {
            if(duration > 0) elapsed += dt;
            return elapsed < duration;
        }
    }
}