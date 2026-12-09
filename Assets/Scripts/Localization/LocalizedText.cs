using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    string key;
    TMP_Text text;

    public string Key
    {
        get => key;
        set { key = value; Apply(); }
    }

    void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        Loc.Changed -= Apply;
    }

    void Apply()
    {
        if (string.IsNullOrEmpty(key)) return;
        if (text == null) text = GetComponent<TMP_Text>();
        text.text = Loc.Get(key);
    }
}
