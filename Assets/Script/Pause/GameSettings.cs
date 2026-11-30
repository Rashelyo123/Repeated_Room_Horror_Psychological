using System;
using System.Collections.Generic;
using UnityEngine;

public enum DisplayMode { Fullscreen, Borderless, Windowed }

public static class GameSettings
{
    // ===== NILAI DEFAULT: ubah di sini kalau mau default lain =====
    public const float DefaultVolume = 1f;        // 1 = penuh (sama seperti sebelum ada setting)
    public const float DefaultSensitivity = 1f;   // 1 = lookSpeed asli PlayerController
    public const float DefaultBrightness = 0.5f;  // 0.5 = tidak ada perubahan
    public const DisplayMode DefaultDisplayMode = DisplayMode.Borderless;
    public const bool DefaultResearchMode = false; // true = build penelitian (brightness terkunci dari awal)

    const float MinSensitivity = 0.1f;
    const float MaxSensitivity = 3f;

    const string VolumeKey = "MasterVolume";
    const string SensitivityKey = "MouseSensitivity";
    const string BrightnessKey = "Brightness";
    const string ResearchKey = "ResearchMode";
    const string ModeKey = "DisplayMode";
    const string ResWidthKey = "ResWidth";
    const string ResHeightKey = "ResHeight";

    static readonly Vector2Int[] Presets =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440)
    };

    // Dipanggil setelah semua pengaturan direset, supaya UI menyegarkan tampilannya
    public static event Action SettingsReset;

    static float userBrightness = DefaultBrightness;

    public static float MouseSensitivity { get; private set; } = DefaultSensitivity;
    public static bool ResearchMode { get; private set; } = DefaultResearchMode;
    public static DisplayMode Mode { get; private set; } = DefaultDisplayMode;
    public static Vector2Int SelectedResolution { get; private set; } = new Vector2Int(1920, 1080);

    // Brightness yang benar-benar dipakai: dikunci di default saat Research Mode aktif
    public static float Brightness => ResearchMode ? DefaultBrightness : userBrightness;

    public static float MasterVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
        userBrightness = Mathf.Clamp01(PlayerPrefs.GetFloat(BrightnessKey, DefaultBrightness));
        ResearchMode = PlayerPrefs.GetInt(ResearchKey, DefaultResearchMode ? 1 : 0) == 1;
        BrightnessOverlay.Create();

        Mode = PlayerPrefs.HasKey(ModeKey)
            ? (DisplayMode)PlayerPrefs.GetInt(ModeKey)
            : ModeFromScreen(Screen.fullScreenMode);

        SelectedResolution = PlayerPrefs.HasKey(ResWidthKey)
            ? new Vector2Int(PlayerPrefs.GetInt(ResWidthKey), PlayerPrefs.GetInt(ResHeightKey))
            : new Vector2Int(Screen.width, Screen.height);

        // Terapkan pengaturan layar hanya kalau pemain pernah memilihnya
        if (PlayerPrefs.HasKey(ModeKey) || PlayerPrefs.HasKey(ResWidthKey)) ApplyDisplay();
    }

    // ---------- Setter ----------

    public static void SetMasterVolume(float v)
    {
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(v));
    }

    public static void SetMouseSensitivity(float v)
    {
        MouseSensitivity = Mathf.Clamp(v, MinSensitivity, MaxSensitivity);
        PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
    }

    public static void SetBrightness(float v)
    {
        if (ResearchMode) return;   // terkunci saat Research Mode aktif
        userBrightness = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(BrightnessKey, userBrightness);
        BrightnessOverlay.Apply(Brightness);
    }

    public static void SetResearchMode(bool on)
    {
        ResearchMode = on;
        PlayerPrefs.SetInt(ResearchKey, on ? 1 : 0);
        PlayerPrefs.Save();
        BrightnessOverlay.Apply(Brightness);   // ON = kembali ke default, OFF = nilai pilihan pemain
    }

    public static void SetDisplay(DisplayMode mode, Vector2Int chosenResolution)
    {
        Mode = mode;
        SelectedResolution = chosenResolution;
        PlayerPrefs.SetInt(ModeKey, (int)mode);
        PlayerPrefs.SetInt(ResWidthKey, chosenResolution.x);
        PlayerPrefs.SetInt(ResHeightKey, chosenResolution.y);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    // Tombol "Reset to Default" (status Research Mode tidak ikut direset)
    public static void ResetToDefaults()
    {
        SetMasterVolume(DefaultVolume);
        SetMouseSensitivity(DefaultSensitivity);

        userBrightness = DefaultBrightness;
        PlayerPrefs.SetFloat(BrightnessKey, userBrightness);
        BrightnessOverlay.Apply(Brightness);

        SetDisplay(DefaultDisplayMode, NativeResolution());
        PlayerPrefs.Save();

        SettingsReset?.Invoke();
    }

    // Hapus semua data tersimpan (dipakai menu klik kanan "Reset Saved Settings")
    public static void ClearSaved()
    {
        PlayerPrefs.DeleteKey(VolumeKey);
        PlayerPrefs.DeleteKey(SensitivityKey);
        PlayerPrefs.DeleteKey(BrightnessKey);
        PlayerPrefs.DeleteKey(ResearchKey);
        PlayerPrefs.DeleteKey(ModeKey);
        PlayerPrefs.DeleteKey(ResWidthKey);
        PlayerPrefs.DeleteKey(ResHeightKey);
        PlayerPrefs.Save();

        MouseSensitivity = DefaultSensitivity;
        userBrightness = DefaultBrightness;
        ResearchMode = DefaultResearchMode;
        BrightnessOverlay.Apply(Brightness);
    }

    // ---------- Layar ----------

    public static List<Vector2Int> GetResolutionOptions()
    {
        Vector2Int native = NativeResolution();
        var list = new List<Vector2Int>();
        foreach (var p in Presets)
            if (p.x <= native.x && p.y <= native.y) list.Add(p);
        if (!list.Contains(native)) list.Add(native);
        return list;
    }

    static Vector2Int NativeResolution()
    {
        var best = new Vector2Int(Screen.width, Screen.height);
        foreach (var r in Screen.resolutions)
            if (r.width * r.height > best.x * best.y) best = new Vector2Int(r.width, r.height);
        return best;
    }

    static void ApplyDisplay()
    {
        Vector2Int size = Mode == DisplayMode.Borderless ? NativeResolution() : SelectedResolution;
        Screen.SetResolution(size.x, size.y, ToScreenMode(Mode));
        Debug.Log($"[Settings] Display -> {Mode} {size.x}x{size.y}");
    }

    static DisplayMode ModeFromScreen(FullScreenMode m)
    {
        switch (m)
        {
            case FullScreenMode.ExclusiveFullScreen: return DisplayMode.Fullscreen;
            case FullScreenMode.FullScreenWindow: return DisplayMode.Borderless;
            default: return DisplayMode.Windowed;
        }
    }

    static FullScreenMode ToScreenMode(DisplayMode m)
    {
        switch (m)
        {
            case DisplayMode.Fullscreen: return FullScreenMode.ExclusiveFullScreen;
            case DisplayMode.Borderless: return FullScreenMode.FullScreenWindow;
            default: return FullScreenMode.Windowed;
        }
    }
}