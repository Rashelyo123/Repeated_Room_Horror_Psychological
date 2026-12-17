using UnityEngine;

// One-shot cue for the broken family picture. No return rotation.
public sealed class PhotoLook : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private GameObject target;
    [SerializeField, Min(0.1f)] private float turnSeconds = 0.35f;
    [SerializeField, Min(30f)] private float maxSpeed = 210f;
    [SerializeField, Min(0f)] private float holdSeconds = 0.8f;
    [SerializeField, Min(0f)] private float clearSeconds = 0.12f;
    [SerializeField, Min(1f)] private float range = 8f;

    [SerializeField, Min(0.05f)] private float obstructionGrace = 0.25f;
    [SerializeField, Min(0.05f)] private float mouseOverride = 0.65f;
    private float blockedTime;
    private Vector2 mouseMotion;

    // Sum recent mouse deltas so a deliberate slow turn also releases control.
    private bool WantsControl(Vector2 delta, float dt)
    {
        mouseMotion = mouseMotion * Mathf.Exp(-dt / 0.15f) + delta;
        return mouseMotion.sqrMagnitude >= mouseOverride * mouseOverride;
    }

    private enum Phase { Idle, Waiting, Turning, Holding, Finished }
    private Phase phase;
    private float clearTime, elapsed, duration;
    private Quaternion start;
    private Renderer photo;
    private readonly RaycastHit[] hits = new RaycastHit[24];

    public void Arm()
    {
        if (phase != Phase.Idle || !target || !player) return;
        photo = target.GetComponent<Renderer>();
        phase = Phase.Waiting;
    }

    private bool Clear(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        if (delta.sqrMagnitude > range * range || delta.sqrMagnitude < 0.01f) return false;
        int count = Physics.RaycastNonAlloc(from, delta.normalized, hits, delta.magnitude,
            ~0, QueryTriggerInteraction.Ignore);
        if (count == hits.Length) return false;
        for (int i = 0; i < count; i++)
        {
            Transform item = hits[i].collider.transform;
            if (!item.IsChildOf(target.transform) && !item.IsChildOf(player.transform)) return false;
        }
        return true;
    }

    private void LateUpdate()
    {
        if (phase == Phase.Idle || phase == Phase.Finished || Time.timeScale == 0f) return;
        bool waiting = phase == Phase.Waiting;
        if (!player || !player.isActiveAndEnabled || !player.playerCamera || !target ||
            !target.activeInHierarchy || !photo || !photo.enabled)
        {
            clearTime = 0f;
            if (!waiting) phase = Phase.Finished;
            return;
        }

        Transform view = player.playerCamera.transform;
        Vector3 point = photo.bounds.center;
        Vector2 mouse = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        if (WantsControl(mouse, Time.deltaTime))
        {
            clearTime = 0f;
            if (!waiting) phase = Phase.Finished;
            return;
        }

        // Pause while occluded. If the player rounds a longer corner before
        // reaching the photo, reacquire from the current view, never through walls.
        if (!Clear(view.position, point))
        {
            clearTime = 0f;
            if (!waiting && (blockedTime += Time.deltaTime) >= obstructionGrace)
                phase = phase == Phase.Turning ? Phase.Waiting : Phase.Finished;
            return;
        }
        blockedTime = 0f;

        Quaternion goal = Quaternion.LookRotation(point - view.position, Vector3.up);
        if (waiting)
        {
            clearTime += Time.deltaTime;
            if (clearTime < clearSeconds) return;
            start = view.rotation;
            duration = Mathf.Max(turnSeconds, 1.5f * Quaternion.Angle(start, goal) / maxSpeed);
            elapsed = 0f;
            phase = Phase.Turning;
        }

        elapsed += Time.deltaTime;
        if (phase == Phase.Turning)
        {
            float k = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            player.SetViewDirection(Quaternion.Slerp(start, goal, k) * Vector3.forward);
            if (elapsed >= duration) { phase = Phase.Holding; elapsed = 0f; }
        }
        else
        {
            player.SetViewDirection(goal * Vector3.forward);
            if (elapsed >= holdSeconds) phase = Phase.Finished;
        }
    }
}

