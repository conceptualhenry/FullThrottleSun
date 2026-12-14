using FullThrottleSun.Vehicle;
using UnityEngine;

public class CarAudioManager : MonoBehaviour
{

    TireFrictionCar engine;
    CarUIManager carUIManager;

    [SerializeField] FMODUnity.EventReference EngineSounds;
    FMOD.Studio.EventInstance engineInstance;
    FMOD.Studio.PARAMETER_ID enginePID_MPH;
    FMOD.Studio.PARAMETER_ID enginePID_accel;
    FMOD.Studio.PARAMETER_ID enginePID_brake;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        engine = this.gameObject.GetComponent<TireFrictionCar>();
        carUIManager = this.gameObject.GetComponent<CarUIManager>();

        engineInstance = FMODUnity.RuntimeManager.CreateInstance(EngineSounds);
        //engineInstance.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(this.transform, this.transform.position));
        
        FMOD.Studio.EventDescription EngineED;
        engineInstance.getDescription(out EngineED);
        FMOD.Studio.PARAMETER_DESCRIPTION tempPD;
        
        //MPH parameter setup
        EngineED.getParameterDescriptionByName("MPH", out tempPD);
        enginePID_MPH = tempPD.id;

        //accel parameter setup
        EngineED.getParameterDescriptionByName("Acceleration", out tempPD);
        enginePID_accel = tempPD.id;

        //accel parameter setup
        EngineED.getParameterDescriptionByName("Brake", out tempPD);
        enginePID_brake = tempPD.id;

        engineInstance.start();
    }

    // Update is called once per frame
    void Update()
    {
        engineInstance.setParameterByID(enginePID_MPH, carUIManager.mph);
        engineInstance.setParameterByID(enginePID_accel, engine.getThrottleInput());
        engineInstance.setParameterByID(enginePID_brake, engine.getBrakeInput());

        print("throttle input " + engine.getThrottleInput() + ", brake input " +  engine.getBrakeInput());
    }
}
