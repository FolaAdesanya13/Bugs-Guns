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

    public void OnMove(InputAction.CallbackContext input) {
        moveInput = input.ReadValue<Vector2>();
    }

    public void Rotation() {
        Vector2 lookInput = look.action.ReadValue<Vector2>();

        // Detect mouse input
        if(Mouse.current != null &&
           Mouse.current.delta.ReadValue().sqrMagnitude > 0f) {
            usingMouse = true;
        }

        // Detect controller input
        if(look.action.activeControl != null &&
           (look.action.activeControl.device is Gamepad ||
            look.action.activeControl.device is Joystick) &&
           lookInput.magnitude > 0.2f) {
            usingMouse = false;
        }

        if(usingMouse && Mouse.current != null) {
            if(mainCamera == null) return;

            Ray ray = mainCamera.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );

            float aimHeight = transform.position.y;

            if(gunControls != null) {
                aimHeight = gunControls.GunPosition.y;
            }

            Plane plane = new Plane(
                Vector3.up,
                new Vector3(0f, aimHeight, 0f)
            );

            if(plane.Raycast(ray, out float distance)) {
                Vector3 direction =
                    ray.GetPoint(distance) - transform.position;

                direction.y = 0f;

                if(direction.sqrMagnitude > 0.001f) {
                    transform.rotation = Quaternion.LookRotation(direction);
                    yRotation = transform.eulerAngles.y;
                }
            }
        }
        else {
            // Original controller rotation
            yRotation += lookInput.x * gamepadSens * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
        }
    }

    void Update() {
        if(cc == null || Time.timeScale <= 0f) return;

        Vector3 movementDirection = new Vector3(
            moveInput.x, 0f, moveInput.y
        );

        float speed = playerStats != null
            ? playerStats.GetStat(StatType.MoveSpeed)
            : 10f;
        Vector3 playerVelocity = movementDirection.normalized * speed;

        cc.Move(playerVelocity * Time.deltaTime);

        Rotation();
    }
    
    private void LateUpdate() {
        Vector3 position = transform.position;
        position.y = 1f;
        transform.position = position;
    }
}


// old script
// using UnityEngine;
// using UnityEngine.EventSystems;
// using UnityEngine.InputSystem;

// [RequireComponent(typeof(CharacterController))]
// public class PlayerMovement : MonoBehaviour
// {
//     private CharacterController cc;
//     private float speed = 10f;
//     private Vector2 moveInput;
//     private Vector3 playerVelocity, playerRotation;
//     private float mouseSens = 30f, gamepadSens = 150f;
//     [SerializeField] private InputActionReference look;
//     private float yRotation = 0f;

//     void Start()
//     {
//         cc = GetComponent<CharacterController>();
//     }

//     public void OnMove(InputAction.CallbackContext input)
//     {
//         moveInput = input.ReadValue<Vector2>();
//     }

//     public void Rotation()
//     {
//         Vector2 lookInput = look.action.ReadValue<Vector2>();
//         float sensitivity = lookInput.magnitude > 2f ? mouseSens : gamepadSens;
//         Vector2 scaledInput = lookInput * sensitivity * Time.deltaTime;

//         yRotation += scaledInput.x;
//         transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
//     }

//     void Update()
//     {
//         if (cc == null) return;
//         Rotation();
//         Vector3 movementDirection = Vector3.zero;
//         movementDirection.x = moveInput.x;
//         movementDirection.z = moveInput.y;
//         playerVelocity = movementDirection.normalized * speed;
//         cc.Move(playerVelocity * Time.deltaTime);
//     }
// }