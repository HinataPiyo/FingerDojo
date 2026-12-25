namespace CombatState
{
    public class Rest
    {
        float duration;
        float elapsed;
        bool isResting;
        public Rest(float d) => duration = d;

        public event System.Action<bool> OnRestChanged;

        public void StartRest()
        {
            if (isResting) return;
            isResting = true;
            OnRestChanged?.Invoke(true);
        }

        public void StopRest()
        {
            if (!isResting) return;
            isResting = false;
            OnRestChanged?.Invoke(false);
        }

        public bool IsResting(float dt)
        {
            if(duration > 0) elapsed += dt;
            return elapsed < duration;
        }
    }
}
