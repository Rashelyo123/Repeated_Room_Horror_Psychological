using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup pausePanel;
    public CanvasGroup settingsPanel;

    [Header("Settings")]
    public Slider volumeSlider;
    public Slider sensitivitySlider;

    [Header("Scene")]
    public string mainMenuScene = "MainMenu";   // harus ada di Build Settings

    [Header("Player")]
    public Behaviour[] disableWhilePaused;      // script gerak, mouse look, senter, interact

    [Header("Efek hitam-putih")]
    public Volume grayscaleVolume;
    public float fadeDuration = 0.25f;

    public static bool IsPaused { get; private set; }
    public static bool CanPause = true;         // set false saat ending, loading, dll.

    FMOD.Studio.Bus master;
    bool[] wasEnabled;
    bool resuming;
    Coroutine fadeRoutine;

    void Start()
    {
        IsPaused = false;
        resuming = false;
        Time.timeScale = 1f;

        master = FMODUnity.RuntimeManager.GetBus("bus:/");
        master.setPaused(false);

        float v = GameSettings.MasterVolume;
        if (volumeSlider) volumeSlider.SetValueWithoutNotify(v);
        master.setVolume(v);

        if (sensitivitySlider) sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);

        Show(pausePanel, false);
        Show(settingsPanel, false);
        if (grayscaleVolume) grayscaleVolume.weight = 0f;
    }
    
    void OnEnable()  { GameSettings.SettingsReset += RefreshSettingsUI; }
    void OnDisable() { GameSettings.SettingsReset -= RefreshSettingsUI; }

    void RefreshSettingsUI()
    {
        float v = GameSettings.MasterVolume;
        if (volumeSlider) volumeSlider.SetValueWithoutNotify(v);
        if (sensitivitySlider) sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        if (master.isValid()) master.setVolume(v);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (IsPaused || resuming) return;   // menu terbuka: Esc diabaikan
        if (CanPause) Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        ClearSelection();

        Time.timeScale = 0f;
        FadeVolume(1f);

        wasEnabled = new bool[disableWhilePaused.Length];
        for (int i = 0; i < disableWhilePaused.Length; i++)
        {
            if (!disableWhilePaused[i]) continue;
            wasEnabled[i] = disableWhilePaused[i].enabled;
            disableWhilePaused[i].enabled = false;
        }

        master.setPaused(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Show(pausePanel, true);
    }

    public void Resume()
    {
        if (!IsPaused || resuming) return;
        resuming = true;
        ClearSelection();

        Show(pausePanel, false);
        Show(settingsPanel, false);
        FadeVolume(0f);

        master.setPaused(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;

        StartCoroutine(ReenablePlayer());
    }

    IEnumerator ReenablePlayer()
    {
        // tunggu 2 frame supaya delta mouse akibat kursor dikunci terbuang
        yield return null;
        yield return null;

        for (int i = 0; i < disableWhilePaused.Length; i++)
            if (disableWhilePaused[i]) disableWhilePaused[i].enabled = wasEnabled[i];

        IsPaused = false;
        resuming = false;
    }

    public void Restart()
    {
        PrepareToLoad();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BackToMainMenu()
    {
        PrepareToLoad();
        SceneManager.LoadScene(mainMenuScene);
    }

    public void OpenSettings()
    {
        ClearSelection();
        Show(pausePanel, false);
        Show(settingsPanel, true);
    }

    public void CloseSettings()
    {
        ClearSelection();
        Show(settingsPanel, false);
        Show(pausePanel, true);
    }

    // ---------- Settings ----------

    public void SetVolume(float v)          // Slider volume → On Value Changed (Dynamic float)
    {
        master.setVolume(v);
        GameSettings.SetMasterVolume(v);
    }

    public void SetSensitivity(float v)     // Slider sensitivitas → On Value Changed (Dynamic float)
    {
        GameSettings.SetMouseSensitivity(v);
    }

    // ---------- Util ----------

    void PrepareToLoad()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        Time.timeScale = 1f;
        master.setPaused(false);
        IsPaused = false;
        resuming = false;
        if (grayscaleVolume) grayscaleVolume.weight = 0f;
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

    void FadeVolume(float target)
    {
        if (!grayscaleVolume) return;
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeVolumeRoutine(target));
    }

    IEnumerator FadeVolumeRoutine(float target)
    {
        float start = grayscaleVolume.weight;
        for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            grayscaleVolume.weight = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        grayscaleVolume.weight = target;
    }

    [ContextMenu("Reset Saved Settings")]
    void ResetSavedSettings()
    {
        GameSettings.ClearSaved();
        Debug.Log("[Settings] Saved settings cleared");
    }

    [ContextMenu("Log Volumes")]
    void LogVolumes()
    {
        foreach (var v in FindObjectsOfType<Volume>())
            Debug.Log($"{v.name} | priority={v.priority} | weight={v.weight} | global={v.isGlobal} | profile={(v.sharedProfile ? v.sharedProfile.name : "none")}", v);
    }
}