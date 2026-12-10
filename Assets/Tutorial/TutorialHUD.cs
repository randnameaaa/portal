using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 新手指引 HUD：底部一行提示 + 屏幕中心准星。
/// 用 OnGUI，不依赖 Canvas / TextMeshPro 字体资源，运行时从系统里取中文字体。
/// </summary>
public class TutorialHUD : MonoBehaviour
{
    public static TutorialHUD Instance;

    private readonly List<TutorialZone> active = new List<TutorialZone>();
    private Font font;
    private GUIStyle labelStyle;
    private GUIStyle bigStyle;
    private GUIStyle promptStyle;
    private Texture2D panelTex;
    private Texture2D dotTex;

    // 准星下方的操作提示（拿/放/扔箱子）
    public string promptText;
    // 屏幕上方的大字（通关信息）
    public string persistentText;

    void Awake()
    {
        Instance = this;

        // 系统字体：微软雅黑 / 黑体，找不到再退回 Arial
        font = Font.CreateDynamicFontFromOSFont(
            new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 24);
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);

        labelStyle = new GUIStyle();
        labelStyle.font = font;
        labelStyle.fontSize = 24;
        labelStyle.alignment = TextAnchor.MiddleCenter;
        labelStyle.wordWrap = true;
        labelStyle.normal.textColor = new Color(0.93f, 0.96f, 1f);
        labelStyle.padding = new RectOffset(0, 0, 0, 0);

        bigStyle = new GUIStyle(labelStyle);
        bigStyle.fontSize = 34;
        bigStyle.fontStyle = FontStyle.Bold;
        bigStyle.normal.textColor = new Color(0.55f, 1f, 0.7f);

        promptStyle = new GUIStyle(labelStyle);
        promptStyle.fontSize = 20;
        promptStyle.normal.textColor = new Color(1f, 0.92f, 0.6f);

        panelTex = MakeTex(new Color(0.03f, 0.04f, 0.06f, 0.82f));
        dotTex = MakeTex(new Color(1f, 1f, 1f, 0.7f));
    }

    public void SetPrompt(string s) { promptText = s; }
    public void SetPersistent(string s) { persistentText = s; }

    private static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    public void Add(TutorialZone zone)
    {
        if (zone == null || active.Contains(zone)) return;
        active.Add(zone);   // 后进入的优先显示
    }

    public void Remove(TutorialZone zone)
    {
        if (zone == null) return;
        active.Remove(zone);
    }

    private string CurrentMessage()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i] != null && !string.IsNullOrEmpty(active[i].message))
                return active[i].message;
        return null;
    }

    void Update()
    {
        // 重新开始（场景已在 Build Settings 里）
        if (Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        // 准星
        if (Cursor.lockState == CursorLockMode.Locked)
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), dotTex);

        // 准星下方的操作提示
        if (!string.IsNullOrEmpty(promptText))
        {
            float w = 420f;
            Rect r = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f + 26f, w, 34f);
            GUI.Label(r, promptText, promptStyle);
        }

        // 屏幕上方的大字（通关）
        if (!string.IsNullOrEmpty(persistentText))
        {
            float w = Mathf.Min(Screen.width - 120f, 900f);
            Rect r = new Rect((Screen.width - w) * 0.5f, 44f, w, 96f);
            GUI.DrawTexture(r, panelTex);
            GUI.Label(new Rect(r.x, r.y + 12f, r.width, 72f), persistentText, bigStyle);
        }

        string msg = CurrentMessage();
        if (string.IsNullOrEmpty(msg)) return;

        float boxW = Mathf.Min(Screen.width - 160f, 760f);
        float contentW = boxW - 56f;
        float textH = labelStyle.CalcHeight(new GUIContent(msg), contentW);
        float boxH = textH + 36f;

        Rect box = new Rect((Screen.width - boxW) * 0.5f, Screen.height - boxH - 56f, boxW, boxH);
        GUI.DrawTexture(box, panelTex);
        GUI.Label(new Rect(box.x + 28f, box.y + 18f, contentW, textH), msg, labelStyle);
    }
}
