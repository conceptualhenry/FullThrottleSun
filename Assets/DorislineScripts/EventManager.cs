using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EventManager : MonoBehaviour
{
    private Action[] actions;

    [Header("Cooldown Variables for Phone")]
    public float cooldownDuration = 5f;
    private float cooldownTimer;

    public MeshRenderer carMDoorMesh;
    public int elementIndex = 3;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        actions = new Action[] { TriggerPhoneEvent, Glove, Window };
    }

    // Update is called once per frame
    void Update()
    {
        //Set actions to invoke after a random set of time
        int rand = UnityEngine.Random.Range(0, actions.Length);
        actions[rand]?.Invoke();

        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }
    }

    void TriggerPhoneEvent()
    {
        Debug.Log("Phone Ringing");

        //phone rings
        // In VR if the player picks up the phone it is considered an answer but if they don't pick it up after 10 seconds it declines
        if (cooldownTimer <= 0)
        {
            if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                //answer
                Debug.Log("Call was answered");
            }
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                //decline
                Debug.Log("Call was declined");
                //auto decline after 10 seconds 
                //They call repeatedly to annoy you
            }
        }
        
    }

    void Glove()
    {
        Debug.Log("Glove Box Open!");
    }

    void Window()
    {
        //if the window stays down noise intensifies
        //Car door FL
    }
}
