using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class StopSign : MonoBehaviour
{
    private float speedLimit = 1f;
    public GameObject theLine;
    private bool carStopped;

    public TextMeshProUGUI reasonText;
    public GameObject lostScreen;

    public ViolationTracker violationTracker;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Debug.Log("start");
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
    /*
    private void OnTriggerEnter(Collider other)
    {
        //Debug.Log("detect");
        if(other.CompareTag("Player"))
        {
            Debug.Log("I'm here");
            float speed = other.attachedRigidbody.linearVelocity.magnitude;
            Debug.Log($"{speed}");

            if(speed > speedLimit)
            {
                lostScreen.SetActive(true);
                reasonText.text = "Failure to stop.";
                Debug.Log("Too fast!");
            }
            else
            {
                Debug.Log("You're good!");
                GetComponent<Collider>().enabled = false;
                theLine.SetActive(false);
            }
        }
    }
    */

    private void OnTriggerExit(Collider other)
    {
        if(other.CompareTag("Player") && carStopped)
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
