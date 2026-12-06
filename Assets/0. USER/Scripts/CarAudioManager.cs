using FullThrottleSun.Vehicle;
using UnityEngine;

public class CarAudioManager : MonoBehaviour
{

    TireFrictionCar engine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        engine = this.gameObject.GetComponent<TireFrictionCar>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
