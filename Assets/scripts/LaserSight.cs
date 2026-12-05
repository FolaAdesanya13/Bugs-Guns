
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserSight : MonoBehaviour {
    [SerializeField] private GunControls gunControls;
    [SerializeField] private Transform laserDot;

    private LineRenderer laser;

    void Awake() {
        laser = GetComponent<LineRenderer>();

        laser.positionCount = 2;
        laser.useWorldSpace = true;

        laser.startWidth = 0.025f;
        laser.endWidth = 0.025f;

        laser.startColor = Color.red;
        laser.endColor = Color.red;
    }

    void LateUpdate() {
        if(gunControls == null) return;

        Vector3 origin = gunControls.GunPosition;
        Vector3 aimPoint = gunControls.GetAimPoint();

        laser.SetPosition(0, origin);
        laser.SetPosition(1, aimPoint);

        if(laserDot != null) {
            laserDot.position = aimPoint
                - gunControls.GunDirection * 0.02f;
        }
    }
}
