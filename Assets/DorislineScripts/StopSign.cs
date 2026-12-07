using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class StopSign : MonoBehaviour
{
    [Header("Colliders to ignore")]
    public List<BoxCollider> ignoreColliders;
    private HashSet<Collider> ignoreCol;

    [Header("Car Variables")]
    private float speedLimit = 0.5f;
    public GameObject theLine;
    private bool carStopped;

    [Header("Reason Variables")]
    //public TextMeshProUGUI reasonText;
    //public GameObject lostScreen;

    [Header("Other scripts")]
    public ViolationTracker violationTracker;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ignoreCol = new HashSet<Collider>(ignoreColliders);
        carStopped = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
    private void OnTriggerStay(Collider other)
    {
        if(ignoreCol.Contains(other))
        {
            return;
        }
       if(other.CompareTag("Player"))
        {
            float speed = other.attachedRigidbody.linearVelocity.sqrMagnitude;
            if(speed <= speedLimit)
            {
                Debug.Log("I'm in");
                carStopped = true;
                GetComponent<Collider>().enabled = false;
                theLine.SetActive(false);
            }
        }
        
    }

    private void OnTriggerExit(Collider other)
    {
        if (ignoreCol.Contains(other))
        {
            return;
        }
        if (other.CompareTag("Player") && carStopped)
        { 
            GetComponent<Collider>().enabled = true;
            Debug.Log("Left the event");
            theLine.SetActive(true);
            carStopped = false;
        }
        else if(other.CompareTag("Player") && !carStopped)
        {
            //lostScreen.SetActive(true);
            //reasonText.text = "Failure to stop.";
            violationTracker.currentViolations++;
            Debug.Log("violation detected!");

            /*if(violationTracker.currentViolations == violationTracker.maxViolations)
            {
                reasonText.text = "Failure to stop.";
            }
            */
        }
    }
}
