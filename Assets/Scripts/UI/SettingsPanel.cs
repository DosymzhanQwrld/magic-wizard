using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] TMP_Text musicValue;
    [SerializeField] TMP_Text sfxValue;
    [SerializeField] TMP_Text savePathText;

    TMP_Text languageLabel;

    void Awake()
    {
        CreateLanguageButton();
    }

    void OnEnable()
    {
        Loc.Changed += Refresh;
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(SaveSystem.Data.musicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(SaveSystem.Data.sfxVolume);
        UpdateLabels();
        if (savePathText != null) savePathText.text = Loc.Get("save_file") + " " + SaveSystem.FilePath;
        if (languageLabel != null) languageLabel.text = Loc.Get("language");
    }

    public void OnMusicChanged(float value)
    {
        SaveSystem.SetMusicVolume(value);
        AudioManager.ApplyVolumes();
        UpdateLabels();
    }

    public void OnSfxChanged(float value)
    {
        SaveSystem.SetSfxVolume(value);
        AudioManager.ApplyVolumes();
        UpdateLabels();
    }

    void CreateLanguageButton()
    {
        Transform back = transform.Find("BackButton");
        if (back == null) return;

        Button copy = Instantiate(back.gameObject, transform).GetComponent<Button>();
        copy.name = "LanguageButton";
        copy.onClick = new Button.ButtonClickedEvent();
        copy.onClick.AddListener(Loc.Next);

        RectTransform backRect = (RectTransform)back;
        RectTransform rect = (RectTransform)copy.transform;
        Vector2 pos = backRect.anchoredPosition;
        backRect.anchoredPosition = new Vector2(pos.x - 270f, pos.y);
        rect.anchoredPosition = new Vector2(pos.x + 270f, pos.y);
        rect.sizeDelta = new Vector2(500f, backRect.sizeDelta.y);

        languageLabel = copy.GetComponentInChildren<TMP_Text>(true);
        LocalizedText tag = languageLabel.GetComponent<LocalizedText>();
        if (tag != null) Destroy(tag);
        languageLabel.enableAutoSizing = true;
        languageLabel.fontSizeMin = 20f;
        languageLabel.text = Loc.Get("language");
    }

    void UpdateLabels()
    {
        if (musicValue != null) musicValue.text = Loc.Get("music") + " " + Describe(SaveSystem.Data.musicVolume);
        if (sfxValue != null) sfxValue.text = Loc.Get("sound") + " " + Describe(SaveSystem.Data.sfxVolume);
    }

    static string Describe(float volume)
    {
        int percent = Mathf.RoundToInt(volume * 100);
        if (percent == 0) return Loc.Get("off");
        return $"{percent}%  ({AudioManager.ToDecibels(volume):0.0} dB)";
    }
}
