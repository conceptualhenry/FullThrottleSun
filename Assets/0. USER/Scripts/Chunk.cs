using FullThrottleSun.Vehicle;
using UnityEngine;

public class Chunk : MonoBehaviour
{
    public Vector3 centerPt;
    [SerializeField] private int speedLimit = 60;

    void Start()
    {
        centerPt = transform.position;
        // Same contract as TestRoad / ControllerTesting: drive meshes need GroundSurface
        // so TireFrictionCar can ignore body↔road and leave support to tyre rays.
        EnsureFreewayDriveSurfaces();
    }

    // use this method to access the speedlimit value!
    public int GetSpeedLimit()
    {
        return speedLimit;
    }

    void EnsureFreewayDriveSurfaces()
    {
        var colliders = GetComponentsInChildren<MeshCollider>(true);
        int driveCount = 0;
        for (int i = 0; i < colliders.Length; i++)
        {
            var col = colliders[i];
            if (col == null)
                continue;
            // BrokenVector Freeway* pieces are the Winter drive surface (Straight 2 / Curve 2).
            if (!col.gameObject.name.StartsWith("Freeway"))
                continue;

            var surface = col.GetComponent<GroundSurface>();
            if (surface == null)
                surface = col.gameObject.AddComponent<GroundSurface>();
            surface.supportCarBody = true;
            if (surface.gripMultiplier <= 0f)
                surface.gripMultiplier = 1f;
            if (surface.rollingResistanceMultiplier <= 0f)
                surface.rollingResistanceMultiplier = 1f;
            driveCount++;
        }

        // WorldGen spawns chunks after the car's startup ignore pass — refresh so new roads stay ignored.
        if (driveCount == 0)
            return;
        var car = FindFirstObjectByType<TireFrictionCar>();
        if (car != null)
            car.RefreshDriveSurfaceIgnore();
    }
}
