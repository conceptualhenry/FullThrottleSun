using System;
using FullThrottleSun.Controller;
using FullThrottleSun.Vehicle.Phone;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dorisline distraction events. Phone calls use the shared VR phone flow:
/// <see cref="PhoneOS.BeginIncomingCall"/>, then grab + B answer / A hang up
/// (<see cref="PhoneHandInteract"/>).
/// Debug: number keys 1–0 force-fire events (bypasses tutorial + cooldown).
/// Note: 1/2/3 are also gear keys — both will fire while testing.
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
    [SerializeField] bool runRandomEvents = true;
    [Tooltip("Seconds after the tutorial finishes before the first random event may fire.")]
    [SerializeField] float postTutorialDelay = 20f;
    [Tooltip("Seconds between later random events.")]
    [SerializeField] float randomEventInterval = 45f;
    float randomEventTimer;
    Action[] actions;
    bool tutorialUnlocked;

    [Header("Debug")]
    [Tooltip("1–0 force-trigger events for testing (skips tutorial gate + cooldown).")]
    [SerializeField] bool debugNumberKeys = true;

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
        TickDebugKeys();

        // Random distractions only after every tutorial slide is done, then wait
        // postTutorialDelay before the first one.
        ResolvePhone();
        if (!runRandomEvents || actions == null || actions.Length == 0)
            return;
        if (phone == null || !phone.TutorialFinished)
        {
            tutorialUnlocked = false;
            randomEventTimer = Mathf.Max(0.1f, postTutorialDelay);
            return;
        }
        if (!tutorialUnlocked)
        {
            tutorialUnlocked = true;
            randomEventTimer = Mathf.Max(0.1f, postTutorialDelay);
            return;
        }

        randomEventTimer -= Time.deltaTime;
        if (randomEventTimer > 0f)
            return;

        randomEventTimer = Mathf.Max(5f, randomEventInterval);
        int rand = UnityEngine.Random.Range(0, actions.Length);
        actions[rand]?.Invoke();
    }

    void TickDebugKeys()
    {
        if (!debugNumberKeys)
            return;
        if (SettingsMenu.IsOpen || KeyboardBindings.IsListening)
            return;

        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        // 1–0 → direct event calls for testing.
        if (kb.digit1Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 1");
        else if (kb.digit2Key.wasPressedThisFrame) ForceGlove();
        else if (kb.digit3Key.wasPressedThisFrame) ForceWindow();
        else if (kb.digit4Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 4");
        else if (kb.digit5Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 5");
        else if (kb.digit6Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 6");
        else if (kb.digit7Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 7");
        else if (kb.digit8Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 8");
        else if (kb.digit9Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 9");
        else if (kb.digit0Key.wasPressedThisFrame) ForcePhoneEvent("Test Call 0");
    }

    /// <summary>
    /// Starts an incoming call on the VR phone. Returns true if the call began.
    /// Gated by tutorial + cooldown (normal gameplay / random events).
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

        if (!phone.TutorialFinished
            || phone.Mode == PhoneMode.IncomingCall
            || phone.Mode == PhoneMode.InCall)
            return false;

        return BeginCall(defaultCaller, applyCooldown: true);
    }

    /// <summary>Debug / keyboard: force a call even mid-tutorial.</summary>
    public bool ForcePhoneEvent(string caller = null)
    {
        ResolvePhone();
        if (phone == null)
        {
            Debug.LogWarning("[EventManager] No PhoneOS found — cannot start call.", this);
            return false;
        }

        string who = string.IsNullOrEmpty(caller) ? defaultCaller : caller;
        phone.ForceIncomingCall(who);
        cooldownTimer = 0f;
        incomingSince = Time.time;
        bool ok = phone.Mode == PhoneMode.IncomingCall;
        Debug.Log("[EventManager] DEBUG ForcePhoneEvent → " + who + " ok=" + ok, this);
        return ok;
    }

    bool BeginCall(string caller, bool applyCooldown)
    {
        if (phone.Mode == PhoneMode.IncomingCall || phone.Mode == PhoneMode.InCall)
            return false;

        phone.BeginIncomingCall(caller);
        if (phone.Mode != PhoneMode.IncomingCall)
            return false;

        if (applyCooldown)
            cooldownTimer = cooldownDuration;
        incomingSince = Time.time;
        Debug.Log("[EventManager] Phone ringing — grab + B answer, A hang up. caller=" + caller, this);
        return true;
    }

    void ForceGlove()
    {
        Glove();
        Debug.Log("[EventManager] DEBUG ForceGlove", this);
    }

    void ForceWindow()
    {
        Window();
        Debug.Log("[EventManager] DEBUG ForceWindow", this);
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
        Debug.Log("Window event!");
    }

    void ResolvePhone()
    {
        if (phone != null)
            return;
        phone = FindAnyObjectByType<PhoneOS>();
    }
}
