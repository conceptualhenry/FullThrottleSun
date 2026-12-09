using System;
using FullThrottleSun.Vehicle.Phone;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Random-ish car events. Phone event drives <see cref="PhoneOS"/> incoming calls.
/// Answer / decline while held: A/Primary and B/Secondary via PhoneHandInteract;
/// keyboard Q/E also work as a flat-screen fallback.
/// </summary>
public class EventManager : MonoBehaviour
{
    [SerializeField] PhoneOS phone;
    [SerializeField] float autoDeclineSeconds = 10f;
    [SerializeField] float answeredCooldownSeconds = 25f;
    [SerializeField] float declinedCooldownSeconds = 8f;
    [SerializeField] string[] callers = { "Mom", "Dispatch", "Alex", "Unknown" };

    public MeshRenderer carMDoorMesh;
    public int elementIndex = 3;

    Action[] actions;
    int callerIndex;
    float ringStartedAt = -1f;
    float nextPhoneAvailableAt;
    PhoneMode lastMode = PhoneMode.Ready;

    /// <summary>True while PhoneOS is showing an incoming ring.</summary>
    public bool IsPhoneRinging => phone != null && phone.Mode == PhoneMode.IncomingCall;

    void Start()
    {
        ResolvePhone();
        actions = new Action[] { () => { TriggerPhoneEvent(); }, Glove, Window };
    }

    void Update()
    {
        ResolvePhone();
        if (phone == null)
            return;

        // Track call end → cooldown (so we don't spam rings).
        if (lastMode == PhoneMode.IncomingCall || lastMode == PhoneMode.InCall)
        {
            if (phone.Mode == PhoneMode.Ready)
            {
                float cd = lastMode == PhoneMode.InCall ? answeredCooldownSeconds : declinedCooldownSeconds;
                nextPhoneAvailableAt = Time.time + cd;
                ringStartedAt = -1f;
            }
        }

        if (phone.Mode == PhoneMode.IncomingCall)
        {
            if (ringStartedAt < 0f)
                ringStartedAt = Time.time;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.qKey.wasPressedThisFrame)
                    phone.AnswerCall();
                if (keyboard.eKey.wasPressedThisFrame)
                    phone.DeclineOrHangUp();
            }

            // Auto decline after 10 seconds (original note).
            if (autoDeclineSeconds > 0f && Time.time - ringStartedAt >= autoDeclineSeconds)
                phone.DeclineOrHangUp();
        }

        lastMode = phone.Mode;

        // Random event pump stays off until you re-enable it:
        // int rand = UnityEngine.Random.Range(0, actions.Length);
        // actions[rand]?.Invoke();
    }

    /// <summary>External entry used by tutorial / other systems to start a phone ring.</summary>
    public bool TriggerPhoneEvent()
    {
        ResolvePhone();
        if (phone == null)
            return false;
        if (phone.Mode == PhoneMode.Tutorial || phone.Mode == PhoneMode.InCall || phone.Mode == PhoneMode.IncomingCall)
            return false;
        if (Time.time < nextPhoneAvailableAt)
            return false;

        string caller = callers != null && callers.Length > 0
            ? callers[callerIndex++ % callers.Length]
            : "Unknown Caller";

        Debug.Log("Phone Ringing: " + caller, this);
        phone.BeginIncomingCall(caller);
        ringStartedAt = Time.time;
        lastMode = PhoneMode.IncomingCall;
        return true;
    }

    // Kept so the original actions[] array still compiles / can be re-enabled.
    void Phone() => TriggerPhoneEvent();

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
