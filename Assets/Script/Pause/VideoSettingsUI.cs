using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VideoSettingsUI : MonoBehaviour
{
    public Slider brightnessSlider;
    public TMP_Text brightnessLockedLabel;   // teks "Locked (research build)" di samping slider
    public Toggle researchToggle;            // toggle "Research Build"
    public TMP_Dropdown displayDropdown;     // satu dropdown: Fullscreen + beberapa ukuran Windowed

    struct Entry
    {
        public DisplayMode mode;
        public Vector2Int resolution;
        public string label;
    }

    readonly List<Entry> entries = new List<Entry>();

    void OnEnable()
    {
        GameSettings.SettingsReset += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        GameSettings.SettingsReset -= Refresh;
    }

    void Refresh()
    {
        RefreshBrightnessUI();
        BuildDisplayOptions();
    }

    void RefreshBrightnessUI()
    {
        bool locked = GameSettings.ResearchMode;

        if (researchToggle) researchToggle.SetIsOnWithoutNotify(locked);

        if (brightnessSlider)
        {
            brightnessSlider.SetValueWithoutNotify(GameSettings.Brightness);
            brightnessSlider.interactable = !locked;
        }

        if (brightnessLockedLabel) brightnessLockedLabel.gameObject.SetActive(locked);
    }

    void BuildDisplayOptions()
    {
        if (!displayDropdown) return;

        entries.Clear();
        Vector2Int selected = GameSettings.SelectedResolution;

        // 1. Fullscreen (borderless, resolusi monitor)
        entries.Add(new Entry { mode = DisplayMode.Borderless, resolution = selected, label = "Fullscreen" });

        // 2. Windowed: semua ukuran kecuali yang sebesar monitor (selalu yang terakhir di daftar)
        List<Vector2Int> options = GameSettings.GetResolutionOptions();
        int count = options.Count > 1 ? options.Count - 1 : options.Count;
        for (int i = count - 1; i >= 0; i--)   // dari besar ke kecil
        {
            entries.Add(new Entry
            {
                mode = DisplayMode.Windowed,
                resolution = options[i],
                label = $"Windowed {options[i].x} x {options[i].y}"
            });
        }

        // Pilihan yang aktif sekarang
        int current = 0;
        if (GameSettings.Mode == DisplayMode.Windowed)
        {
            int bestDiff = int.MaxValue;
            for (int i = 1; i < entries.Count; i++)
            {
                int diff = Mathf.Abs(entries[i].resolution.x * entries[i].resolution.y - selected.x * selected.y);
                if (diff < bestDiff) { bestDiff = diff; current = i; }
            }
        }

        var labels = new List<string>();
        foreach (var e in entries) labels.Add(e.label);

        displayDropdown.ClearOptions();
        displayDropdown.AddOptions(labels);
        displayDropdown.SetValueWithoutNotify(current);
        displayDropdown.RefreshShownValue();
    }

    // ---------- Dihubungkan ke event UI ----------

    public void SetBrightness(float v)          // Slider → On Value Changed (Dynamic float)
    {
        GameSettings.SetBrightness(v);
    }

    public void SetResearchMode(bool on)        // Toggle → On Value Changed (Dynamic bool)
    {
        GameSettings.SetResearchMode(on);
        RefreshBrightnessUI();
    }

    public void SetDisplay(int index)           // Dropdown → On Value Changed (Dynamic int)
    {
        if (index < 0 || index >= entries.Count) return;
        Entry e = entries[index];

        // Fullscreen tidak mengubah ukuran jendela terakhir yang dipilih
        Vector2Int res = e.mode == DisplayMode.Borderless ? GameSettings.SelectedResolution : e.resolution;
        GameSettings.SetDisplay(e.mode, res);
    }

    public void ResetAll()                      // Tombol Reset → On Click
    {
        GameSettings.ResetToDefaults();
    }
}