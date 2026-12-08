using UnityEngine;

namespace Projet.Core
{
    /// <summary>Musique de fond en boucle. Sans clip assigné, joue la musique générée par ProceduralAudio.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicPlayer : MonoBehaviour
    {
        public AudioClip musicClip;
        [Range(0f, 1f)] public float volume = 0.2f;
        [Tooltip("Baisse le volume pendant la fin pour laisser entendre le son de victoire.")]
        public float duckedVolume = 0.08f;

        public AudioSource Source { get; private set; }

        private void Awake()
        {
            Source = GetComponent<AudioSource>();
            Source.loop = true;
            Source.playOnAwake = false;
            Source.spatialBlend = 0f;
        }

        private void OnEnable() => GameEvents.ScenarioCompleted += Duck;
        private void OnDisable() => GameEvents.ScenarioCompleted -= Duck;

        private void Start()
        {
            Source.clip = musicClip != null ? musicClip : ProceduralAudio.Music;
            Source.volume = volume;
            Source.Play();
        }

        private void Duck() => Source.volume = duckedVolume;
    }
}
