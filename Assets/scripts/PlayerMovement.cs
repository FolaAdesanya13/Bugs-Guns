using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    private CharacterController cc;
    private float speed = 10f;
    private Vector2 moveInput;
    private Vector3 playerVelocity, playerRotation;
    private float mouseSens = 30f, gamepadSens = 150f;
    [SerializeField] private InputActionReference look;
    private float yRotation = 0f;

    void Start()
    {
        cc = GetComponent<CharacterController>();
    }

    public void OnMove(InputAction.CallbackContext input)
    {
        moveInput = input.ReadValue<Vector2>();
    }

    public void Rotation()
    {
        Vector2 lookInput = look.action.ReadValue<Vector2>();
        float sensitivity = lookInput.magnitude > 2f ? mouseSens : gamepadSens;
        Vector2 scaledInput = lookInput * sensitivity * Time.deltaTime;

        yRotation += scaledInput.x;
        // Normalize rotation to prevent large numbers but allow infinite rotation
        yRotation = yRotation % 360f;
        transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
    }

    void Update()
    {
        if (cc == null) return;
        Rotation();
        Vector3 movementDirection = Vector3.zero;
        movementDirection.x = moveInput.x;
        movementDirection.z = moveInput.y;
        playerVelocity = transform.TransformDirection(movementDirection.normalized) * speed;
        cc.Move(playerVelocity * Time.deltaTime);
    }
}