using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>タイトルのGIFを展開して保持し、表示側にフレームを貸し出す。</summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class GifAssetCache
{
    /// <summary>再生に必要なフレームとGIFの情報をまとめる。</summary>
    public sealed class Entry
    {
        public List<UniGif.GifTexture> Frames;
        public int LoopCount, Width, Height;
    }

    static readonly Dictionary<string, Entry> entries = new();

    /// <summary>展開済みのGIFを取得する。</summary>
    public static bool TryGet(string path, out Entry entry) => entries.TryGetValue(path.Replace('\\', '/'), out entry);

    /// <summary>StreamingAssetsのGIFを取得し、表示前にフレームへ展開する。</summary>
    public static IEnumerator Preload(string path)
    {
        if (string.IsNullOrEmpty(path)) yield break;
        path = path.Replace('\\', '/');
        if (entries.ContainsKey(path)) yield break;
        string root = Application.streamingAssetsPath;
        string relative = System.Uri.EscapeDataString(path).Replace("%2F", "/");
        string url = root.Contains("://") ? root.TrimEnd('/') + "/" + relative
            : new System.Uri(System.IO.Path.Combine(root, path)).AbsoluteUri;
        using (var request = UnityWebRequest.Get(url))
        {
            request.timeout = 30;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"GIF事前取得失敗: {path} {request.error}");
                yield break;
            }
            Entry result = null;
            yield return UniGif.GetTextureListCoroutine(request.downloadHandler.data, (frames, loops, width, height) =>
            {
                if (frames != null) result = new Entry { Frames = frames, LoopCount = loops, Width = width, Height = height };
            }, FilterMode.Point, TextureWrapMode.Clamp);
            if (result == null) Debug.LogWarning($"GIF事前展開失敗: {path}");
            else entries[path] = result;
        }
    }

    /// <summary>利用シーンの破棄後に、キャッシュが所有するテクスチャを解放する。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear()
    {
        foreach (var entry in entries.Values)
            foreach (var frame in entry.Frames)
                if (frame?.m_texture2d != null) Object.Destroy(frame.m_texture2d);
        entries.Clear();
    }
}
