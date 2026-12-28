using UnityEngine;
using UnityEngine.UI;
/// <summary>画面を戻るボタンの操作を処理する。</summary>
public class TransitionButton : TransitionButtonBase
{
    [SerializeField] GameObject enablePanel;
    [SerializeField] GameObject disablePanel;
    
    protected override void OnClick()
    {
        if(enablePanel != null)
            enablePanel.SetActive(true);
        if(disablePanel != null)
            disablePanel.SetActive(false);
    }
}
