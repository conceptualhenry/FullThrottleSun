using System.Collections;
using FullThrottleSun.Vehicle.Phone;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SleepTimer : MonoBehaviour
{
    public Slider energySlider;
    public float energyTimer = 10;
    public float maxTime = 10;
    private bool stopTimer = false;

    public TextMeshProUGUI reasonText;
    public GameObject lostScreen;

    [Header("Tutorial gate")]
    [SerializeField] bool waitForTutorial = true;
    [SerializeField] float postTutorialDelay = 20f;

    PhoneOS phone;
    bool sleepStarted;

    void Start()
    {
        phone = FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
        if (energySlider != null)
        {
            energySlider.maxValue = energyTimer;
            energySlider.value = energyTimer;
        }
        StartCoroutine(StartTimerClock());

        if (lostScreen)
            lostScreen.SetActive(false);
    }

    void Update()
    {
        if (!sleepStarted)
            return;
        var keyboard = Keyboard.current;
        if (!stopTimer && keyboard != null && keyboard.shiftKey.wasPressedThisFrame)
            RestartTimer();
    }

    IEnumerator StartTimerClock()
    {
        while (waitForTutorial && !TutorialReady())
        {
            energyTimer = maxTime;
            if (energySlider != null)
                energySlider.value = energyTimer;
            yield return null;
        }

        if (waitForTutorial && postTutorialDelay > 0f)
        {
            float wait = postTutorialDelay;
            while (wait > 0f)
            {
                wait -= Time.deltaTime;
                energyTimer = maxTime;
                if (energySlider != null)
                    energySlider.value = energyTimer;
                yield return null;
            }
        }

        sleepStarted = true;
        energyTimer = maxTime;
        if (energySlider != null)
            energySlider.value = energyTimer;

        while(stopTimer == false)
        {
            energyTimer -= Time.deltaTime;
            energyTimer = Mathf.Max(0, energyTimer);

            if (energyTimer <= 0)
            {
                stopTimer = true;
                if (lostScreen)
                    lostScreen.SetActive(true);
                if (reasonText)
                    reasonText.text = "Falling asleep at the wheel";
                yield break;
            }

            if (stopTimer == false && energySlider != null)
                energySlider.value = energyTimer;

            yield return null;
        }
    }

    bool TutorialReady()
    {
        if (phone == null)
            phone = FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
        return phone == null || phone.TutorialFinished || phone.SkipTutorial;
    }

    public void RestartTimer()
    {
        if (!sleepStarted)
            return;

        energyTimer = maxTime;
        if (energySlider != null)
            energySlider.value = energyTimer;

        // Drinking can revive after the timer already hit zero.
        if (stopTimer)
        {
            stopTimer = false;
            if (lostScreen)
                lostScreen.SetActive(false);
            StartCoroutine(StartTimerClock());
        }
    }
}
