using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using FMODUnity;

public class BloodCreature : MonoBehaviour
{
    [SerializeField] private GameObject[] bloodLinePrefab;

    [Header("FMOD (opsional)")]
    [SerializeField] private FMODUnity.EventReference bloodSound;
    [SerializeField] private LockedDoorHandle lockedDoorHandle;

    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayableDirector timeLineBloodReaction;
    [SerializeField] private DialogData dialogData;

    [SerializeField] private EventReference SwitchOn;
    [SerializeField] private HeadBobController headBobController;

    public void ShowBloodLine()
    {
        StartCoroutine(ScenarioCoroutine());
    }
    public void PlaySwitchOnSound()
    {
        RuntimeManager.PlayOneShotAttached(SwitchOn, gameObject);
    }
    private IEnumerator ScenarioCoroutine()
    {
        for (int i = 0; i < bloodLinePrefab.Length; i++)
        {
            bloodLinePrefab[i].SetActive(true);
            FMODUnity.RuntimeManager.PlayOneShotAttached(bloodSound, gameObject);
            yield return new WaitForSeconds(0.5f);
        }

        lockedDoorHandle.Unlock();
    }

    [Header("Blood trail look (Timeline disabled)")]
    [SerializeField, Min(0.1f)] private float turnSeconds = 0.7f;
    [SerializeField, Min(10f)] private float maxSpeed = 100f;
    [SerializeField, Min(0f)] private float holdSeconds = 1.5f;
    [SerializeField, Min(0.05f)] private float mouseOverride = 0.8f;

    private bool reacting, looking;
    private float elapsed, duration;
    private int trailIndex;
    private Vector2 mouseMotion;
    private Quaternion initialView;
    private Vector3 approach;

    public void StartBloodReaction()
    {
        if (reacting) return;
        reacting = true;
        if (timeLineBloodReaction && timeLineBloodReaction.isActiveAndEnabled)
        {
            StartBloodReactionTimeline();
            return;
        }

        // Dialog and voice continue independently, even if the player looks away.
        DialogManager.TriggerDialog(dialogData);
        if (!playerController || !playerController.playerCamera) return;
        initialView = playerController.playerCamera.transform.rotation;
        approach = playerController.transform.forward;
        looking = true;
    }

    // Never pull the player back towards a footprint they have walked over.
    private bool TryDirection(Vector3 eye, out Vector3 direction)
    {
        direction = Vector3.zero;
        for (int i = trailIndex; i < bloodLinePrefab.Length; i++)
        {
            GameObject mark = bloodLinePrefab[i];
            if (!mark || !mark.activeInHierarchy) continue;
            Vector3 delta = mark.transform.position - eye;
            Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (flat.sqrMagnitude < 0.64f || Vector3.Dot(flat.normalized, approach) < -0.15f) continue;
            if (Physics.Raycast(eye, delta.normalized, out RaycastHit hit, delta.magnitude - 0.1f,
                ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(mark.transform)
                && !hit.collider.transform.IsChildOf(playerController.transform)) continue;
            trailIndex = i;
            direction = delta;
            return true;
        }
        return false;
    }

    private void LateUpdate()
    {
        if (!looking || Time.timeScale == 0f) return;
        float dt = Time.deltaTime;
        mouseMotion = mouseMotion * Mathf.Exp(-dt / 0.15f) +
            new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        if (!playerController || !playerController.isActiveAndEnabled || !playerController.playerCamera ||
            mouseMotion.sqrMagnitude >= mouseOverride * mouseOverride)
        {
            looking = false;
            return;
        }

        Transform view = playerController.playerCamera.transform;
        elapsed += dt;
        if (TryDirection(view.position, out Vector3 direction))
        {
            Quaternion goal = Quaternion.LookRotation(direction);
            if (duration == 0f)
            {
                duration = Mathf.Max(turnSeconds, 1.5f * Quaternion.Angle(initialView, goal) / maxSpeed);
                elapsed = 0f;
            }
            float k = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            Quaternion desired = Quaternion.Slerp(initialView, goal, k);
            Quaternion next = Quaternion.RotateTowards(view.rotation, desired, maxSpeed * dt);
            playerController.SetViewDirection(next * Vector3.forward);
        }
        // A short wait for the next footprint is allowed, but never refocus later.
        if (elapsed >= (duration > 0f ? duration + holdSeconds : 1f)) looking = false;
    }

    public void StartBloodReactionTimeline()
    {
        StartCoroutine(BloodReactionRoutine());
    }

    private IEnumerator BloodReactionRoutine()
    {
        playerController.enabled = false;
        headBobController.enabled = false;

        yield return new WaitForSeconds(0.5f);

        timeLineBloodReaction.stopped += OnTimelineFinished;
        timeLineBloodReaction.Play();

        DialogManager.TriggerDialog(dialogData);
    }

    private void OnTimelineFinished(PlayableDirector director)
    {
        timeLineBloodReaction.stopped -= OnTimelineFinished; // unsubscribe, penting!
        playerController.enabled = true;
        headBobController.enabled = true;
    }
}