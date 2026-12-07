using TMPro;
using UnityEngine;

public class ViolationTracker : MonoBehaviour
{
    [Header("Violations Variables")]
    public int maxViolations = 3;
    public int currentViolations;

    [Header("Cop Variables")]
    public GameObject copPrefab;
    public Transform player;
    public float speed;
    public float distance = 15f;
    private GameObject copInstance;
    private bool copSpawned = false;

    [Header("Cooldown Variables for Violations")]
    public float cooldownDuration = 5f;
    private float cooldownTimer;

    [Header("MPH Scripts")]
    public WorldGen worldGen;
    public CarUIManager carUIManager;

    [Header("Violation Text")]
    public TextMeshProUGUI reasonText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        copSpawned = false;
        currentViolations = 0;
    }

    // Update is called once per frame
    void Update()
    {
        Debug.Log($"Violations: {currentViolations}");
        //Debug.Log($"{worldGen.currentChunk.GetSpeedLimit()}");

        if(cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }

        CheckSpeedLimit();

        if(currentViolations == 1 && !copSpawned)
        {
            //Spawn Cop
            SpawnCop();
        }

        if(copSpawned)
        {
            float currentDistance = Vector3.Distance(copInstance.transform.position, player.transform.position);
            if (currentDistance > distance)
            {
                copInstance.transform.position = Vector3.MoveTowards(copInstance.transform.position, player.transform.position, speed * Time.deltaTime);
            }
            
            
            if(currentViolations == 2)
            {
                distance = 10f;
                if (currentDistance > distance)
                {
                    copInstance.transform.position = Vector3.MoveTowards(copInstance.transform.position, player.transform.position, speed * Time.deltaTime);
                }
            }
            else if(currentViolations == 3)
            {
                distance = 5f;
                if (currentDistance > distance)
                {
                    copInstance.transform.position = Vector3.MoveTowards(copInstance.transform.position, player.transform.position, speed * Time.deltaTime);
                }
            }
            else if( currentViolations == 4)
            {
                //end game
            }
        }
    }
    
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

        /*
        if(currentViolations == maxViolations)
        {
            reasonText.text = "Speeding";
        }
        */
        
    }
    

    void SpawnCop()
    {
        Vector3 spawnPos = player.position - (player.forward * distance);
        copInstance = Instantiate(copPrefab, spawnPos, player.rotation);
        copSpawned = true;
    }
}
