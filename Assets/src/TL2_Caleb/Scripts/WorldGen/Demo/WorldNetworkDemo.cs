using System.Collections.Generic;
using EscapeThe90s.Contracts;
using EscapeThe90s.WorldGen;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeThe90s.WorldGen.Demo
{
/// <summary>Playable generated world. Coordinate streaming is the default; graph mode remains available for compatibility.</summary>
[DefaultExecutionOrder(-1000)]
public class WorldNetworkDemo : MonoBehaviour, IDependent<IGameplaySessionState>, IDependent<IGameState>
{
    public WorldGenSettings settings;
    public WorldArt art;
    public GameObject playerPrefab;
    [Tooltip("Input Actions asset supplied by the game integration for the player prefab.")]
    public InputActionAsset playerInputActions;
    [Tooltip("TL4 enemy prefabs in EnemyType order: Ground, Flying, Turret, Aim, TVClaw, GrenadeBerserker; null slots are skipped.")]
    public GameObject[] enemyPrefabsByKind;
    public StreetView streetView;
    public Transform player;
    [Min(0f)] public float demoPlayerSpeed = 16f;
    [Range(1, 5)] public int mapRadiusRegions = 2;
    public int startNodeX;
    public int startNodeY;
    [Tooltip("Compatibility option for the old graph route mode. Ignored in coordinate world mode.")]
    public bool endlessRunMode = true;
    [Tooltip("Use the coordinate-addressed endless world instead of choosing graph streets.")]
    public bool coordinateWorldMode = true;
    [SerializeField, Tooltip("Draw loaded chunk bounds and (X, Y) labels. Enable Game view Gizmos to see them there.")]
    private bool _showChunkDebug;
    [SerializeField] private MonoBehaviour bossEncounter;
    [SerializeField, Range(0f, 1f)] private float siegeCoreChancePerRound = 0.5f;
    private const int EnemyDifficultyStepsPerRound = 3;
    private IBossEncounter _bossEncounter;
    private IGameState _gameState;
    private int _lastBossRoundRolled;
    private int _siegeCoreVictories;
    private ulong _pendingSiegeCoreId;
    private string _bossStatus;

    WorldNetwork _world;
    StreetView _streetView;
    Transform _player;
    Rigidbody2D _playerBody;
    IGameplaySessionState _sessionState;
    Collider2D _playerCollider;
    private readonly TL2StateOwner _stateOwner = new TL2StateOwner();
    private string _checkpointStatus;
    int _safeColumn;
    int _groundMask;
    CameraFollow _cameraFollow;
    WorldStreet _currentStreet;
    RunPath _runPath;
    RunProgress _runProgress;
    RunPathStreet _currentRunSegment;
    Int2 _runOrigin;
    bool _runModeActive;
    float _currentStreetBaseX;
    Int2 _entryNode;
    Int2 _destinationNode;
    Int2 _mapCenter;
    readonly StreetIntersectionController _intersectionController = new StreetIntersectionController();
    bool _demoInitialized;
    float _entryX;
    float _destinationX;
    bool _mapReady;
    bool _ownsPlayer;
    EscapeThe90s.WorldGen.Integration.GeneratedStreetContent _generatedContent;
    EscapeThe90s.WorldGen.Integration.GeneratedCoordinateContent _generatedCoordinateContent;
    CoordinateWorldStreamer _coordinateWorld;
    private BiomeMusicPlayer _musicPlayer;
    private ChunkGate _openingGate;
    private bool _openingGateOpen;
    public bool IsOpeningGateOpen => _openingGate != null ? _openingGate.IsOpen : _openingGateOpen;

    public void SetOpeningGateOpen(bool open)
    {
        _openingGateOpen = open;
        if (_openingGate != null) _openingGate.SetOpen(open);
    }

    string _message = "";
    readonly List<StreetEdge> _mapEdges = new List<StreetEdge>();
    readonly List<Int2> _mapArcades = new List<Int2>();
    readonly List<Int2> _mapStations = new List<Int2>();
    readonly List<StreetView> _runStreetViews = new List<StreetView>();
    readonly List<float> _runStreetEndXs = new List<float>();
    readonly RouteChooserView _routeChooser = new RouteChooserView();
    readonly WorldMapOverlay _mapOverlay = new WorldMapOverlay();
    readonly DemoCameraRig _cameraRig = new DemoCameraRig();


    void Awake()
    {
        _bossEncounter = bossEncounter as IBossEncounter;
        if (_bossEncounter != null) _bossEncounter.OnEncounterEnded += HandleBossEnded;
        _streetView = streetView != null ? streetView : GetComponentInChildren<StreetView>();
        if (_streetView != null) _streetView.enabled = false;
        if (player != null)
        {
            // Keep the scene player from awakening with the stale input-asset reference
            // serialized on the team prefab. Configure it through the demo integration first.
            player.gameObject.SetActive(false);
            ConfigurePlayerInput(player);
        }
    }

    public void Inject(IGameplaySessionState sessionState) { _sessionState = sessionState; }

    public void Inject(IGameState gameState)
    {
        if (_gameState != null) _gameState.OnStateTypeChanged -= HandleBossRunReset;
        _gameState = gameState;
        _gameState.OnStateTypeChanged += HandleBossRunReset;
    }

    private void HandleBossRunReset(GameStateChange change)
    {
        if (!change.IsNewRun) return;
        ResetBossProgress();
    }

    private void ResetBossProgress()
    {
        _lastBossRoundRolled = 0;
        _siegeCoreVictories = 0;
        _pendingSiegeCoreId = 0;
        _bossStatus = null;
    }

    private void UpdateSiegeCoreTrigger()
    {
        if (_bossEncounter == null || _gameState == null ||
            _gameState.CurrentStateType != GameStateType.Playing) return;

        var progress = _coordinateWorld.Progress;
        int round = Mathf.FloorToInt(progress.GetCurrentDistance() /
            (EnemyDifficultyStepsPerRound * (float)settings.DistancePerDifficulty));
        while (_pendingSiegeCoreId == 0 && _lastBossRoundRolled < round)
        {
            ulong roundHash = WorldHash.Combine(unchecked((ulong)_coordinateWorld.RunSeed), ++_lastBossRoundRolled);
            if ((roundHash >> 40) / 16777216.0 < siegeCoreChancePerRound)
                _pendingSiegeCoreId = (ulong)_lastBossRoundRolled;
        }
        if (_pendingSiegeCoreId == 0 || _pendingSiegeCoreId > (ulong)round || _playerCollider == null ||
            _safeColumn != Mathf.RoundToInt(_player.position.x) ||
            !_playerCollider.IsTouchingLayers(_groundMask)) return;

        int tier = DifficultyProgression.TierAtDifficulty(progress.GetCurrentDifficulty());
        int level = DifficultyProgression.EnemyStrengthTier(tier) + 1;
        int seed = unchecked((int)WorldHash.Combine((ulong)_coordinateWorld.RunSeed, _pendingSiegeCoreId));
        var position = new WorldPosition2D(_player.position.x, _player.position.y);
        if (!_bossEncounter.TryStart(new BossEncounterRequest(_pendingSiegeCoreId, position, level, seed,
            _siegeCoreVictories + 1))) return;

        _pendingSiegeCoreId = 0;
        _coordinateWorld.enabled = false;
        if (_cameraFollow != null) _cameraFollow.enabled = false;
        if (_musicPlayer != null) _musicPlayer.enabled = false;
        _bossStatus = null;
    }

    private void HandleBossEnded(BossEncounterResult result)
    {
        if (_coordinateWorld != null) _coordinateWorld.enabled = true;
        if (_cameraFollow != null) _cameraFollow.enabled = true;
        if (_musicPlayer != null) _musicPlayer.enabled = true;
        if (result.Outcome != BossEncounterOutcome.Defeated) return;
        _siegeCoreVictories++;
        _bossStatus = $"Siege Core defeated. +{result.CoinReward} coins.";
    }

    void Start() { TryInitializeAfterGameStarts(); }

    void TryInitializeAfterGameStarts()
    {
        if (_demoInitialized || (_sessionState != null && !_sessionState.IsGameplayStarted)) return;
        if (settings == null || art == null)
        {
            Debug.LogWarning("WorldNetworkDemo: assign World Gen Settings and World Art. Use Escape the 90s > Create World Network Demo to set up the scene.");
            return;
        }
        _demoInitialized = true;
        _streetView = streetView != null ? streetView : GetComponentInChildren<StreetView>();
        if (_streetView == null)
        {
            var streetGo = new GameObject("Playable Street");
            streetGo.transform.SetParent(transform, false);
            _streetView = streetGo.AddComponent<StreetView>();
        }
        _streetView.settings = settings;
        _streetView.art = art;
        _streetView.setupCamera = false;
        CreatePlayer();
        if (coordinateWorldMode)
        {
            var coordinateGenerator = new CoordinateWorldGenerator(settings.SeedValue,
                settings.WorldSurfaceBaseline, settings.WorldSurfaceVariation,
                settings.WorldSurfaceAnchorSpan, settings.WorldFloorCellY);
            _player.position = new Vector3(0f, coordinateGenerator.SurfaceHeightAt(0) + 3f, 0f);
            StopPlayer();
            _coordinateWorld = GetComponent<CoordinateWorldStreamer>();
            if (_coordinateWorld == null) _coordinateWorld = gameObject.AddComponent<CoordinateWorldStreamer>();
            _generatedCoordinateContent = GetComponent<EscapeThe90s.WorldGen.Integration.GeneratedCoordinateContent>();
            if (_generatedCoordinateContent == null) _generatedCoordinateContent = gameObject.AddComponent<EscapeThe90s.WorldGen.Integration.GeneratedCoordinateContent>();
            _coordinateWorld.Initialize(settings, art, _player, _playerBody);
            if (settings.Music != null)
            {
                if (!TryGetComponent(out _musicPlayer)) _musicPlayer = gameObject.AddComponent<BiomeMusicPlayer>();
                _musicPlayer.Initialize(_player, _coordinateWorld.Profile, settings.Music);
            }
            _coordinateWorld.SetChunkDebugEnabled(_showChunkDebug);
            _generatedCoordinateContent.Initialize(_coordinateWorld, art, _player, enemyPrefabsByKind);
            CreateOpeningGate();
            _safeColumn = 0;
            _groundMask = LayerMask.GetMask("Ground");
            _playerCollider = _player.GetComponent<CapsuleCollider2D>();
            _cameraFollow = _cameraRig.Attach(_player, null);
            if (_streetView != null) _streetView.enabled = false;
            _player.gameObject.SetActive(true);
            _message = "ENDLESS WORLD — terrain streams by 16×16 X/Y chunks. Move right to explore.";
            return;
        }
        DemoWorldBootstrap bootstrap = DemoWorldBootstrap.Create(settings, new Int2(startNodeX, startNodeY));
        _world = bootstrap.World;
        _runModeActive = endlessRunMode;
        _generatedContent = GetComponent<EscapeThe90s.WorldGen.Integration.GeneratedStreetContent>();
        if (_generatedContent == null) _generatedContent = gameObject.AddComponent<EscapeThe90s.WorldGen.Integration.GeneratedStreetContent>();
        _generatedContent.Initialize(_streetView, art, _player, enemyPrefabsByKind);

        Int2 start = bootstrap.StartNode;
        _runOrigin = start;
        BuildMap(start);
        IntersectionExit[] exits = _world.GetIntersection(start);
        if (exits.Length == 0)
        {
            _message = "No street exits at the selected start node.";
            return;
        }
        if (_runModeActive)
        {
            _runPath = new RunPath(_world);
            _runProgress = new RunProgress();
            if (RunPathSelector.TryChooseNextStreet(_world, start, new Int2(int.MinValue, int.MinValue),
                _runOrigin, _world.Seed, 0, null, out IntersectionExit firstRoute))
            {
                EnterStreet(start, firstRoute.Destination);
                return;
            }
            _message = "No forward street is available at the run start.";
            return;
        }
        for (int i = 0; i < exits.Length; i++)
            if (!exits[i].IsSubway) { EnterStreet(start, exits[i].Destination); return; }
        TravelExit(start, exits[0]);
    }

    void Update()
    {
        if (!_demoInitialized)
        {
            TryInitializeAfterGameStarts();
            if (!_demoInitialized) return;
        }
        if (coordinateWorldMode && _coordinateWorld != null)
        {
            if (_bossEncounter != null && _bossEncounter.IsActive) return;
            _coordinateWorld.SetChunkDebugEnabled(_showChunkDebug);
            UpdatePitRecovery();
            UpdateSiegeCoreTrigger();
            return;
        }
        if (_world == null || _currentStreet == null || _player == null) return;
        if (_runModeActive && _currentRunSegment != null &&
            _runPath.TryGetPosition(_currentRunSegment, _player.position.x - _currentStreetBaseX,
                true, out RunProgressPosition runPosition))
        {
            _runProgress.Advance(runPosition);
            _generatedContent.SetDifficultyTier(Mathf.Max(0, Mathf.FloorToInt(_runProgress.GetCurrentDifficulty())));
            RetirePassedRunStreets();
        }
        string prompt = _intersectionController.UpdateStreetPrompt(_world, _currentStreet, _player,
            _entryNode, _destinationNode, _entryX, _destinationX);
        if (prompt != null) _message = prompt;
        if (!_intersectionController.IsAtIntersection) return;

        if (_runModeActive && !_intersectionController.ActiveIntersection.Equals(_currentRunSegment.ExitNode))
        {
            _intersectionController.ResetForStreet();
            return;
        }
        if (_runModeActive) FilterToForwardRunRoutes();
        if (_intersectionController.Exits.Length == 0)
        {
            if (_runModeActive) _message = "No forward routes remain. Run complete.";
            return;
        }

        _intersectionController.SelectBy(ReadVerticalPress());
        if (ConfirmPressed() && _intersectionController.Exits.Length > 0)
            TravelExit(_intersectionController.ActiveIntersection,
                _intersectionController.Exits[_intersectionController.SelectedExit]);
    }

    private void CreateOpeningGate()
    {
        if (_playerBody == null) return;
        var gateObject = new GameObject("Opening checkpoint");
        gateObject.transform.SetParent(transform, false);
        _openingGate = gateObject.AddComponent<ChunkGate>();
        _openingGate.Initialize(_coordinateWorld, _playerBody, settings);
        _openingGate.SetOpen(_openingGateOpen);
    }

    public void SaveCheckpoint()
    {
        if (_coordinateWorld == null || _player == null || (_bossEncounter != null && _bossEncounter.IsActive)) return;
        _coordinateWorld.StreamOnce();
        Vector3 position = _player.position;
        ILevelProgress progress = _coordinateWorld.Progress;
        _stateOwner.Save(new LevelStateMemento(_coordinateWorld.RunSeed, position.x, position.y,
            progress.GetCurrentDistance(), progress.GetCurrentDifficulty(), _safeColumn, IsOpeningGateOpen));
        _checkpointStatus = "Checkpoint saved.";
    }

    public bool LoadCheckpoint()
    {
        if (_coordinateWorld == null || _player == null || (_bossEncounter != null && _bossEncounter.IsActive)) return false;
        if (!_stateOwner.TryLoad(out LevelStateMemento checkpoint))
        {
            _checkpointStatus = "No valid checkpoint.";
            return false;
        }
        bool seedChanged = checkpoint.Seed != _coordinateWorld.RunSeed;
        if (seedChanged) ResetBossProgress();
        _lastBossRoundRolled = Mathf.Max(_lastBossRoundRolled, Mathf.FloorToInt(checkpoint.Distance /
            (EnemyDifficultyStepsPerRound * (float)settings.DistancePerDifficulty)));
        var position = new Vector2(checkpoint.X, checkpoint.Y);
        if (_playerBody != null) _playerBody.position = position;
        _player.position = new Vector3(position.x, position.y, _player.position.z);
        StopPlayer();
        _coordinateWorld.Initialize(settings, art, _player, _playerBody, checkpoint);
        _generatedCoordinateContent.Initialize(_coordinateWorld, art, _player, enemyPrefabsByKind);
        if (_musicPlayer != null) _musicPlayer.SetProfile(_coordinateWorld.Profile);
        if (seedChanged && _openingGate != null)
        {
            _openingGate.gameObject.SetActive(false);
            Destroy(_openingGate.gameObject);
            CreateOpeningGate();
        }
        SetOpeningGateOpen(checkpoint.GateOpen);
        _safeColumn = checkpoint.SafeColumn;
        _coordinateWorld.StreamOnce();
        _checkpointStatus = "Checkpoint loaded.";
        return true;
    }

    void UpdatePitRecovery()
    {
        if (_playerBody == null || !_playerBody.simulated || !_player.gameObject.activeInHierarchy) return;
        Vector2 position = _playerBody.position;
        int column = Mathf.RoundToInt(position.x);
        var profile = _coordinateWorld.Profile;
        float surface = CoordinateTerrainGeometry.SurfaceTopAtCell(profile, column);
        if (position.y < surface - WorldChunkCoord.Size)
        {
            // The last grounded column has support on both sides, away from the lip.
            float spawnY = CoordinateTerrainGeometry.SurfaceTopAtCell(profile, _safeColumn);
            float feetOffset = _playerCollider == null ? 0f : _player.position.y - _playerCollider.bounds.min.y;
            _playerBody.position = new Vector2(_safeColumn, spawnY + feetOffset + 0.5f);
            _player.position = new Vector3(_playerBody.position.x, _playerBody.position.y, _player.position.z);
            StopPlayer();
            _coordinateWorld.StreamOnce();
            return;
        }
        if (column == _safeColumn || _playerCollider == null ||
            Mathf.Abs(_playerCollider.bounds.min.y - surface) > 0.35f ||
            !_playerCollider.IsTouchingLayers(_groundMask)) return;
        if (!profile.IsGapColumn(column) && !profile.IsGapColumn(column - 1) && !profile.IsGapColumn(column + 1))
            _safeColumn = column;
    }
    void TravelExit(Int2 from, IntersectionExit exit)
    {
        if (_intersectionController.IsVirtualIntersection)
        {
            if (exit.IsSubway) TravelToStation(exit.Destination);
            else EnterStreet(from, exit.Destination);
            return;
        }
        if (!exit.IsSubway)
        {
            EnterStreet(from, exit.Destination);
            return;
        }

        TravelToStation(exit.Destination);
    }

    void TravelToStation(Int2 station)
    {
        _intersectionController.ShowVirtualIntersection(_world, station);
        BuildMap(station);
        _message = "Subway to " + station + ". Choose one of its graph exits.";
    }

    void CreatePlayer()
    {
        DemoPlayerRig rig = DemoPlayerRig.Create(transform, player, playerPrefab, demoPlayerSpeed);
        _player = rig.Player;
        _playerBody = rig.Body;
        _ownsPlayer = rig.OwnsPlayer;
        ConfigurePlayerInput(_player);
        _cameraFollow = _cameraRig.Attach(_player, _streetView);
        _streetView.follow = _player;
    }

    void ConfigurePlayerInput(Transform target)
    {
        if (target == null) return;
        PlayerInput input = target.GetComponent<PlayerInput>();
        if (input == null) input = target.gameObject.AddComponent<PlayerInput>();

        if (playerInputActions == null)
        {
            Debug.LogError("WorldNetworkDemo: Assign the InputSystem_Actions asset before starting the scene.", this);
            return;
        }

        input.actions = playerInputActions;
    }
    void EnterStreet(Int2 from, Int2 to)
    {
        _currentStreet = _world.GetStreet(from, to);
        if (_currentStreet == null)
        {
            _message = "That intersection exit has no generated street.";
            return;
        }
        if (_runModeActive && !_runPath.TryAppendStreet(from, to, out _currentRunSegment))
        {
            _message = "The selected street could not be added to the forward run.";
            return;
        }
        if (_runModeActive)
        {
            if (_currentRunSegment.Index == 0)
            {
                _currentStreetBaseX = _streetView.transform.position.x;
            }
            else
            {
                RunPathStreet previousSegment = _runPath.GetStreet(_currentRunSegment.Index - 1);
                _currentStreetBaseX += previousSegment.Street.Layout.ChunkCount *
                    WorldConstants.ChunkWidthCells - 14f;
                _streetView = CreateRunStreetView(_currentStreetBaseX);
            }
        }
        _entryNode = from;
        _destinationNode = to;
        _intersectionController.ResetForStreet();
        bool reverse = !_runModeActive && from.Equals(_currentStreet.Edge.B);
        float width = _currentStreet.Layout.ChunkCount * WorldConstants.ChunkWidthCells;
        _entryX = _currentStreetBaseX + (reverse ? width - 7f : 7f);
        _destinationX = _currentStreetBaseX + (reverse ? 7f : width - 7f);
        _player.position = new Vector3(_entryX, 3f, 0f);
        StopPlayer();
        if (_runModeActive)
        {
            _streetView.transform.position = new Vector3(_currentStreetBaseX,
                _streetView.transform.position.y, _streetView.transform.position.z);
            _runStreetViews.Add(_streetView);
            _runStreetEndXs.Add(_currentStreetBaseX + width);
        }
        // StreetView owns and destroys registered enemies when it rebuilds the old street.
        _streetView.follow = _player;
        _streetView.enabled = true;
        int runDifficultyTier = _runModeActive
            ? Mathf.Max(0, Mathf.FloorToInt(_runProgress.GetCurrentDifficulty()))
            : -1;
        _generatedContent.BindStreet(_streetView, _currentStreet, reverse, runDifficultyTier);
        _streetView.ShowWorldStreet(_currentStreet, reverse);
        _mapCenter = from;
        BuildMap(from);
        _message = "Walk to the far end of the street to reach the next intersection.";
        if (_runModeActive)
            _message = "FORWARD RUN — keep moving to the far end and choose a route.";
        if (_cameraFollow != null) _cameraFollow.street = _streetView;
        _player.gameObject.SetActive(true);
    }

    StreetView CreateRunStreetView(float worldX)
    {
        var streetObject = new GameObject("Run Street " + _runPath.StreetCount);
        streetObject.transform.SetParent(transform, false);
        streetObject.transform.position = new Vector3(worldX, 0f, 0f);
        StreetView view = streetObject.AddComponent<StreetView>();
        view.settings = settings;
        view.art = art;
        view.follow = _player;
        view.loadRadiusChunks = _streetView.loadRadiusChunks;
        view.setupCamera = false;
        return view;
    }

    void RetirePassedRunStreets()
    {
        for (int i = _runStreetViews.Count - 1; i >= 0; i--)
        {
            StreetView view = _runStreetViews[i];
            if (view == null || view == _streetView) continue;
            float unloadAfterX = _runStreetEndXs[i] +
                (view.loadRadiusChunks + 1) * WorldConstants.ChunkWidthCells;
            if (_player.position.x <= unloadAfterX) continue;
            if (Application.isPlaying) Destroy(view.gameObject);
            else DestroyImmediate(view.gameObject);
            _runStreetViews.RemoveAt(i);
            _runStreetEndXs.RemoveAt(i);
        }
    }

    void FilterToForwardRunRoutes()
    {
        int recentCount = Mathf.Min(4, _runPath.StreetCount);
        var recentIds = new StableId[recentCount];
        for (int i = 0; i < recentCount; i++)
            recentIds[i] = _runPath.GetStreet(_runPath.StreetCount - 1 - i).Street.Request.Id;

        IntersectionExit[] routes = RunPathSelector.GetCandidates(_world,
            _intersectionController.ActiveIntersection, _currentRunSegment.EntryNode,
            _runOrigin, recentIds);
        RunPathSelector.TryChooseNextStreet(_world, _intersectionController.ActiveIntersection,
            _currentRunSegment.EntryNode, _runOrigin, _world.Seed, _runPath.StreetCount,
            recentIds, out IntersectionExit preferred);
        _intersectionController.ReplaceExits(routes, preferred.StreetId);
    }

    void BuildMap(Int2 center)
    {
        _mapEdges.Clear(); _mapArcades.Clear(); _mapStations.Clear();
        Int2 centerRegion = _world.Regions.RegionAt(center);
        var edgeIds = new HashSet<StableId>();
        var arcades = new HashSet<Int2>();
        var stations = new HashSet<Int2>();
        for (int y = centerRegion.Y - mapRadiusRegions; y <= centerRegion.Y + mapRadiusRegions; y++)
            for (int x = centerRegion.X - mapRadiusRegions; x <= centerRegion.X + mapRadiusRegions; x++)
            {
                RegionStreets streets = _world.Regions.GetStreets(new Int2(x, y));
                foreach (StreetEdge edge in streets.Edges)
                    if (edgeIds.Add(edge.Id)) _mapEdges.Add(edge);
                foreach (Int2 node in streets.ArcadeNodes) arcades.Add(node);
                foreach (Int2 node in streets.SubwayNodes) stations.Add(node);
            }
        _mapArcades.AddRange(arcades);
        _mapStations.AddRange(stations);
        _mapCenter = center;
        _mapReady = true;
    }

    Int2 FindMapPlayerPoint()
    {
        if (_intersectionController.IsVirtualIntersection) return _mapCenter;
        if (_currentStreet == null || _player == null) return _mapCenter;
        float t = Mathf.InverseLerp(_entryX, _destinationX, _player.position.x);
        return new Int2(Mathf.RoundToInt(Mathf.Lerp(_entryNode.X, _destinationNode.X, t)),
                        Mathf.RoundToInt(Mathf.Lerp(_entryNode.Y, _destinationNode.Y, t)));
    }

    void OnGUI()
    {
        if (coordinateWorldMode && _coordinateWorld != null)
        {
            if (_bossEncounter != null && _bossEncounter.IsActive) return;
            GUILayout.BeginArea(new Rect(12, 12, 380, 210), GUI.skin.box);
            GUILayout.Label("ESCAPE THE 90s  /  ENDLESS WORLD");
            GUILayout.Label("Coordinate chunks: 16×16 tiles   Loaded: " + _coordinateWorld.LoadedChunkCount);
            GUILayout.Label("Move with A/D    Jump with Space");
            if (_openingGate != null && !_openingGate.IsOpen)
                GUILayout.Label("Jump into the turquoise switch to open the red gate.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save checkpoint")) SaveCheckpoint();
            if (GUILayout.Button("Load checkpoint")) LoadCheckpoint();
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(_bossStatus)) GUILayout.Label(_bossStatus);
            if (!string.IsNullOrEmpty(_checkpointStatus)) GUILayout.Label(_checkpointStatus);
            GUILayout.EndArea();
            return;
        }
        if (_world == null) return;
        _mapOverlay.Draw(_mapEdges, _mapArcades, _mapStations, _mapCenter, mapRadiusRegions, _currentStreet, FindMapPlayerPoint(), _mapReady);
        GUILayout.BeginArea(new Rect(12, 12, 365, 155), GUI.skin.box);
        GUILayout.Label("ESCAPE THE 90s  /  STREET NETWORK");
        if (_runModeActive)
        {
            GUILayout.Label("ENDLESS RUN   Streets " + _runPath.StreetCount +
                "   Distance " + Mathf.FloorToInt((float)_runProgress.GetCurrentDistanceInCells()) + " cells");
            GUILayout.Label("Enemy tier " + (Mathf.FloorToInt(_runProgress.GetCurrentDifficulty()) + 1));
        }
        if (_currentStreet != null)
        {
            BiomeRules rules = settings.GetRules()[_currentStreet.Layout.Biome];
            GUILayout.Label("Street biome: " + rules.Name + "    chunks: " + _currentStreet.Layout.ChunkCount);
            GUILayout.Label("Buildings: " + BuildingSummary(_currentStreet.Layout));
        }
        GUILayout.Label("Walk " + (_destinationX < _entryX ? "←" : "→") + " with A/D     Space jump");
        if (_intersectionController.IsAtIntersection)
            GUILayout.Label("At " + _intersectionController.ActiveIntersection + " — pick an exit in the route graph.");
        else if (!string.IsNullOrEmpty(_message)) GUILayout.Label(_message);
        GUILayout.EndArea();
        if (_intersectionController.IsAtIntersection) _intersectionController.Select(_routeChooser.Draw(_intersectionController.ActiveIntersection, _intersectionController.Exits, _intersectionController.SelectedExit));
    }

    static string BuildingSummary(StreetLayout layout)
    {
        var counts = new Dictionary<BuildingType, int>();
        foreach (ChunkData chunk in layout.Chunks)
        {
            if (chunk.Building == BuildingType.None) continue;
            int count;
            counts.TryGetValue(chunk.Building, out count);
            counts[chunk.Building] = count + 1;
        }
        if (counts.Count == 0) return "none";
        var parts = new List<string>();
        foreach (KeyValuePair<BuildingType, int> pair in counts) parts.Add(pair.Key + " ×" + pair.Value);
        return string.Join(", ", parts.ToArray());
    }

    void StopPlayer()
    {
        if (_playerBody == null) return;
#if UNITY_6000_0_OR_NEWER
        _playerBody.linearVelocity = Vector2.zero;
#else
        _playerBody.velocity = Vector2.zero;
#endif
    }

    static int ReadVerticalPress()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null) return 0;
        if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) return -1;
        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) return 1;
#else
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) return -1;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return 1;
#endif
        return 0;
    }

    static bool ConfirmPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E);
#endif
    }

    void OnDestroy()
    {
        if (_gameState != null) _gameState.OnStateTypeChanged -= HandleBossRunReset;
        if (_bossEncounter != null) _bossEncounter.OnEncounterEnded -= HandleBossEnded;
        if (_generatedContent != null) _generatedContent.Dispose();
        if (_generatedCoordinateContent != null) _generatedCoordinateContent.Dispose();
        if (_ownsPlayer && _player != null)
        {
            if (Application.isPlaying) Destroy(_player.gameObject);
            else DestroyImmediate(_player.gameObject);
        }
    }
}
}
