using UnityEngine;

[RequireComponent (typeof(AudioSource))]
public class TowerShootingAudio : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField] private AudioClip[] shootClips;
    [SerializeField][Range(0f, 1f)] private float volume = 0.8f;

    [Header("Pitch and interval")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);
    [SerializeField] private float minTimeBetweenSounds = 0.05f;

    private AudioSource audioSource;
    private float lastPlayTime = -999f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    public void PlayShootSound()
    {
        if (shootClips == null || shootClips.Length == 0 || audioSource == null)
            return;
        if (Time.time - lastPlayTime < minTimeBetweenSounds)
            return;

        AudioClip clip = shootClips[Random.Range(0, shootClips.Length)];
        if (clip == null)
            return;

        lastPlayTime = Time.time;
        audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        audioSource.PlayOneShot(clip, volume);
    }
}
