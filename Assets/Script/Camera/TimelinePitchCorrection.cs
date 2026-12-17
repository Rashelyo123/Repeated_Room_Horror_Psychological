using UnityEngine;
using UnityEngine.Playables;

// The Timeline owns the player body. Level only the local camera pitch.
[RequireComponent(typeof(PlayableDirector))]
[DisallowMultipleComponent]
public sealed class TimelinePitchCorrection : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField, Range(-75f, 75f)] private float targetPitch = 0f;
    [SerializeField, Min(0.01f)] private float duration = 0.5f;

    private PlayableDirector director;
    private float initialPitch;
    private bool correcting;

    private void OnEnable()
    {
        director = GetComponent<PlayableDirector>();
        director.played += Begin;
        director.stopped += End;
    }

    private void OnDisable()
    {
        if (director)
        {
            director.played -= Begin;
            director.stopped -= End;
        }
        correcting = false;
    }

    private void Begin(PlayableDirector source)
    {
        if (!player || !player.playerCamera || source.time >= duration) return;
        initialPitch = Mathf.DeltaAngle(0f, player.playerCamera.transform.localEulerAngles.x);
        correcting = true;
    }

    private void End(PlayableDirector source) => correcting = false;

    private void LateUpdate()
    {
        if (!correcting || !player || !player.playerCamera) return;
        float t = Mathf.Clamp01((float)director.time / Mathf.Max(0.01f, duration));
        float pitch = Mathf.SmoothStep(initialPitch, targetPitch, t);
        player.playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        if (t < 1f) return;

        // Sync the mouse targets once, preserving the heading chosen by the Timeline.
        float yaw = player.transform.eulerAngles.y;
        player.SetViewDirection(Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward);
        correcting = false;
    }
}
