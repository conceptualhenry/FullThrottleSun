using System;
using TMPro;
//using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ViolationTracker : MonoBehaviour
{
    [Header("Violations Variables")]
    public int maxViolations = 3;
    public int currentViolations;

    [Header("Cop Variables")]
    public GameObject copPrefab;
    public Transform player;
    public float speed;
    public float distance = 25f;
    private GameObject copInstance;
    private bool copSpawned;

    [Header("Violation Text")]
    public TextMeshProUGUI violations;
    public TextMeshProUGUI reasonText;

    private MonoBehaviour lastViolation;
    public string offense;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SpawnCop();
        currentViolations = 0;
        violations.text = $"Violations: {currentViolations}";
    }

    // Update is called once per frame
    void Update()
    {
        Debug.Log($"Violations: {currentViolations}");
        violations.text = $"Violations: {currentViolations}";

        if(copSpawned)
        {
            float currentDistance = Vector3.Distance(copInstance.transform.position, player.transform.position);
            if (currentDistance > distance)
            {
                copInstance.transform.position = Vector3.MoveTowards(copInstance.transform.position, player.transform.position, speed * Time.deltaTime);
            }
            
            
            if(currentViolations == 1)
            {
                distance = 20f;
                if (currentDistance > distance)
                {
                    copInstance.transform.position = Vector3.MoveTowards(copInstance.transform.position, player.transform.position, speed * Time.deltaTime);
                }
            }
            else if(currentViolations == 2)
            {
                distance = 15f;
                if (currentDistance > distance)
                {
                    copInstance.transform.position = Vector3.MoveTowards(copInstance.transform.position, player.transform.position, speed * Time.deltaTime);
                }
            }
            else if( currentViolations == 3)
            {
                //end game TODO!!!
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            }
        }
    }

    public void AddViolations(int score, MonoBehaviour script)
    {
        currentViolations += score;
        lastViolation = script;

        if(currentViolations >= 3)
        {
            if (lastViolation is StopSign)
            {
                offense = "Running a stop sign";
                Debug.Log("Violation came from stop sign");
            }
            else if (lastViolation is SpeedCheck)
            {
                offense = "Speeding";
                Debug.Log("Violation came from speed check");
            }
            else if (lastViolation is TimerManager)
            {
                offense = "Falling asleep at the wheel";
                Debug.Log("Violation came from falling asleep");
            }
        }

    }
    

    void SpawnCop()
    {
        Vector3 spawnPos = player.position - (player.forward * distance);
        copInstance = Instantiate(copPrefab, spawnPos, player.rotation);
        copSpawned = true;
    }
}
