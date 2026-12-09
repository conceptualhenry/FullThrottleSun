using System;
using FullThrottleSun.Vehicle.Phone;
using UnityEngine;

/// <summary>
/// Dorisline distraction events. Phone calls use the shared VR phone flow:
/// <see cref="PhoneOS.BeginIncomingCall"/>, then grab + A answer / B decline
/// (<see cref="PhoneHandInteract"/>). Keyboard Q/E test hooks are removed.
/// </summary>
public class EventManager : MonoBehaviour
{
    [Header("Cooldown")]
    public float cooldownDuration = 5f;
    float cooldownTimer;

    [Header("Phone")]
    [SerializeField] PhoneOS phone;
    [SerializeField] string defaultCaller = "Unknown Caller";
    [Tooltip("Auto-decline unanswered incoming calls after this many seconds (0 = never).")]
    [SerializeField] float unansweredHangUpSeconds = 10f;

    [Header("Legacy refs")]
    public MeshRenderer carMDoorMesh;
    public int elementIndex = 3;

    [Header("Random events (optional)")]
    [SerializeField] bool runRandomEvents;
    [SerializeField] float randomEventInterval = 20f;
    float randomEventTimer;
    Action[] actions;

    float incomingSince = -1f;

    void Start()
    {
        ResolvePhone();
        actions = new Action[] { TryRandomPhone, Glove, Window };
        randomEventTimer = randomEventInterval;
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        TickIncomingTimeout();

        if (!runRandomEvents || actions == null || actions.Length == 0)
            return;

        randomEventTimer -= Time.deltaTime;
        if (randomEventTimer > 0f)
            return;

        randomEventTimer = Mathf.Max(5f, randomEventInterval);
        int rand = UnityEngine.Random.Range(0, actions.Length);
        actions[rand]?.Invoke();
    }

    /// <summary>
    /// Starts an incoming call on the VR phone. Returns true if the call began.
    /// Answer / decline is handled by <see cref="PhoneHandInteract"/> (grab + A / B).
    /// </summary>
    public bool TriggerPhoneEvent()
    {
        ResolvePhone();
        if (phone == null)
        {
            Debug.LogWarning("[EventManager] No PhoneOS found — cannot start call.", this);
            return false;
        }

        if (cooldownTimer > 0f)
            return false;

        if (phone.Mode == PhoneMode.Tutorial
            || phone.Mode == PhoneMode.IncomingCall
            || phone.Mode == PhoneMode.InCall)
            return false;

        phone.BeginIncomingCall(defaultCaller);
        cooldownTimer = cooldownDuration;
        incomingSince = Time.time;
        Debug.Log("[EventManager] Phone ringing — grab + A answer, B decline.", this);
        return true;
    }

    void TryRandomPhone()
    {
        TriggerPhoneEvent();
    }

    void TickIncomingTimeout()
    {
        if (phone == null || unansweredHangUpSeconds <= 0f)
            return;
        if (phone.Mode != PhoneMode.IncomingCall)
        {
            incomingSince = -1f;
            return;
        }

        if (incomingSince < 0f)
            incomingSince = Time.time;

        if (Time.time - incomingSince < unansweredHangUpSeconds)
            return;

        phone.DeclineOrHangUp();
        incomingSince = -1f;
        Debug.Log("[EventManager] Incoming call auto-declined (timeout).", this);
    }

    void Glove()
    {
        Debug.Log("Glove Box Open!");
    }

    void Window()
    {
        // if the window stays down noise intensifies
        // Car door FL
    }

    void ResolvePhone()
    {
        if (phone != null)
            return;
        phone = FindAnyObjectByType<PhoneOS>();
    }
}
