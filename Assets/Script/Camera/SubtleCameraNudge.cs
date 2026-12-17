using UnityEngine;
using UnityEngine.Playables;

// Remove the previous visual offset before PlayerController smooths the next mouse input.
// LateUpdate overlays the cue on the current pose, never on a stored player heading.
[DefaultExecutionOrder(-500)]
[DisallowMultipleComponent]
public sealed class SubtleCameraNudge : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private GameObject target;
    [SerializeField] private bool useRendererCenter = true;
    [SerializeField] private Vector3 worldOffset;
    [Header("Cue")]
    [SerializeField, Range(0f, 15f)] private float maxDegrees = 5f;
    [SerializeField, Range(0f, 1f)] private float intensity = 1f;
    [SerializeField, Min(0f)] private float delay;
    [SerializeField, Min(0.01f)] private float easeIn = 0.4f;
    [SerializeField, Min(0.01f)] private float easeOut = 0.6f;
    [Header("Timeline")]
    [Tooltip("When assigned, only overlay this cue while this director is playing.")]
    [SerializeField] private PlayableDirector duringTimeline;

    private Transform view;
    private Quaternion basePose, appliedPose, peak;
    private float start;
    private bool running, sampled, applied;

    // UnityEvent entry point. Ignore repeated requests until the return is complete.
    public void PlayNudge()
    {
        if (running || !isActiveAndEnabled || !player || !player.playerCamera || !target) return;
        view = player.playerCamera.transform;
        start = Time.time + delay;
        running = true;
        sampled = false;
    }

    public void CancelNudge()
    {
        Restore();
        running = false;
    }

    private void Update() => Restore();
    private void OnDisable() => CancelNudge();

    private void Restore()
    {
        // Respect external camera cuts and animation writes.
        if (applied && view && view.localRotation == appliedPose)
            view.localRotation = basePose;
        applied = false;
    }

    private Vector3 AimPoint()
    {
        if (!useRendererCenter) return target.transform.position + worldOffset;
        Bounds bounds = default;
        bool found = false;
        foreach (var part in target.GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled || !(part is MeshRenderer || part is SkinnedMeshRenderer)) continue;
            if (found) bounds.Encapsulate(part.bounds);
            else bounds = part.bounds;
            found = true;
        }
        return (found ? bounds.center : target.transform.position) + worldOffset;
    }

    private void LateUpdate()
    {
        if (!running) return;
        float t = Time.time - start;
        if (t < 0f) return;
        bool allowed = duringTimeline ? duringTimeline.state == PlayState.Playing
                                      : player && player.isActiveAndEnabled;
        float rise = Mathf.Max(0.01f, easeIn);
        float fall = Mathf.Max(0.01f, easeOut);
        if (!allowed || !view || !target || t >= rise + fall)
        {
            CancelNudge();
            return;
        }
        if (!sampled)
        {
            // Sample only once, so the player can look away freely.
            Vector3 local = view.InverseTransformDirection(AimPoint() - view.position);
            if (local.sqrMagnitude < 0.000001f) { CancelNudge(); return; }
            peak = Quaternion.RotateTowards(Quaternion.identity,
                Quaternion.FromToRotation(Vector3.forward, local.normalized), maxDegrees * intensity);
            sampled = true;
        }
        float phase = t < rise ? t / rise : 1f - (t - rise) / fall;
        basePose = view.localRotation;
        appliedPose = basePose * Quaternion.Slerp(Quaternion.identity, peak, Mathf.SmoothStep(0f, 1f, phase));
        view.localRotation = appliedPose;
        applied = true;
    }
}
