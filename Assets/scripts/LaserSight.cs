using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserSight : MonoBehaviour {
    [SerializeField] private GunControls gunControls;
    [SerializeField] private Transform laserDot;

    private LineRenderer laser;

    void Awake() {
        laser = GetComponent<LineRenderer>();

        // Represent the laser using two endpoints in world space.
        laser.positionCount = 2;
        laser.useWorldSpace = true;

        laser.startWidth = 0.025f;
        laser.endWidth = 0.025f;

        laser.startColor = Color.red;
        laser.endColor = Color.red;
    }

    // Update after the player's movement and rotation
    // so the laser follows the current aiming direction.
    void LateUpdate() {
        if(gunControls == null) return;

        // Use the same raycast logic as GunControls so the laser
        // visually communicates where the player's shot will hit.
        Vector3 origin = gunControls.GunPosition;
        Vector3 aimPoint = gunControls.GetAimPoint();

        laser.SetPosition(0, origin);
        laser.SetPosition(1, aimPoint);

        if(laserDot != null) {
            // Offset the dot slightly toward the gun to prevent
            // it from being embedded in the surface being targeted.
            laserDot.position = aimPoint
                - gunControls.GunDirection * 0.02f;
        }
    }
}