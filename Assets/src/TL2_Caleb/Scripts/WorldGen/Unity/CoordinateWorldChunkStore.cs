using System;
using System.Collections.Generic;
using EscapeThe90s.Contracts;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EscapeThe90s.WorldGen
{
    /// <summary>Owns loaded coordinate data, pooled views, and coordinate lifecycle events.</summary>
    public sealed class CoordinateWorldChunkStore
    {
        readonly Transform _viewRoot;
        readonly WorldArt _art;
        readonly IWorldProfile _profile;
        readonly LevelProgress _progress;
        readonly int _buildBudget;
        readonly int _hysteresis;
        readonly Dictionary<WorldChunkCoord, CoordinateChunkView> _loaded;
        readonly List<PendingChunk> _pending;
        readonly List<WorldChunkCoord> _recycle;
        readonly ChunkPool<CoordinateChunkView> _pool;
        static readonly Comparison<PendingChunk> PendingComparer = PendingChunk.Compare;
        CoordinateAllocationProbe _callbackAllocations;
        public bool MeasureCallbacks { get; set; }
        public bool AllocationProbeOverflowed { get { return _callbackAllocations != null && _callbackAllocations.Overflowed; } }
        public void DisposeMeasurements() { if (_callbackAllocations != null) _callbackAllocations.Dispose(); }
        public long ContentAllocationEvents { get; private set; }
        public long ContentTicks { get; private set; }

        public bool IsLoaded(WorldChunkCoord coordinate) { return _loaded.ContainsKey(coordinate); }
        public bool TryGetContentHash(WorldChunkCoord coordinate, out ulong hash)
        {
            if (_loaded.TryGetValue(coordinate, out CoordinateChunkView view) && view != null)
            { hash = view.ContentHash; return true; }
            hash = 0UL;
            return false;
        }

        public int LoadedCount { get { return _loaded.Count; } }
        public ChunkPoolMetrics PoolMetrics { get { return _pool.Metrics; } }

        /// <summary>Draws loaded chunk bounds, ids, and fill classifications for editor debugging.</summary>
        public void DrawDebugGizmos()
        {
            foreach (KeyValuePair<WorldChunkCoord, CoordinateChunkView> entry in _loaded)
            {
                WorldChunkCoord coordinate = entry.Key;
                WorldChunkKind kind = _profile.GetChunkKind(coordinate);
                Gizmos.color = ColorForKind(kind);
                Vector3 center = new Vector3(coordinate.MinCellX + WorldChunkCoord.Size * 0.5f,
                    coordinate.MinCellY + WorldChunkCoord.Size * 0.5f, 0f);
                Gizmos.DrawWireCube(center, new Vector3(WorldChunkCoord.Size, WorldChunkCoord.Size, 0f));
#if UNITY_EDITOR
                Handles.color = ColorForKind(kind);
                Handles.Label(center, "(" + coordinate.X + ", " + coordinate.Y + ") " + kind);
#endif
            }
        }

        public CoordinateWorldChunkStore(Transform owner, WorldArt art, IWorldProfile profile,
            LevelProgress progress, int buildBudget, int hysteresis, int prewarmCount,
            int maximumWindowSize)
        {
            _art = art;
            _profile = profile;
            _progress = progress;
            _buildBudget = Mathf.Max(1, buildBudget);
            _hysteresis = Mathf.Max(0, hysteresis);
            int capacity = Mathf.Max(16, maximumWindowSize);
            _loaded = new Dictionary<WorldChunkCoord, CoordinateChunkView>(capacity);
            _pending = new List<PendingChunk>(capacity);
            _recycle = new List<WorldChunkCoord>(capacity);
            var root = new GameObject("Coordinate World Chunk Views");
            root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(owner, false);
            _viewRoot = root.transform;
            _pool = new ChunkPool<CoordinateChunkView>(CreateView);
            if (prewarmCount > 0) _pool.Prewarm(ChunkKind.Ground, Mathf.Max(prewarmCount, maximumWindowSize));
        }

        public void Stream(WorldStreamWindow window, float originX)
        {
            ContentAllocationEvents = 0;
            ContentTicks = 0;
            if (MeasureCallbacks && _callbackAllocations == null) _callbackAllocations = new CoordinateAllocationProbe();
            RecycleOutsideWindow(window);
            _pending.Clear();
            for (int y = window.MinY; y <= window.MaxY; y++)
                for (int x = window.MinX; x <= window.MaxX; x++)
                {
                    var coordinate = new WorldChunkCoord(x, y);
                    if (_loaded.ContainsKey(coordinate)) continue;
                    WorldChunkKind kind = _profile.GetChunkKind(coordinate);
                    if (kind == WorldChunkKind.Surface || kind == WorldChunkKind.Solid ||
                        (kind == WorldChunkKind.Sky && HasGroundAtRenderEdge(coordinate)))
                        _pending.Add(new PendingChunk(coordinate, Priority(coordinate, window)));
                    else
                        _loaded.Add(coordinate, null);
                }

            _pending.Sort(PendingComparer);
            int count = Mathf.Min(_buildBudget, _pending.Count);
            for (int i = 0; i < count; i++) LoadVisibleChunk(_pending[i].Coordinate, originX);
        }

        // The first row/column of dual-grid artwork also samples the chunk below/left.
        bool HasGroundAtRenderEdge(WorldChunkCoord coordinate)
        {
            int left = coordinate.MinCellX - 1;
            int bottom = coordinate.MinCellY - 1;
            if (_profile.IsFilled(left, coordinate.MinCellY)) return true;
            for (int x = left; x <= coordinate.MaxCellX; x++)
                if (_profile.IsFilled(x, bottom)) return true;
            return false;
        }

        void LoadVisibleChunk(WorldChunkCoord coordinate, float originX)
        {
            float distance = Mathf.Max(0f, coordinate.MinCellX - originX);
            float difficulty = _progress.GetDifficultyAt(distance);
            int difficultyTier = DifficultyProgression.TierAtDifficulty(difficulty);
            WorldChunkData data = _profile is SideScrollerWorldProfile sideScroller
                ? sideScroller.GenerateChunk(coordinate, difficultyTier)
                : _profile.GenerateChunk(coordinate);
            CoordinateChunkView view = _pool.Rent(ChunkKind.Ground);
            view.Populate(data, _profile, _art);
            _loaded.Add(coordinate, view);
            if (data.Kind != WorldChunkKind.Surface) return;
            float minX = coordinate.MinCellX - 0.5f;
            float minY = coordinate.MinCellY - 0.5f;
            var bounds = new ChunkBounds(minX, minY,
                minX + WorldChunkCoord.Size, minY + WorldChunkCoord.Size);
            var id = ChunkId.ForWorldCoordinate(coordinate.X, coordinate.Y);
            var info = new ChunkSpawnedInfo(id, bounds, difficulty,
                difficultyTier, data.Biome,
                data.TerrainKind, data.SpawnLocations);
            if (MeasureCallbacks) _callbackAllocations.Begin();
            long ticks = MeasureCallbacks ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            _progress.NotifyChunkSpawned(info);
            if (MeasureCallbacks)
            {
                ContentTicks += System.Diagnostics.Stopwatch.GetTimestamp() - ticks;
                ContentAllocationEvents += _callbackAllocations.End();
            }
        }

        void RecycleOutsideWindow(WorldStreamWindow window)
        {
            _recycle.Clear();
            foreach (KeyValuePair<WorldChunkCoord, CoordinateChunkView> entry in _loaded)
            {
                WorldChunkCoord coordinate = entry.Key;
                if (coordinate.X < window.MinX - _hysteresis || coordinate.X > window.MaxX + _hysteresis ||
                    coordinate.Y < window.MinY - _hysteresis || coordinate.Y > window.MaxY + _hysteresis)
                    _recycle.Add(coordinate);
            }
            for (int i = 0; i < _recycle.Count; i++) Recycle(_recycle[i]);
        }

        void Recycle(WorldChunkCoord coordinate)
        {
            if (!_loaded.TryGetValue(coordinate, out CoordinateChunkView view)) return;
            _loaded.Remove(coordinate);
            if (view == null) return;
            if (view.FillKind == WorldChunkKind.Surface)
            {
                if (MeasureCallbacks) _callbackAllocations.Begin();
                long ticks = MeasureCallbacks ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                _progress.NotifyChunkRecycled(ChunkId.ForWorldCoordinate(coordinate.X, coordinate.Y));
                if (MeasureCallbacks)
                {
                    ContentTicks += System.Diagnostics.Stopwatch.GetTimestamp() - ticks;
                    ContentAllocationEvents += _callbackAllocations.End();
                }
            }
            view.ResetForPool();
            _pool.Return(view);
        }

        CoordinateChunkView CreateView(ChunkKind kind)
        {
            var chunkObject = new GameObject("Pooled Coordinate Chunk");
            chunkObject.hideFlags = HideFlags.DontSave;
            chunkObject.transform.SetParent(_viewRoot, false);
            CoordinateChunkView view = chunkObject.AddComponent<CoordinateChunkView>();
            view.ResetForPool();
            return view;
        }

        static int Priority(WorldChunkCoord coordinate, WorldStreamWindow window)
        {
            int deltaX = coordinate.X - window.Center.X;
            int deltaY = coordinate.Y - window.Center.Y;
            int behindPenalty = deltaX * window.DirectionX < 0 ? WorldChunkCoord.Size * 4 : 0;
            return Mathf.Abs(deltaX) * 3 + Mathf.Abs(deltaY) * 2 + behindPenalty;
        }

        static Color ColorForKind(WorldChunkKind kind)
        {
            switch (kind)
            {
                case WorldChunkKind.Sky: return new Color(0.2f, 0.8f, 1f, 0.9f);
                case WorldChunkKind.Solid: return new Color(0.9f, 0.5f, 0.2f, 0.9f);
                case WorldChunkKind.Void: return new Color(0.5f, 0.3f, 0.8f, 0.9f);
                default: return new Color(1f, 0.9f, 0.2f, 1f);
            }
        }

        internal void Release()
        {
            Clear();
            DisposeMeasurements();
            if (_viewRoot == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(_viewRoot.gameObject);
            else UnityEngine.Object.DestroyImmediate(_viewRoot.gameObject);
        }

        public void Clear()
        {
            _recycle.Clear();
            foreach (WorldChunkCoord coordinate in _loaded.Keys) _recycle.Add(coordinate);
            for (int i = 0; i < _recycle.Count; i++) Recycle(_recycle[i]);
        }

        readonly struct PendingChunk
        {
            public readonly WorldChunkCoord Coordinate;
            readonly int _priority;
            public PendingChunk(WorldChunkCoord coordinate, int priority) { Coordinate = coordinate; _priority = priority; }
            public static int Compare(PendingChunk first, PendingChunk second)
            {
                int priority = first._priority.CompareTo(second._priority);
                return priority != 0 ? priority : first.Coordinate.CompareTo(second.Coordinate);
            }
        }
    }
}
