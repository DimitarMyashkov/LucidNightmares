using UnityEngine;
using UnityEngine.SceneManagement;

namespace LucidNightmares.Game
{
    /// <summary>
    /// Plays music with a crossfade and one-off sounds. It creates itself when the game starts and
    /// stays quiet while the Audio Library's slots are empty.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const float FadeSeconds = 1.5f;

        public static AudioManager Instance { get; private set; }

        public AudioLibrary library;

        /// <summary>The music source that is fading in or playing.</summary>
        public AudioSource Current { get; private set; }

        private AudioSource _previous;
        private AudioSource _effects;
        private float _fade = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            var manager = new GameObject("Audio").AddComponent<AudioManager>();
            DontDestroyOnLoad(manager.gameObject);
        }

        private void Awake()
        {
            Instance = this;
            library = Resources.Load<AudioLibrary>("AudioLibrary");
            Current = Source(true);
            _previous = Source(true);
            _effects = Source(false);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayMusic(scene.name);

        public void PlayMusic(string key)
        {
            var clip = library == null ? null : library.Music(key);
            if (clip == Current.clip) return;

            (Current, _previous) = (_previous, Current);
            Current.clip = clip;
            Current.volume = 0f;
            if (clip != null) Current.Play();
            _fade = 0f;
        }

        public static void Play(Sfx sfx)
        {
            if (Instance == null || Instance.library == null) return;
            var clip = Instance.library.Sound(sfx);
            if (clip != null) Instance._effects.PlayOneShot(clip, GameSettings.Master * GameSettings.Effects);
        }

        private void Update()
        {
            _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime / FadeSeconds);
            var volume = GameSettings.Master * GameSettings.Music;
            Current.volume = volume * _fade;
            _previous.volume = volume * (1f - _fade);
            if (_fade >= 1f && _previous.isPlaying) _previous.Stop();
        }
    }
}
