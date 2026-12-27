using UnityEngine;
using UnityEngine.UI;

public abstract class TransitionButtonBase : MonoBehaviour
{
    Button btn;
    void Awake()
    {
        btn = GetComponent<Button>();
        btn.onClick.AddListener(OnClick);

        Initialize();
    }

    protected virtual void Initialize() { }
    protected abstract void OnClick();
}