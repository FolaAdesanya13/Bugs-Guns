using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerMovement : MonoBehaviour {
    private CharacterController cc;
    private PlayerStats playerStats;
    private Vector2 moveInput;

    private float gamepadSens = 150f;
    private float yRotation = 0f;

    [SerializeField] private InputActionReference look;
    [SerializeField] private GunControls gunControls;

    private Camera mainCamera;
    private bool usingMouse = true;

    void Start() {
        cc = GetComponent<CharacterController>();
        playerStats = GetComponent<PlayerStats>();
        mainCamera = Camera.main;
        yRotation = transform.eulerAngles.y;

        if(playerStats == null) {
            Debug.LogError("PlayerMovement requires a PlayerStats component.", this);
        }
    }

    // Store movement input from either the keyboard or controller
    // through Unity's Input System.
    public void OnMove(InputAction.CallbackContext input) {
        moveInput = input.ReadValue<Vector2>();
    }

    public void Rotation() {
        Vector2 lookInput = look.action.ReadValue<Vector2>();

        // Switch to mouse aiming when mouse movement is detected.
        if(Mouse.current != null &&
           Mouse.current.delta.ReadValue().sqrMagnitude > 0f) {
            usingMouse = true;
        }

        // Switch to controller aiming when the joystick moves
        // beyond a dead zone of 0.2 to ignore minor stick drift.
        if(look.action.activeControl != null &&
           (look.action.activeControl.device is Gamepad ||
            look.action.activeControl.device is Joystick) &&
           lookInput.magnitude > 0.2f) {
            usingMouse = false;
        }

        if(usingMouse && Mouse.current != null) {
            if(mainCamera == null) return;

            // Convert the mouse's 2D screen position into a ray
            // extending from the camera into the 3D world.
            Ray ray = mainCamera.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );

            float aimHeight = transform.position.y;

            // Use the gun's height instead of the player's height
            // so aiming corresponds more closely to the laser sight.
            if(gunControls != null) {
                aimHeight = gunControls.GunPosition.y;
            }

            // Create a horizontal plane at the gun's height.
            // This accounts for the perspective of the angled camera.
            Plane plane = new Plane(
                Vector3.up,
                new Vector3(0f, aimHeight, 0f)
            );

            // Find where the mouse ray intersects the plane,
            // then calculate the direction from the player to that point.
            if(plane.Raycast(ray, out float distance)) {
                Vector3 direction =
                    ray.GetPoint(distance) - transform.position;

                // Restrict aiming to the horizontal XZ plane
                // so the player does not tilt upward or downward.
                direction.y = 0f;

                // Avoid calculating a rotation from a near-zero vector.
                if(direction.sqrMagnitude > 0.001f) {
                    transform.rotation = Quaternion.LookRotation(direction);

                    // Preserve the current angle when switching
                    // from mouse aiming back to controller aiming.
                    yRotation = transform.eulerAngles.y;
                }
            }
        }
        else {
            // Rotate the player using horizontal joystick input.
            // Multiplying by deltaTime makes the rotation
            // independent of the frame rate.
            yRotation += lookInput.x * gamepadSens * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
        }
    }

    void Update() {
        // Disable movement while the game is paused,
        // such as when selecting an upgrade card.
        if(cc == null || Time.timeScale <= 0f) return;

        // Convert 2D input into movement along the XZ plane.
        // World-space movement allows the player to move
        // independently of the direction they are aiming.
        Vector3 movementDirection = new Vector3(
            moveInput.x, 0f, moveInput.y
        );

        // Retrieve the current movement speed so upgrade cards
        // can modify the player's speed during gameplay.
        float speed = playerStats != null
            ? playerStats.GetStat(StatType.MoveSpeed)
            : 10f;

        // Normalize the direction to prevent diagonal movement
        // from being faster than horizontal or vertical movement.
        Vector3 playerVelocity = movementDirection.normalized * speed;

        // Convert velocity into displacement for the current frame.
        cc.Move(playerVelocity * Time.deltaTime);

        Rotation();
    }

    private void LateUpdate() {
        // Maintain a consistent player height for the top-down game.
        Vector3 position = transform.position;
        position.y = 1f;
        transform.position = position;
    }
}