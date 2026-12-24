using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class TechniquteQTE : MonoBehaviour
{
    [SerializeField] Transform parent;

    [SerializeField] Sprite[] correctSequence;
    Button[] buttons;
    CanvasGroup canvasGroup;

    List<int> sequence = new List<int>();
    List<Button> shuffle = new List<Button>();
    readonly Dictionary<Button, UnityAction> buttonHandlers = new();
    public event System.Action<int> MotionButtonClicked;
    public event System.Action TechniqueSucceeded;
    public event System.Action TechniqueFailed;

    [System.Obsolete("Use MotionButtonClicked instead.")]
    public event System.Action<int> OnMotionButtonClicked
    {
        add => MotionButtonClicked += value;
        remove => MotionButtonClicked -= value;
    }
    [System.Obsolete("Use TechniqueSucceeded instead.")]
    public event System.Action TechniqueSuccess
    {
        add => TechniqueSucceeded += value;
        remove => TechniqueSucceeded -= value;
    }
    [System.Obsolete("Use TechniqueFailed instead.")]
    public event System.Action TechniqueFail
    {
        add => TechniqueFailed += value;
        remove => TechniqueFailed -= value;
    }

    static WaitForSeconds NextPatternDelay = new WaitForSeconds(0.3f);

    Coroutine showExample;


    void Awake()
    {
        buttons = parent.GetComponentsInChildren<Button>();
        canvasGroup = GetComponent<CanvasGroup>();

        // Initialize();

        TechniqueSucceeded += OnTechniqueEnded;
        TechniqueFailed += OnTechniqueEnded;

        IsShow(false);
    }

    void OnDestroy()
    {
        TechniqueSucceeded -= OnTechniqueEnded;
        TechniqueFailed -= OnTechniqueEnded;
        ClearButtonHandlers();
    }

    void Initialize()
    {
        canvasGroup.blocksRaycasts = false;      // プレイヤーの操作を無効にする
        ClearButtonHandlers();
        shuffle.Clear();
        shuffle.AddRange(buttons);
        shuffle.Sort((a, b) => Random.Range(-1, 2));        // ボタンをシャッフル

        for (int i = 0; i < shuffle.Count; i++)
        {
            int index = i;
           
            shuffle[i].image.color = Color.gray;
            shuffle[i].transform.GetChild(0).GetComponent<Image>().sprite = correctSequence[i];
            UnityAction handler = () =>
            {
                shuffle[index].image.color = Color.white;
                sequence.Add(index);    // ボタン押下で追加
                MotionButtonClicked?.Invoke(index);

                // 成否を判定する
                if (sequence.Count == correctSequence.Length)
                {
                    if (CheckSequence()) TechniqueSucceeded?.Invoke();
                    else
                    {
                        TechniqueFailed?.Invoke();
                        Debug.Log("Fail");
                    }
                }
            };
            buttonHandlers[shuffle[i]] = handler;
            shuffle[i].onClick.AddListener(handler);
        }
    }

    void ClearButtonHandlers()
    {
        foreach (var pair in buttonHandlers)
            pair.Key.onClick.RemoveListener(pair.Value);
        buttonHandlers.Clear();
    }

    IEnumerator ShowExample()
    {
        // 順番に色を白くする
        for(int i = 0; i < shuffle.Count; i++)
        {
            shuffle[i].image.color = Color.white;
            yield return NextPatternDelay;
            shuffle[i].image.color = Color.gray;
        }

        canvasGroup.blocksRaycasts = true;
    }

    void ResetSequence()
    {
        sequence.Clear();
        IsShow(false);
    }

    void OnTechniqueEnded() => ResetSequence();

    bool CheckSequence()
    {
        // sequenceが 0 ~ 3 で順番通りなら成功
        for (int i = 0; i < sequence.Count; i++)
            if (sequence[i] != i) return false;
        return true;
    }

    void IsShow(bool active)
    {
        canvasGroup.alpha = active ? 1 : 0;
        canvasGroup.blocksRaycasts = active;
    }

    public void StartTechnique()
    {
        IsShow(true);
        Initialize();
        showExample = StartCoroutine(ShowExample());
    }

    public void StopTechnique()
    {
        if(showExample != null) StopCoroutine(showExample);
        IsShow(false);
    }


}
