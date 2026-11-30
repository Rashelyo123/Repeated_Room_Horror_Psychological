
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class CutsceneLightingLoop9 : MonoBehaviour
{
    [System.Serializable]
    public class EmissiveSetting
    {
        public string objectName;
        public Renderer targetRenderer;

        [Header("Emission Settings")]
        public Color emissionColor = Color.red;

        [Min(0)]
        public float emissionIntensity = 2f;
    }

    [Header("Light Settings")]
    public Transform lightsRoot;
    public Light[] excludeLights;

    public Color redColor = new Color(0.9f, 0.05f, 0.03f);
    public float toRedDuration = 1.5f;

    [Header("Emissive Objects")]
    public List<EmissiveSetting> emissiveObjects =
        new List<EmissiveSetting>();

    [Header("Flickering")]
    public float flickerDuration = 0.7f;
    public float flickerInterval = 0.06f;

    [Header("Blackout")]
    public Color blackoutAmbientColor = Color.black;
    public Color blackoutFogColor = Color.black;

    [Header("Restore")]
    public float restoreDuration = 2.5f;

    [Header("Post Processing")]
    public Volume redVolume;

    private class LightState
    {
        public Light light;
        public Color color;
        public float intensity;
    }

    private class EmissionState
    {
        public Renderer renderer;
        public int materialIndex;
        public Color originalColor;
    }

    private readonly List<LightState> lights =
        new List<LightState>();

    private readonly List<EmissionState> emissions =
        new List<EmissionState>();

    private Color originalAmbientColor;
    private Color originalFogColor;

    private Coroutine currentCoroutine;

    private const string EmissionColor = "_EmissionColor";

    // =========================
    // INITIALIZATION
    // =========================

    private void Awake()
    {
        originalAmbientColor = RenderSettings.ambientLight;
        originalFogColor = RenderSettings.fogColor;

        CollectLights();
        CollectEmissions();
    }

    // =========================
    // COLLECT LIGHTS
    // =========================

    private void CollectLights()
    {
        Light[] foundLights;

        if (lightsRoot != null)
        {
            foundLights =
                lightsRoot.GetComponentsInChildren<Light>(true);
        }
        else
        {
            foundLights = FindObjectsOfType<Light>();
        }

        foreach (Light light in foundLights)
        {
            if (light == null || !light.enabled)
                continue;

            if (excludeLights != null &&
                System.Array.Exists(excludeLights, x => x == light))
                continue;

            lights.Add(new LightState
            {
                light = light,
                color = light.color,
                intensity = light.intensity
            });
        }
    }

    // =========================
    // COLLECT EMISSION
    // =========================

    private void CollectEmissions()
    {
        foreach (var setting in emissiveObjects)
        {
            if (setting.targetRenderer == null)
                continue;

            Material[] materials =
                setting.targetRenderer.materials;

            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];

                if (mat == null ||
                    !mat.HasProperty(EmissionColor))
                    continue;

                Color original = mat.GetColor(EmissionColor);

                emissions.Add(new EmissionState
                {
                    renderer = setting.targetRenderer,
                    materialIndex = i,
                    originalColor = original
                });
            }
        }
    }

    // =========================
    // PUBLIC FUNCTIONS
    // =========================

    public void BeginRed()
    {
        StopCurrent();

        ApplyConfiguredEmission();

        currentCoroutine = StartCoroutine(FadeRed());
    }

    public void Blackout()
    {
        StopCurrent();

        currentCoroutine = StartCoroutine(FlickerOff());
    }

    public void Restore()
    {
        StopCurrent();

        currentCoroutine = StartCoroutine(FadeRestore());
    }

    private void StopCurrent()
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            currentCoroutine = null;
        }
    }

    // =========================
    // EMISSION SETTINGS
    // =========================

    private void ApplyConfiguredEmission()
    {
        foreach (var setting in emissiveObjects)
        {
            if (setting.targetRenderer == null)
                continue;

            Material[] materials =
                setting.targetRenderer.materials;

            foreach (Material mat in materials)
            {
                if (mat == null ||
                    !mat.HasProperty(EmissionColor))
                    continue;

                mat.EnableKeyword("_EMISSION");

                mat.SetColor(
                    EmissionColor,
                    setting.emissionColor *
                    setting.emissionIntensity
                );
            }
        }
    }

    private void SetEmissionEnabled(bool enabled)
    {
        foreach (var state in emissions)
        {
            if (state.renderer == null)
                continue;

            Material[] materials = state.renderer.materials;

            if (state.materialIndex >= materials.Length)
                continue;

            Material mat = materials[state.materialIndex];

            if (mat == null)
                continue;

            if (enabled)
            {
                mat.EnableKeyword("_EMISSION");

                foreach (var setting in emissiveObjects)
                {
                    if (setting.targetRenderer == state.renderer)
                    {
                        mat.SetColor(
                            EmissionColor,
                            setting.emissionColor *
                            setting.emissionIntensity
                        );

                        break;
                    }
                }
            }
            else
            {
                mat.SetColor(EmissionColor, Color.black);
            }
        }
    }

    private void RestoreEmission()
    {
        foreach (var state in emissions)
        {
            if (state.renderer == null)
                continue;

            Material[] materials = state.renderer.materials;

            if (state.materialIndex >= materials.Length)
                continue;

            Material mat = materials[state.materialIndex];

            if (mat == null)
                continue;

            mat.SetColor(
                EmissionColor,
                state.originalColor
            );
        }
    }

    // =========================
    // RED LIGHT TRANSITION
    // =========================

    private IEnumerator FadeRed()
    {
        float elapsed = 0f;

        Color[] startColors = new Color[lights.Count];
        float[] startIntensities = new float[lights.Count];

        for (int i = 0; i < lights.Count; i++)
        {
            if (lights[i].light == null)
                continue;

            startColors[i] = lights[i].light.color;
            startIntensities[i] = lights[i].light.intensity;
        }

        float startVolume =
            redVolume != null ? redVolume.weight : 0f;

        while (elapsed < toRedDuration)
        {
            elapsed += Time.deltaTime;

            float t = toRedDuration > 0f
                ? Mathf.Clamp01(elapsed / toRedDuration)
                : 1f;

            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i].light == null)
                    continue;

                lights[i].light.color =
                    Color.Lerp(startColors[i], redColor, t);

                lights[i].light.intensity =
                    Mathf.Lerp(
                        startIntensities[i],
                        lights[i].intensity,
                        t
                    );
            }

            if (redVolume != null)
            {
                redVolume.weight =
                    Mathf.Lerp(startVolume, 1f, t);
            }

            yield return null;
        }

        currentCoroutine = null;
    }

    // =========================
    // FLICKERING / BLACKOUT
    // =========================

    private IEnumerator FlickerOff()
    {
        float elapsed = 0f;

        while (elapsed < flickerDuration)
        {
            bool lightOn = Random.value > 0.5f;

            foreach (var state in lights)
            {
                if (state.light != null)
                {
                    state.light.intensity =
                        lightOn ? state.intensity : 0f;
                }
            }

            // Emission mengikuti kondisi lampu
            SetEmissionEnabled(lightOn);

            yield return new WaitForSeconds(
                Mathf.Max(0.01f, flickerInterval)
            );

            elapsed += Mathf.Max(0.01f, flickerInterval);
        }

        // Final blackout: semua lampu mati
        foreach (var state in lights)
        {
            if (state.light != null)
                state.light.intensity = 0f;
        }

        // Semua Emission mati
        SetEmissionEnabled(false);

        // Ubah Ambient Color
        RenderSettings.ambientLight =
            blackoutAmbientColor;

        // Ubah Fog Color
        RenderSettings.fogColor =
            blackoutFogColor;

        // Matikan efek red volume
        if (redVolume != null)
            redVolume.weight = 0f;

        currentCoroutine = null;
    }

    // =========================
    // RESTORE
    // =========================

    private IEnumerator FadeRestore()
    {
        float elapsed = 0f;

        Color[] startColors = new Color[lights.Count];
        float[] startIntensities = new float[lights.Count];

        for (int i = 0; i < lights.Count; i++)
        {
            if (lights[i].light == null)
                continue;

            startColors[i] = lights[i].light.color;
            startIntensities[i] = lights[i].light.intensity;
        }

        Color startAmbient = RenderSettings.ambientLight;
        Color startFog = RenderSettings.fogColor;

        float startVolume =
            redVolume != null ? redVolume.weight : 0f;

        // Kembalikan Emission
        RestoreEmission();

        while (elapsed < restoreDuration)
        {
            elapsed += Time.deltaTime;

            float t = restoreDuration > 0f
                ? Mathf.Clamp01(elapsed / restoreDuration)
                : 1f;

            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i].light == null)
                    continue;

                lights[i].light.color =
                    Color.Lerp(
                        startColors[i],
                        lights[i].color,
                        t
                    );

                lights[i].light.intensity =
                    Mathf.Lerp(
                        startIntensities[i],
                        lights[i].intensity,
                        t
                    );
            }

            // Restore Ambient Color
            RenderSettings.ambientLight =
                Color.Lerp(
                    startAmbient,
                    originalAmbientColor,
                    t
                );

            // Restore Fog Color
            RenderSettings.fogColor =
                Color.Lerp(
                    startFog,
                    originalFogColor,
                    t
                );

            // Restore Volume
            if (redVolume != null)
            {
                redVolume.weight =
                    Mathf.Lerp(startVolume, 0f, t);
            }

            yield return null;
        }

        currentCoroutine = null;
    }
}
