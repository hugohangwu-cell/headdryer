using UnityEngine;

public class StepSoundController : MonoBehaviour
{
    [Header("Audio Komponenten")]
    public AudioSource audioSource;
    public AudioClip movementLoopSound;

    private CharacterController characterController;

    void Start()
    {
        // Holt sich den CharacterController statt dem Rigidbody
        characterController = GetComponent<CharacterController>();

        if (audioSource == null) 
            audioSource = GetComponent<AudioSource>();

        audioSource.clip = movementLoopSound;
        audioSource.loop = true; 
    }

    void Update()
    {
        // Prüfen, ob eine Bewegungskomponente da ist und ob sich das XR Rig bewegt
        if (characterController != null && characterController.velocity.magnitude > 0.1f)
        {
            if (!audioSource.isPlaying)
            {
                audioSource.Play();
            }
        }
        else
        {
            if (audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }
    }
}
