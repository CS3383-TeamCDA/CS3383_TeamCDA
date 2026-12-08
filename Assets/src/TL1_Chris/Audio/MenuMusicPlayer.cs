using EscapeThe90s.Contracts;
using UnityEngine;

namespace EscapeThe90s.Audio
{
    /// <summary>
    /// Loops the main menu music while the game is in the Menu state and fades it out when a run starts.
    /// Needs no scene setup: it creates itself when the game starts, loads its clip from
    /// Resources/Audio/MenuMusic, and survives scene reloads alongside GameStateManager.
    /// </summary>
    public class MenuMusicPlayer : MonoBehaviour
    {
        private const string ClipPath = "Audio/MenuMusic";
        private const float Volume = 0.5f;
        private const float FadeSeconds = 1f;

        private AudioSource audioSource;
        private GameStateManager gameState;
        private float targetVolume;

        // Runs after the first scene's Awake calls, so ServiceContainer has already created GameStateManager.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnStartup()
        {
            AudioClip clip = Resources.Load<AudioClip>(ClipPath);
            if (clip == null)
            {
                Debug.LogWarning($"MenuMusicPlayer: no clip found at Resources/{ClipPath}, so no menu music will play.");
                return;
            }

            GameObject host = new GameObject("MenuMusic");
            DontDestroyOnLoad(host);
            host.AddComponent<MenuMusicPlayer>().Initialize(clip);
        }

        private void Initialize(AudioClip clip)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = clip;
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.volume = 0f;
        }

        private void Update()
        {
            // GameStateManager can appear after this object (e.g. a scene without one at startup), so attach when it does.
            if (gameState == null && GameStateManager.Instance != null)
            {
                gameState = GameStateManager.Instance;
                gameState.OnStateTypeChanged += HandleStateTypeChanged;
                Refresh();
            }

            if (!audioSource.isPlaying)
            {
                return;
            }

            // The menu freezes Time.timeScale, so fades must use unscaled time.
            float step = Time.unscaledDeltaTime * Volume / FadeSeconds;
            audioSource.volume = Mathf.MoveTowards(audioSource.volume, targetVolume, step);

            if (targetVolume == 0f && audioSource.volume == 0f)
            {
                audioSource.Stop();
            }
        }

        private void HandleStateTypeChanged(GameStateChange change)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (gameState.CurrentStateType == GameStateType.Menu)
            {
                targetVolume = Volume;
                if (!audioSource.isPlaying)
                {
                    audioSource.volume = 0f;
                    audioSource.Play();
                }
            }
            else
            {
                // Leaving the menu: fade out. Update stops the source once it is silent.
                targetVolume = 0f;
            }
        }

        private void OnDestroy()
        {
            if (gameState != null)
            {
                gameState.OnStateTypeChanged -= HandleStateTypeChanged;
            }
        }
    }
}
