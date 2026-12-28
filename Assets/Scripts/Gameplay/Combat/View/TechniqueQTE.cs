using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>技の見本表示、入力順と成否判定を管理する。</summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class TechniqueQTE : MonoBehaviour
{
    [SerializeField] Transform parent;
    [SerializeField] SliderController durationSlider;

    [SerializeField] Sprite[] correctSequence;
    Button[] buttons;
    CanvasGroup canvasGroup;

    List<int> sequence = new List<int>();
    List<Button> shuffle = new List<Button>();
    readonly Dictionary<Button, UnityAction> buttonHandlers = new();
    public event System.Action<int> MotionButtonClicked;
    public event System.Action<bool> OnShowExample;
    public event System.Action TechniqueSucceeded;
    public event System.Action TechniqueFailed;
    static WaitForSeconds NextPatternDelay = new WaitForSeconds(0.3f);

    Coroutine showExample;
    int lastDisplayedTenths = int.MinValue;


    /// <summary>技ボタンと表示用のCanvasGroupを取得する。</summary>
    void Awake()
    {
        buttons = parent.GetComponentsInChildren<Button>();
        canvasGroup = GetComponent<CanvasGroup>();

        IsShow(false);
    }

    /// <summary>ボタンの購読を解除する。</summary>
    void OnDestroy()
    {
        ClearButtonHandlers();
    }

    /// <summary>ボタンを並べ替え、入力判定と表示を準備する。</summary>
    void Initialize()
    {
        durationSlider.RefreshSetSliderUI(0,1);
        canvasGroup.blocksRaycasts = false;      // プレイヤーの操作を無効にする
        ClearButtonHandlers();
        shuffle.Clear();
        shuffle.AddRange(buttons);
        // Fisher–Yates法で各配置を等確率にし、比較関数の矛盾を防ぐ。
        for (int i = shuffle.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Button selected = shuffle[j];
            shuffle[j] = shuffle[i];
            shuffle[i] = selected;
        }

        for (int i = 0; i < shuffle.Count; i++)
        {
            int index = i;
           
            shuffle[i].image.color = Color.gray;
            shuffle[i].transform.GetChild(0).GetComponent<Image>().sprite = correctSequence[i];
            shuffle[index].interactable = true;

            UnityAction handler = () =>
            {
                if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
                shuffle[index].image.color = Color.white;
                sequence.Add(index);    // ボタン押下で追加
                MotionButtonClicked?.Invoke(index);
                shuffle[index].interactable = false;

                // 成否を判定する
                if (sequence.Count == correctSequence.Length)
                {
                    if (CheckSequence()) TechniqueSucceeded?.Invoke();
                    else TechniqueFailed?.Invoke();
                }
            };
            buttonHandlers[shuffle[i]] = handler;
            shuffle[i].onClick.AddListener(handler);
        }
    }

    /// <summary>
    /// ボタンのハンドラを消す処理
    /// </summary>
    void ClearButtonHandlers()
    {
        foreach (var pair in buttonHandlers)
            pair.Key.onClick.RemoveListener(pair.Value);
        buttonHandlers.Clear();
    }

    /// <summary>
    /// ボタンの順番を見せる演出
    /// </summary>
    IEnumerator ShowExample()
    {
        durationSlider.SetText("見本順");
        OnShowExample?.Invoke(true);
        yield return NextPatternDelay;
        // 順番に色を白くする
        for(int i = 0; i < shuffle.Count; i++)
        {
            shuffle[i].image.color = Color.white;
            yield return NextPatternDelay;
            shuffle[i].image.color = Color.gray;
        }

        durationSlider.SetText("始め!");
        yield return NextPatternDelay;

        canvasGroup.blocksRaycasts = true;
        OnShowExample?.Invoke(false);
    }

    /// <summary>順番が正しいか確認</summary>
    bool CheckSequence()
    {
        // sequenceが 0 ~ 3 で順番通りなら成功
        for (int i = 0; i < sequence.Count; i++)
            if (sequence[i] != i) return false;
        return true;
    }

    /// <summary>表示切替</summary>
    void IsShow(bool active)
    {
        canvasGroup.alpha = active ? 1 : 0;
        canvasGroup.blocksRaycasts = active;
    }

    /// <summary>技開始</summary>
    public void StartTechnique()
    {
        StopTechnique();
        // 見本テキストから制限時間表示へ確実に切り替える。
        lastDisplayedTenths = int.MinValue;
        IsShow(true);
        Initialize();
        showExample = StartCoroutine(ShowExample());
    }

    /// <summary>技停止</summary>
    public void StopTechnique()
    {
        if (showExample != null)
        {
            StopCoroutine(showExample);
            showExample = null;
        }
        sequence.Clear();
        ClearButtonHandlers();
        IsShow(false);
    }

    /// <summary>
    /// コマンド操作可能時間更新
    /// </summary>
    /// <param name="current">現在の時間</param>
    /// <param name="max">最大時間</param>
    public void OnControlDurationChanged(float current, float max)
    {
        durationSlider.SetImmediateValue(current, max);
        // 内部の制限時間はそのまま使い、表示する桁が変わったときだけ文字列を作る。
        int tenths = Mathf.RoundToInt(current * 10f);
        if (tenths == lastDisplayedTenths) return;
        lastDisplayedTenths = tenths;
        durationSlider.SetText(current.ToString("F1") + "s");
    }


}
