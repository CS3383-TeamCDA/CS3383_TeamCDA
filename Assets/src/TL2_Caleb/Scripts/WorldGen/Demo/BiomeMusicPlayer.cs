using UnityEngine;

namespace EscapeThe90s.WorldGen.Demo
{
    [DisallowMultipleComponent]
    public sealed class BiomeMusicPlayer : MonoBehaviour
    {
        private Transform _listener;
        private SideScrollerWorldProfile _profile;
        private BiomeMusic _music;
        private AudioSource _current;
        private AudioSource _previous;
        private double _elapsed;
        private int _column = int.MinValue;
        private int _biome;

        public void Initialize(Transform listener, SideScrollerWorldProfile profile, BiomeMusic music)
        {
            _listener = listener;
            SetProfile(profile);
            _music = music;
            if (_current == null) _current = CreateVoice();
            if (_previous == null) _previous = CreateVoice();
        }

        public void SetProfile(SideScrollerWorldProfile profile)
        {
            _profile = profile;
            _column = int.MinValue;
        }

        private AudioSource CreateVoice()
        {
            AudioSource voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = true;
            voice.volume = 0f;
            return voice;
        }

        private void Update()
        {
            if (_listener == null || _music == null || Time.deltaTime <= 0f) return;
            _elapsed += Time.deltaTime;
            int column = Mathf.FloorToInt(_listener.position.x / WorldChunkCoord.Size);
            if (column != _column)
            {
                _column = column;
                _biome = _profile.GetBiome(column);
            }
            AudioClip next = _music.Select(_biome, _elapsed);
            if (_current.clip != next)
            {
                AudioSource spare = _previous;
                _previous = _current;
                _current = spare;
                if (_current.clip != next)
                {
                    _current.Stop();
                    _current.clip = next;
                    _current.volume = 0f;
                }
                if (next != null && !_current.isPlaying) _current.Play();
            }
            float step = Time.deltaTime * _music.Volume / _music.FadeSeconds;
            _current.volume = Mathf.MoveTowards(_current.volume, _music.Volume, step);
            _previous.volume = Mathf.MoveTowards(_previous.volume, 0f, step);
            if (_previous.volume == 0f && _previous.isPlaying) _previous.Stop();
        }

        private void OnDisable()
        {
            if (_current != null) { _current.Stop(); _current.clip = null; }
            if (_previous != null) { _previous.Stop(); _previous.clip = null; }
        }
    }
}
