using Unity.Properties;

namespace CombatState
{
    public class Taunt
    {
        public event System.Action<bool> OnTauntChanged;
        public void StartTaunt()
        {
            OnTauntChanged?.Invoke(true);
        }

        public void StopTaunt()
        {
            OnTauntChanged?.Invoke(false);
        }
    }
}