using System.Collections;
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

    [Header("Tempurature Settings")]
    public float tempTimer;
    private bool hotTemp;
    private bool coldTemp;

    private ViolationTracker violationTracker;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        violationTracker = FindAnyObjectByType<ViolationTracker>();
        StartCoroutine(StartTimerClock());
        //lostScreen.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (!stopTimer && Keyboard.current.shiftKey.wasPressedThisFrame)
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

    public void RestartSleepTimer()
    {
        energyTimer = maxTime;

        if (vignette == null) return;

        startIntensity = vignette.intensity.value;
        elapsedTime = 0f;
        isFadingOut = true;
        isFadingIn = false;
    }

    public void TriggerVignette()
    {
        if (vignette == null) return;

        startIntensity = vignette.intensity.value;
        elapsedTime = 0f;
        isFadingIn = true;
        isFadingOut = false;
    }
}
