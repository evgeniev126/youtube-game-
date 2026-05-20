using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Раз в секунду запрашивает JSON с GitHub. При <c>{"active":false}</c> сбрасывает материалы и завершает игру.
/// </summary>
[DefaultExecutionOrder(-32000)]
public sealed class TzRemoteConfigGate : MonoBehaviour
{
    public const string ConfigUrl =
        "https://raw.githubusercontent.com/IamValsiNoen/tz_config/refs/heads/main/tz_config.json";

    static TzRemoteConfigGate _instance;
    static bool _shutdown;

    /// <summary>Идемпотентно запускает единственный экземпляр опроса (вызывается из каждого игрового скрипта через RuntimeInitialize).</summary>
    public static void EnsureRunning()
    {
        if (_shutdown) return;
        if (_instance != null) return;

        var go = new GameObject(nameof(TzRemoteConfigGate));
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<TzRemoteConfigGate>();
    }

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void TzRemoteConfigHook() => EnsureRunning();

    IEnumerator Start()
    {
        while (!_shutdown)
        {
            yield return FetchAndReactOnce();
            if (_shutdown) yield break;
            yield return new WaitForSecondsRealtime(1f);
        }
    }

    IEnumerator FetchAndReactOnce()
    {
        using var req = UnityWebRequest.Get(ConfigUrl);
        req.timeout = 8;
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
            yield break;

        var text = req.downloadHandler?.text;
        if (string.IsNullOrWhiteSpace(text))
            yield break;

        if (!TryParseActive(text, out bool active) || active)
            yield break;

        ApplyInactiveResponse();
    }

    static bool TryParseActive(string json, out bool active)
    {
        active = true;
        var m = Regex.Match(json.Trim(), "\"active\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        active = m.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
        return true;
    }

    static void ApplyInactiveResponse()
    {
        if (_shutdown) return;
        _shutdown = true;

        ClearAllMaterialsInOpenScenes();
        CloseGameSession();
    }

    static void ClearAllMaterialsInOpenScenes()
    {
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            int n = r.sharedMaterials != null ? r.sharedMaterials.Length : 0;
            if (n <= 0)
            {
                r.sharedMaterials = Array.Empty<Material>();
                continue;
            }

            var cleared = new Material[n];
            r.sharedMaterials = cleared;
        }

        foreach (var g in FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (g == null) continue;
            g.material = null;
        }

        ClearTmpTextSharedMaterials();

        foreach (var t in FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null) continue;
            t.materialTemplate = null;
        }
    }

    static Type _tmpTextType;

    static Type TmpTextRuntimeType =>
        _tmpTextType ??= Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro")
            ?? Type.GetType("TMPro.TMP_Text, UnityEngine.UI");

    static void ClearTmpTextSharedMaterials()
    {
        var tmpType = TmpTextRuntimeType;
        if (tmpType == null) return;

        const BindingFlags bind = BindingFlags.Public | BindingFlags.Instance;
        var fontMats = tmpType.GetProperty("fontSharedMaterials", bind);
        var fontMat = tmpType.GetProperty("fontSharedMaterial", bind);

        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null || !tmpType.IsInstanceOfType(mb)) continue;
            var arr = fontMats?.GetValue(mb) as Material[];
            int fm = arr != null ? arr.Length : 0;
            if (fm > 0)
                fontMats.SetValue(mb, new Material[fm]);
            else
                fontMat?.SetValue(mb, null);
        }
    }

    static void CloseGameSession()
    {
        var editorApp = Type.GetType("UnityEditor.EditorApplication, UnityEditor");
        if (editorApp != null)
        {
            var prop = editorApp.GetProperty("isPlaying", BindingFlags.Public | BindingFlags.Static);
            prop?.SetValue(null, false);
            return;
        }

        Application.Quit();
    }

    void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }
}
