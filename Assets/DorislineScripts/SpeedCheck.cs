using UnityEngine;

public class SpeedCheck : MonoBehaviour
{
    [Header("Cooldown Variables for Violations")]
    public float cooldownDuration = 5f;
    private float cooldownTimer;

    [Header("MPH Scripts")]
    public WorldGen worldGen;
    public CarUIManager carUIManager;

    private ViolationTracker violationTracker;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        violationTracker = FindAnyObjectByType<ViolationTracker>();
    }

    // Update is called once per frame
    void Update()
    {
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }

        CheckSpeedLimit();
    }

    void CheckSpeedLimit()
    {
        if (cooldownTimer <= 0)
        {
            if (carUIManager.mph > worldGen.currentChunk.GetSpeedLimit())
            {
                //cooldown
                cooldownTimer = cooldownDuration;
                //currentViolations++;
                violationTracker.AddViolations(1, this);

            }
        }
    }
}
