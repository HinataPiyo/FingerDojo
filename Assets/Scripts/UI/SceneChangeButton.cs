using UnityEngine;
using UnityEngine.UI;

public class SceneChangeButton : MonoBehaviour
{
    [SerializeField] SceneName targetScene;
    Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Change);
    }

    void Change() => SceneChangeManager.ChangeScene(targetScene);
}