using TMPro;
using UnityEngine;

public class ViolationTracker : MonoBehaviour
{
    [Header("Violations Variables")]
    public int maxViolations = 3;
    public int currentViolations;

    [Header("Cop Prefab for Spawning")]
    public GameObject copPrefab;
    public Transform player;
    public float distance = 15f;

    [Header("Cooldown Variables for Violations")]
    public float cooldownDuration = 5f;
    private float cooldownTimer;

    //[Header("MPH Scripts")]
    //public WorldGen worldGen;
    //public CarUIManager carUIManager;

    [Header("Violation Text")]
    public TextMeshProUGUI reasonText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentViolations = 0;
    }

    // Update is called once per frame
    void Update()
    {
        //Debug.Log($"Violations: {currentViolations}");
        //Debug.Log($"{worldGen.currentChunk.GetSpeedLimit()}");

        if(cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }

        //CheckSpeedLimit();

        if(currentViolations == 1)
        {
            //Spawn Cop
            Vector3 spawnPos = player.position - (player.forward * distance);
            Instantiate(copPrefab, spawnPos, player.rotation);
        }
    }
    /*
    void CheckSpeedLimit()
    {
        if(cooldownTimer <= 0)
        {
            if (carUIManager.milesDriven > worldGen.currentChunk.GetSpeedLimit())
            {
                //cooldown
                cooldownTimer = cooldownDuration;
                currentViolations += 1;
                
            }
        }

        
        if(currentViolations == maxViolations)
        {
            reasonText.text = "Speeding";
        }
        
    }
    */
}
