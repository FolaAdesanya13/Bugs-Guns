using UnityEngine;

public class AudioManager : MonoBehaviour {
    // Provide a single point of access to the audio system
    // from other gameplay scripts.
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioClip gunshot;
    [SerializeField] private AudioClip bugDeath;
    [SerializeField] private AudioClip playerDamage;
    [SerializeField] private AudioClip doorTransition;
    [SerializeField] private AudioClip furnitureBreak;
    [SerializeField] private AudioClip levelUp;
    [SerializeField] private AudioClip engineStart;

    // Separate short sound effects from continuous sounds
    // so they can play independently of each other.
    private AudioSource effects;
    private AudioSource damageLoop;

    void Awake() {
        // Use the singleton pattern to prevent multiple
        // AudioManagers from playing duplicate sounds.
        if(Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Create an AudioSource for individual gameplay events.
        // PlayOneShot allows multiple effects to overlap.
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;

        // Use a separate looping AudioSource for continuous damage
        // so stopping it does not interrupt other sound effects.
        damageLoop = gameObject.AddComponent<AudioSource>();
        damageLoop.playOnAwake = false;
        damageLoop.clip = playerDamage;
        damageLoop.loop = true;
        damageLoop.volume = 0.5f;
    }

    public void PlayGunshot() {
        // Keep the gunshot relatively quiet because the player
        // can fire several shots per second.
        effects.PlayOneShot(gunshot, 0.05f);
    }

    // Provide immediate feedback when an enemy is defeated.
    public void PlayBugDeath() {
        effects.PlayOneShot(bugDeath, 0.6f);
    }

    // Reinforce the transition between physically separated rooms.
    public void PlayDoorTransition() {
        effects.PlayOneShot(doorTransition, 0.6f);
    }

    // Provide feedback when furniture is accidentally destroyed.
    public void PlayFurnitureBreak() {
        effects.PlayOneShot(furnitureBreak, 0.6f);
    }

    // Associate a distinct sound with acquiring an upgrade.
    public void PlayLevelUp() {
        effects.PlayOneShot(levelUp, 0.5f);
    }

    // Use the sound of a car engine to signify leaving the house
    // and progressing to the next day or completing the game.
    public void PlayEngineStart() {
        effects.PlayOneShot(engineStart, 0.7f);
    }

    public void StartDamageSound() {
        // Avoid restarting the audio clip every time
        // enemy contact is detected.
        if(!damageLoop.isPlaying) {
            damageLoop.Play();
        }
    }

    // Stop the continuous sound when enemy contact ends
    // or the game is completed.
    public void StopDamageSound() {
        damageLoop.Stop();
    }
}