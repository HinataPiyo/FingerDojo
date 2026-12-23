using UnityEngine;

public class AnimationDisable : MonoBehaviour
{
    public void Destroy()
    {
        Destroy(gameObject);
    }
    
    public void Disable()
    {
        gameObject.SetActive(false);
    }
}