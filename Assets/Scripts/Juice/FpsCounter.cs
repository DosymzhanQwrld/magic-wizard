using UnityEngine;

public class FpsCounter : MonoBehaviour
{
    [SerializeField] float refreshTime = 0.5f;

    float timer;
    int frames;
    float fps;
    GUIStyle labelStyle;
    GUIStyle buttonStyle;

    void Update()
    {
        frames++;
        timer += Time.unscaledDeltaTime;
        if (timer < refreshTime) return;
        fps = frames / timer;
        frames = 0;
        timer = 0f;
    }

    void OnGUI()
    {
        float scale = Screen.height / 1080f;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        }
        labelStyle.fontSize = Mathf.RoundToInt(30 * scale);
        buttonStyle.fontSize = Mathf.RoundToInt(26 * scale);
        labelStyle.normal.textColor = fps >= 30f ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.4f, 0.35f);

        Rect safe = Screen.safeArea;
        float x = safe.x + 20f * scale;
        float y = Screen.height - safe.yMax + 210f * scale;
        GUI.Label(new Rect(x, y, 260f * scale, 44f * scale), $"FPS {Mathf.RoundToInt(fps)}", labelStyle);

        string fx = Juice.Enabled ? "FX ON" : "FX OFF";
        if (GUI.Button(new Rect(x, y + 48f * scale, 170f * scale, 60f * scale), fx, buttonStyle))
            Juice.SetEnabled(!Juice.Enabled);
    }
}
