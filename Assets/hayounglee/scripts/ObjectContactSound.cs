
using UnityEngine;

public class ObjectContactSound : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private AudioClip contactSound;
    [SerializeField] private float volume = 1f;

    [Header("Target Tag")]
    [SerializeField] private string targetTag = "Player";

    private AudioSource audioSource;
    private bool hasPlayed = false;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
    }

    // 일반 충돌 감지
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag(targetTag))
        {
            PlayContactSound();
        }
    }

    // 트리거 충돌 감지
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(targetTag))
        {
            PlayContactSound();
        }
    }

    private void PlayContactSound()
    {
        // 이미 재생했다면 무시
        if (hasPlayed)
            return;

        hasPlayed = true;

        // 소리 재생
        if (contactSound != null)
        {
            audioSource.PlayOneShot(contactSound, volume);
        }
    }
}
