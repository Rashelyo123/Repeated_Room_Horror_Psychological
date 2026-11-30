using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Nama file/class tetap "BrightnessOverlay" supaya GameSettings tidak perlu menyesuaikan nama.
public class BrightnessOverlay : MonoBehaviour
{
    const float Target = 3f;        // target Post Exposure (EV) saat volume berbobot penuh
    const float MaxWeight = 0.17f;  // bobot maksimum di ujung slider (efek kira-kira ±1 EV)

    static BrightnessOverlay instance;
    Volume volume;
    ColorAdjustments colorAdjustments;

    public static void Create()
    {
        if (instance) return;
        var go = new GameObject("BrightnessOverlay");
        DontDestroyOnLoad(go);
        go.AddComponent<BrightnessOverlay>();
    }

    void Awake()
    {
        if (instance && instance != this) { Destroy(gameObject); return; }
        instance = this;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        colorAdjustments = profile.Add<ColorAdjustments>(false);
        colorAdjustments.postExposure.overrideState = true;

        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 500f;
        volume.sharedProfile = profile;

        Apply(GameSettings.Brightness);
    }

    public static void Apply(float brightness)   // 0..1, 0.5 = normal (tanpa efek)
    {
        if (!instance || !instance.volume) return;
        float s = (brightness - 0.5f) * 2f;      // -1..1
        instance.colorAdjustments.postExposure.value = s < 0f ? -Target : Target;
        instance.volume.weight = Mathf.Abs(s) * MaxWeight;
    }
}