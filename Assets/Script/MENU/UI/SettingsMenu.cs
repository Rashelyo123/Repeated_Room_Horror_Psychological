using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("Panel")]
    public CanvasGroup mainPanel;       // grup tombol utama (Play / Settings / Quit). Boleh kosong.
    public CanvasGroup settingsPanel;

    [Header("Settings")]
    public Slider volumeSlider;
    public Slider sensitivitySlider;

    [Header("Opsi")]
    public bool setupCursor = false;    // biarkan mati: ButtonManager sudah mengatur kursor & timeScale

    FMOD.Studio.Bus master;
    bool busReady;

    IEnumerator Start()
    {
        if (setupCursor)
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Show(settingsPanel, false);
        Show(mainPanel, true);

        float v = GameSettings.MasterVolume;
        if (volumeSlider) volumeSlider.SetValueWithoutNotify(v);
        if (sensitivitySlider) sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);

        // tunggu bank FMOD siap, baru ambil bus
        yield return new WaitUntil(() => FMODUnity.RuntimeManager.HaveAllBanksLoaded);
        master = FMODUnity.RuntimeManager.GetBus("bus:/");
        master.setPaused(false);
        master.setVolume(v);
        busReady = true;
    }

    void OnEnable()  { GameSettings.SettingsReset += RefreshSettingsUI; }
    void OnDisable() { GameSettings.SettingsReset -= RefreshSettingsUI; }

    void RefreshSettingsUI()
    {
        float v = GameSettings.MasterVolume;
        if (volumeSlider) volumeSlider.SetValueWithoutNotify(v);
        if (sensitivitySlider) sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        if (busReady) master.setVolume(v);
    }

    public void OpenSettings()
    {
        ClearSelection();
        Show(mainPanel, false);
        Show(settingsPanel, true);
    }

    public void CloseSettings()
    {
        ClearSelection();
        Show(settingsPanel, false);
        Show(mainPanel, true);
    }

    public void SetVolume(float v)          // Slider volume → On Value Changed (Dynamic float)
    {
        GameSettings.SetMasterVolume(v);
        if (busReady) master.setVolume(v);
    }

    public void SetSensitivity(float v)     // Slider sensitivitas → On Value Changed (Dynamic float)
    {
        GameSettings.SetMouseSensitivity(v);
    }

    static void Show(CanvasGroup g, bool on)
    {
        if (!g) return;
        g.alpha = on ? 1f : 0f;
        g.interactable = on;
        g.blocksRaycasts = on;
    }

    static void ClearSelection()
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }
}