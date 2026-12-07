using UnityEngine;

public class AudioManager : MonoBehaviour {
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioClip gunshot;
    [SerializeField] private AudioClip bugDeath;
    [SerializeField] private AudioClip playerDamage;
    [SerializeField] private AudioClip doorTransition;
    [SerializeField] private AudioClip furnitureBreak;
    [SerializeField] private AudioClip levelUp;
    [SerializeField] private AudioClip engineStart;

    private AudioSource effects;
    private AudioSource damageLoop;

    void Awake() {
        if(Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;

        damageLoop = gameObject.AddComponent<AudioSource>();
        damageLoop.playOnAwake = false;
        damageLoop.clip = playerDamage;
        damageLoop.loop = true;
        damageLoop.volume = 0.5f;
    }

    public void PlayGunshot() {
        effects.PlayOneShot(gunshot, 0.05f);
    }

    public void PlayBugDeath() {
        effects.PlayOneShot(bugDeath, 0.6f);
    }

    public void PlayDoorTransition() {
        effects.PlayOneShot(doorTransition, 0.6f);
    }

    public void PlayFurnitureBreak() {
        effects.PlayOneShot(furnitureBreak, 0.6f);
    }

    public void PlayLevelUp() {
        effects.PlayOneShot(levelUp, 0.5f);
    }

    public void PlayEngineStart() {
        effects.PlayOneShot(engineStart, 0.7f);
    }

    public void StartDamageSound() {
        if(!damageLoop.isPlaying) {
            damageLoop.Play();
        }
    }

    public void StopDamageSound() {
        damageLoop.Stop();
    }
}