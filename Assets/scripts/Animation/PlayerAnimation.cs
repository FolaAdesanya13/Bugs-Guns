using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimation : MonoBehaviour {
    private Animator anim;
    private Transform player;
    private Vector3 previousPosition;
    private string currentAnimation;

    void Start() {
        anim = GetComponent<Animator>();
        player = transform.parent;
        previousPosition = player.position;
    }

    void LateUpdate() {
        // Calculate the player's actual displacement between frames
        // rather than relying directly on movement input.
        Vector3 movement = player.position - previousPosition;
        previousPosition = player.position;
        movement.y = 0;

        // Ignore negligible movement and large displacements
        // caused by teleportation between rooms.
        if(movement.magnitude < 0.001f || movement.magnitude > 2f) {
            PlayAnimation("Idle");
            return;
        }

        // Convert world-space movement into local-space movement.
        // This allows animations to be selected relative to the
        // direction the player is facing rather than the world axes.
        Vector3 direction = player.InverseTransformDirection(movement);

        // Compare the absolute values of the horizontal axes
        // to determine the dominant direction of movement.
        if(Mathf.Abs(direction.z) >= Mathf.Abs(direction.x)) {
            PlayAnimation(direction.z > 0 ? "Run" : "Run_Back");
        }
        else {
            PlayAnimation(direction.x > 0 ? "Right" : "Left");
        }
    }

    private void PlayAnimation(string animationName) {
        // Avoid restarting the same animation every frame.
        if(currentAnimation == animationName) return;

        // Blend between animations over 0.1 seconds
        // to make directional changes smoother.
        anim.CrossFadeInFixedTime(animationName, 0.1f);
        currentAnimation = animationName;
    }
}