using UnityEngine;

/// <summary>
/// シーンごとに1つ配置するマネージャー／UIの基底クラス。
/// dontDestroy を有効にした場合はシーンをまたいで維持し、後から作られた同じ型のオブジェクトを破棄する。
/// それ以外はシーンの寿命に従う。シーンをまたいで残す状態は <see cref="GameSession"/> に置く。
/// 
/// 派生クラスは Awake / OnDestroy を定義せず、OnSingletonAwake / OnSingletonDestroy を使うこと。
/// (定義すると基底の登録処理が呼ばれず、Instance が null のままになる)
/// </summary>
public abstract partial class SceneSingleton<T> : MonoBehaviour where T : SceneSingleton<T>
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static T Instance { get; private set; }
    [SerializeField] bool dontDestroy = false;
    bool initialized;

    /// <summary>シーン内のインスタンスを登録し、派生クラスの初期化を呼び出す。</summary>
    void Awake()
    {
        if (Instance != null && Instance != this && Instance.dontDestroy)
        {
            if (Instance.gameObject == gameObject)
                Destroy(this);
            else
                Destroy(gameObject);
            return;
        }

        // 同じシーン内の重複のみ除外する。前シーンの残りが破棄待ちの場合は新しい方に引き継ぐ。
        if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
        {
            Debug.LogWarning($"{typeof(T).Name} is duplicated in scene '{gameObject.scene.name}'.", this);
            Destroy(this);
            return;
        }

        if (dontDestroy) DontDestroyOnLoad(gameObject);
        Instance = (T)this;
        initialized = true;
        OnSingletonAwake();
    }

    /// <summary>登録を解除し、派生クラスの終了処理を呼び出す。</summary>
    void OnDestroy()
    {
        if (initialized) OnSingletonDestroy();
        if (Instance == this) Instance = null;
    }

    protected virtual void OnSingletonAwake() { }
    protected virtual void OnSingletonDestroy() { }
}
