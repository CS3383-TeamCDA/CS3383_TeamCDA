using UnityEngine;

namespace EscapeThe90s.WorldGen.Demo
{
    /// <summary>Controls the opening chunk boundary from a player-operated switch.</summary>
    public sealed class ChunkGate : MonoBehaviour
    {
        private ObjectiveSource _source;
        private GameObject _barrier;
        private Sprite _marker;
        public bool IsOpen => _source != null && _source.IsComplete;

        public void Initialize(CoordinateWorldStreamer world, Rigidbody2D player, WorldGenSettings settings)
        {
            int boundary = WorldChunkCoord.Size;
            int switchColumn = boundary - settings.OpeningGateSwitchDistance;
            _marker = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f), 1f);
            _barrier = CreateMarker("Chunk boundary", boundary, world.SurfaceHeightAt(boundary) + 1f,
                new Vector2(0.65f, settings.OpeningGateHeight), new Color32(242, 86, 67, 255));
            _barrier.AddComponent<BoxCollider2D>();
            GameObject target = CreateMarker("Checkpoint switch", switchColumn + 0.5f,
                world.SurfaceHeightAt(switchColumn) + 1f + settings.OpeningGateSwitchHeight,
                Vector2.one, new Color32(64, 241, 211, 255));
            _source = target.AddComponent<ObjectiveSource>();
            _source.Initialize(player);
            if (isActiveAndEnabled) _source.Completed += Open;
        }

        private GameObject CreateMarker(string markerName, float x, float bottom, Vector2 size, Color color)
        {
            var marker = new GameObject(markerName);
            marker.transform.SetParent(transform, false);
            marker.transform.position = new Vector3(x, bottom + size.y * 0.5f, 0f);
            marker.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = _marker;
            renderer.color = color;
            renderer.sortingOrder = 30;
            return marker;
        }

        private void OnEnable()
        {
            if (_source == null) return;
            _source.Completed += Open;
            _barrier.SetActive(!IsOpen);
        }

        private void OnDisable()
        {
            if (_source != null) _source.Completed -= Open;
        }

        private void Open() => _barrier.SetActive(false);

        public void SetOpen(bool open)
        {
            _source.SetComplete(open);
            _barrier.SetActive(!open);
        }

        private void OnDestroy()
        {
            if (_marker == null) return;
            if (Application.isPlaying) Destroy(_marker);
            else DestroyImmediate(_marker);
        }
    }
}
