using UnityEngine;

namespace EscapeThe90s.WorldGen
{
    [CreateAssetMenu(menuName = "Escape the 90s/Biome Music")]
    public sealed class BiomeMusic : ScriptableObject
    {
        [SerializeField, Tooltip("Biome ID selects the opening cue. Each rotation advances one cue. Empty slots are skipped.")]
        private AudioClip[] _cues;
        [SerializeField, Min(1f)] private float _secondsPerRotation = 35f;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.35f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 1f;

        public float Volume => _volume;
        public float FadeSeconds => Mathf.Max(0.01f, _fadeSeconds);

        public AudioClip Select(int biome, double elapsedSeconds)
        {
            if (_cues == null || _cues.Length == 0) return null;
            int rotation = (int)(System.Math.Floor(elapsedSeconds / Mathf.Max(1f, _secondsPerRotation)) % _cues.Length);
            int start = (biome % _cues.Length + rotation) % _cues.Length;
            for (int offset = 0; offset < _cues.Length; offset++)
            {
                AudioClip clip = _cues[(start + offset) % _cues.Length];
                if (clip != null) return clip;
            }
            return null;
        }
    }
}
