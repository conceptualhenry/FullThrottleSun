using System.Collections;
using FullThrottleSun.Vehicle.Phone;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class TimerManager : MonoBehaviour
{
    public Volume volume;
    public Vignette vignette;
    private float elapsedTime = 0f;
    private bool isFadingIn = false;
    private bool isFadingOut = false;
    private float startIntensity = 0f;

    //public TextMeshProUGUI reasonText;
    //public GameObject lostScreen;

    [Header("Vignette Effect Settings")]
    [Tooltip("Duration of Fading In/Out Effect")]
    [SerializeField] private float duration;
    [Tooltip("Intensity of Effect")]
    [SerializeField] private float maxIntensity;

    [Header("Sleep Settings")]
    public float energyTimer;
    public float maxTime;
    private bool stopTimer = false;

    [Header("Tutorial gate")]
    [Tooltip("Sleep / black vignette stays off until the phone tutorial is finished.")]
    [SerializeField] bool waitForTutorial = true;
    [Tooltip("Extra delay after tutorial before sleep drain starts (matches random-event delay).")]
    [SerializeField] float postTutorialDelay = 20f;

    [Header("Tempurature Settings")]
    public float tempTimer;
    private bool hotTemp;
    private bool coldTemp;

    private ViolationTracker violationTracker;
    PhoneOS phone;
    bool sleepStarted;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        violationTracker = FindAnyObjectByType<ViolationTracker>();
        phone = FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
        ClearVignette();
        StartCoroutine(StartTimerClock());
        //lostScreen.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (!sleepStarted)
            return;

        if (!stopTimer && Keyboard.current != null && Keyboard.current.shiftKey.wasPressedThisFrame)
        {
            RestartSleepTimer();
        }

        if(isFadingIn && vignette != null)
        {
            elapsedTime += Time.deltaTime;
            float fadeComplete = elapsedTime / duration;

            vignette.intensity.value = Mathf.Lerp(startIntensity, maxIntensity, fadeComplete);

            if(fadeComplete >= 1f)
            {
                isFadingIn = false;
            }
        }
        else if(isFadingOut && vignette != null)
        {
            elapsedTime += Time.deltaTime;
            float fadeComplete = elapsedTime / duration;

            vignette.intensity.value = Mathf.Lerp(startIntensity, 0f, fadeComplete);

            if (fadeComplete >= 1f)
            {
                isFadingOut = false;
            }
        }
        
    }

    private void Awake()
    {
        volume = GetComponent<Volume>();
        if(!volume.profile.TryGet(out vignette))
        {
            Debug.Log("Not found");
        }
    }

    IEnumerator StartTimerClock()
    {
        // Hold full energy and no vignette until tutorial (+ delay) is done.
        while (waitForTutorial && !TutorialReady())
        {
            energyTimer = maxTime;
            ClearVignette();
            yield return null;
        }

        if (waitForTutorial && postTutorialDelay > 0f)
        {
            float wait = postTutorialDelay;
            while (wait > 0f)
            {
                wait -= Time.deltaTime;
                energyTimer = maxTime;
                ClearVignette();
                yield return null;
            }
        }

        sleepStarted = true;
        energyTimer = maxTime;
        ClearVignette();

        while (stopTimer == false)
        {
            energyTimer -= Time.deltaTime;
            energyTimer = Mathf.Max(0, energyTimer);

            if(energyTimer < (maxTime / 2f))
            {
                TriggerVignette();
            }

            if (energyTimer <= 0)
            {
                stopTimer = true;
                //lostScreen.SetActive(true);
                //violationTracker.currentViolations++;
                if (violationTracker != null)
                    violationTracker.AddViolations(1, this);
                //reasonText.text = "Falling asleep at the wheel";
                yield break;
            }

            if (stopTimer == false)
            {
                //energySlider.value = energyTimer;
            }

            yield return null;
        }
    }

    bool TutorialReady()
    {
        if (phone == null)
            phone = FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
        // No phone in scene → don't block forever.
        return phone == null || phone.TutorialFinished || phone.SkipTutorial;
    }

    void ClearVignette()
    {
        isFadingIn = false;
        isFadingOut = false;
        if (vignette != null)
            vignette.intensity.value = 0f;
    }

    public void RestartSleepTimer()
    {
        if (!sleepStarted)
            return;

        energyTimer = maxTime;

        if (vignette == null) return;

        startIntensity = vignette.intensity.value;
        elapsedTime = 0f;
        isFadingOut = true;
        isFadingIn = false;
    }

    public void TriggerVignette()
    {
        if (!sleepStarted || vignette == null) return;

        startIntensity = vignette.intensity.value;
        elapsedTime = 0f;
        isFadingIn = true;
        isFadingOut = false;
    }
}
