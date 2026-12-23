using UnityEngine;

public class WorldCanvasController : MonoBehaviour
{
    [SerializeField] TakeDamageUI damageUI;

    public void ShowDamage(Vector2 pos, float amount)
    {
        TakeDamageUI ui = Instantiate(damageUI, pos, Quaternion.identity, transform);
        ui.SetDamageUI(amount);
    }

}