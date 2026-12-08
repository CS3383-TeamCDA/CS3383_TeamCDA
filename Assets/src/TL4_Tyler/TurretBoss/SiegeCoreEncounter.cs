using System;
using System.Collections;
using EscapeThe90s.Contracts;
using UnityEngine;

public sealed class SiegeCoreEncounter : MonoBehaviour, IBossEncounter,
    IDependent<IGameState>, IDependent<IMetaProgressionManager>
{
    // Keep the arena above the streamed street, with its original horizontal bounds.
    private const float FloorY = 256f;
    private const float BossStartX = 6.5f;
    private const float BossVisualScale = 0.65f;
    private const float ArenaPlayerScale = 0.66f;
    private const float ArenaCameraHeight = 2.9f;
    private const float ArenaCameraHalfWidth = 11f;
    private const float ArenaBeamHeightMultiplier = 1.2f;
    private const float ArenaJumpHeightMultiplier = 1.6f;
    private const float WipeSeconds = 0.52f;
    private const float VictoryHoldSeconds = 3f;
    private const string MenuMusicPath = "Audio/MenuMusic";
    private static readonly Vector2 PlantedBodySize = new Vector2(2.8f, 2.5f);

    [SerializeField] private TurretBossController bossPrefab;
    [SerializeField] private TurretBossVisualRig visualPrefab;
    [SerializeField] private TurretBossVfxSet attackVfx;
    [SerializeField] private GameObject[] reinforcementPrefabs;

    private IGameState gameState;
    private IMetaProgressionManager progression;
    private GameObject arena;
    private TurretBossController boss;
    private Transform reinforcementRoot;
    private System.Random reinforcementRandom;
    private int reinforcementCount;
    private int reinforcementLevel;
    private PlayerHealth player;
    private Rigidbody2D playerBody;
    private PlayerControllerTL6 playerMovement;
    private float returnMovementScale;
    private float returnJumpHeightTuning;
    private Camera arenaCamera;
    private Vector3 returnPosition;
    private Vector3 returnScale;
    private Vector3 cameraPosition;
    private float cameraSize;
    private Sprite square;
    private ulong encounterId;
    private bool pendingVictory;
    private bool entering;
    private Coroutine transition;
    private float wipeCoverage;
    private bool wipeClosing;

    public bool IsActive => entering || arena != null;
    public event Action<BossEncounterResult> OnEncounterEnded;

    public void Inject(IGameState dependency)
    {
        if (gameState != null) gameState.OnStateTypeChanged -= HandleStateChanged;
        gameState = dependency;
        gameState.OnStateTypeChanged += HandleStateChanged;
    }

    public void Inject(IMetaProgressionManager dependency) { progression = dependency; }

    public bool TryStart(BossEncounterRequest request)
    {
        if (!isActiveAndEnabled || IsActive || transition != null || bossPrefab == null || request.Level < 1 ||
            gameState == null || gameState.CurrentStateType != GameStateType.Playing) return false;

        var target = GameObject.FindWithTag("Player");
        var camera = Camera.main;
        if (target == null || camera == null || !target.TryGetComponent(out PlayerHealth health) ||
            health.IsDead || !target.TryGetComponent(out Rigidbody2D body)) return false;

        player = health;
        playerBody = body;
        playerMovement = target.GetComponent<PlayerControllerTL6>();
        arenaCamera = camera;
        encounterId = request.EncounterId;
        returnPosition = target.transform.position;
        returnScale = target.transform.localScale;
        cameraPosition = camera.transform.position;
        cameraSize = camera.orthographicSize;
        entering = true;
        transition = StartCoroutine(EnterWithWipe(request));
        return true;
    }

    private IEnumerator EnterWithWipe(BossEncounterRequest request)
    {
        yield return Wipe(closing: true);
        GameStateType state = gameState.CurrentStateType;
        if (player != null && !player.IsDead && playerBody != null && arenaCamera != null &&
            (state == GameStateType.Playing || state == GameStateType.Paused))
        {
            BuildArena(request);
        }
        else
        {
            OnEncounterEnded?.Invoke(new BossEncounterResult(encounterId, BossEncounterOutcome.Cancelled, 0, 0));
        }
        entering = false;
        yield return Wipe(closing: false);
        transition = null;
    }

    private void BuildArena(BossEncounterRequest request)
    {
        if (square == null)
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width,
                Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);

        arena = new GameObject("Siege Core Arena");
        arena.transform.SetParent(transform, false);
        AddBoundary("Arena floor", new Vector2(0f, -1.5f), new Vector2(22f, 3f), new Color(.2f, .16f, .35f));
        AddBoundary("Left wall", new Vector2(-10.5f, 6f), new Vector2(.5f, 12f), new Color(.1f, .1f, .2f));
        AddBoundary("Right wall", new Vector2(10.5f, 6f), new Vector2(.5f, 12f), new Color(.1f, .1f, .2f));

        playerBody.transform.localScale = returnScale * ArenaPlayerScale;
        if (playerMovement != null)
        {
            returnMovementScale = playerMovement.MovementScale;
            returnJumpHeightTuning = playerMovement.JumpHeightTuning;
            playerMovement.JumpHeightTuning *= ArenaJumpHeightMultiplier;
            playerMovement.SetMovementScale(returnMovementScale * ArenaPlayerScale);
        }
        MovePlayer(new Vector3(-5f, FloorY + .5f, returnPosition.z));

        var field = arena.AddComponent<TurretBossAttackField>();
        field.Initialize(player, square, FloorY);
        field.ConfigureVfx(attackVfx);
        field.BeamHeightMultiplier = ArenaBeamHeightMultiplier;
        boss = Instantiate(bossPrefab, new Vector3(BossStartX, FloorY + .1f, 0f), Quaternion.identity, arena.transform);
        boss.Begin(player.transform, field, request.Level, request.Seed, startMobile: request.EncounterNumber > 1);
        reinforcementCount = Mathf.Max(0, request.EncounterNumber - 2);
        reinforcementLevel = request.Level;
        if (reinforcementCount > 0 && reinforcementPrefabs != null && reinforcementPrefabs.Length > 0)
        {
            reinforcementRandom = new System.Random(request.Seed);
            reinforcementRoot = new GameObject("Siege Core Reinforcements").transform;
            reinforcementRoot.SetParent(arena.transform, false);
            boss.CoreOpened += DropReinforcements;
        }
        var bodyCollision = boss.gameObject.AddComponent<TurretBossBodyCollision>();
        bodyCollision.Initialize(boss, player, FloorY, PlantedBodySize, field.ChargeClearanceHeight);
        var hud = arena.AddComponent<TurretBossHUD>();
        if (visualPrefab != null)
        {
            var rig = Instantiate(visualPrefab, new Vector3(BossStartX, FloorY, 0f), Quaternion.identity, arena.transform);
            arena.AddComponent<TurretBossCombatVisuals>().Initialize(boss, rig, field, FloorY, BossVisualScale);
            int projectileLayer = LayerMask.NameToLayer("PlayerProjectile");
            if (projectileLayer >= 0 && rig.AttachProjectileHitboxes(boss, 1 << projectileLayer))
                bodyCollision.Shape.excludeLayers |= 1 << projectileLayer;
            hud.Bind(boss, rig.BossPortrait);
            hud.SetPortraitOverlay(rig.BossPortraitBarrel);
        }
        else
        {
            hud.Bind(boss, null);
        }

        FrameArena();
        boss.Defeated += HandleDefeat;
        player.OnPlayerDied += Cancel;
        AudioClip menuMusic = Resources.Load<AudioClip>(MenuMusicPath);
        if (menuMusic != null)
        {
            var source = arena.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = menuMusic;
            source.volume = 0.5f;
            source.loop = true;
            source.Play();
        }
    }

    private void AddBoundary(string label, Vector2 center, Vector2 size, Color color)
    {
        var block = new GameObject(label);
        block.layer = LayerMask.NameToLayer("Ground");
        block.transform.SetParent(arena.transform);
        block.transform.position = center + Vector2.up * FloorY;
        block.transform.localScale = size;
        var renderer = block.AddComponent<SpriteRenderer>();
        renderer.sprite = square;
        renderer.color = color;
        block.AddComponent<BoxCollider2D>();
    }

    private void MovePlayer(Vector3 position)
    {
        if (playerBody == null) return;
        playerBody.linearVelocity = Vector2.zero;
        playerBody.position = position;
        playerBody.transform.position = position;
    }

    private void FrameArena()
    {
        arenaCamera.orthographicSize = Mathf.Max(5.2f, ArenaCameraHalfWidth / arenaCamera.aspect);
        arenaCamera.transform.position = new Vector3(0f, FloorY + ArenaCameraHeight, cameraPosition.z);
    }

    private void DropReinforcements()
    {
        for (int index = 0; index < reinforcementCount; index++)
        {
            GameObject prefab = reinforcementPrefabs[reinforcementRandom.Next(reinforcementPrefabs.Length)];
            if (prefab == null) continue;

            float x = Mathf.Lerp(-8f, 8f, (index + 0.5f) / reinforcementCount);
            var drop = Instantiate(prefab, new Vector3(x, FloorY + 4.5f, 0f), Quaternion.identity, reinforcementRoot);
            if (!drop.TryGetComponent(out EnemyBase enemy))
            {
                Destroy(drop);
                continue;
            }

            enemy.SetLevel(reinforcementLevel);
            switch (enemy)
            {
                case GroundEnemy ground: ground.SetTarget(player.transform); break;
                case FlyingEnemy flying: flying.SetTarget(player.transform); break;
                case TurretHazard turret: turret.SetTarget(player.transform); break;
            }
        }
    }

    private void HandleDefeat(EnemyBase enemy)
    {
        pendingVictory = true;
        if (reinforcementRoot != null) reinforcementRoot.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (arena == null || transition != null) return;
        if (pendingVictory) transition = StartCoroutine(ExitWithWipe(BossEncounterOutcome.Defeated));
        else if (boss == null || player == null)
            transition = StartCoroutine(ExitWithWipe(BossEncounterOutcome.Despawned));
    }

    private void HandleStateChanged(GameStateChange change)
    {
        if (change.IsNewRun || (change.Current != GameStateType.Playing && change.Current != GameStateType.Paused))
            Cancel();
    }

    private IEnumerator ExitWithWipe(BossEncounterOutcome outcome)
    {
        if (outcome == BossEncounterOutcome.Defeated)
            yield return new WaitForSeconds(VictoryHoldSeconds);

        yield return Wipe(closing: true);
        End(outcome);
        yield return Wipe(closing: false);
        transition = null;
    }

    private IEnumerator Wipe(bool closing)
    {
        wipeClosing = closing;
        float elapsed = 0f;
        while (elapsed < WipeSeconds)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / WipeSeconds);
            wipeCoverage = closing ? progress : 1f - progress;
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        wipeCoverage = closing ? 1f : 0f;
        if (closing) yield return null;
    }

    private void OnGUI()
    {
        if (wipeCoverage <= 0f || Event.current.type != EventType.Repaint) return;
        int depth = GUI.depth;
        Color color = GUI.color;
        GUI.depth = -10000;
        float width = Screen.width * wipeCoverage;
        float left = wipeClosing ? 0f : Screen.width - width;
        GUI.color = new Color(.025f, .02f, .06f);
        GUI.DrawTexture(new Rect(left, 0f, width, Screen.height), Texture2D.whiteTexture);
        if (wipeCoverage < 1f)
        {
            GUI.color = new Color(.95f, .08f, .44f);
            float edge = wipeClosing ? Mathf.Max(0f, width - 3f) : left;
            GUI.DrawTexture(new Rect(edge, 0f, 3f, Screen.height), Texture2D.whiteTexture);
        }
        GUI.color = color;
        GUI.depth = depth;
    }

    public void Cancel()
    {
        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
        }
        wipeCoverage = 0f;
        bool wasEntering = entering;
        entering = false;
        if (arena != null) End(BossEncounterOutcome.Cancelled);
        else if (wasEntering)
            OnEncounterEnded?.Invoke(new BossEncounterResult(encounterId, BossEncounterOutcome.Cancelled, 0, 0));
    }

    private void End(BossEncounterOutcome outcome)
    {
        if (arena == null) return;
        pendingVictory = false;
        if (player != null) player.OnPlayerDied -= Cancel;
        if (boss != null)
        {
            boss.Defeated -= HandleDefeat;
            boss.CoreOpened -= DropReinforcements;
        }
        reinforcementRoot = null;
        int score = outcome == BossEncounterOutcome.Defeated && boss != null ? boss.ScoreValue : 0;
        int coins = outcome == BossEncounterOutcome.Defeated && boss != null ? boss.CoinReward : 0;
        arena.SetActive(false);
        Destroy(arena);
        arena = null;
        if (playerBody != null) playerBody.transform.localScale = returnScale;
        if (playerMovement != null)
        {
            playerMovement.JumpHeightTuning = returnJumpHeightTuning;
            playerMovement.SetMovementScale(returnMovementScale);
        }
        MovePlayer(returnPosition);
        if (arenaCamera != null)
        {
            arenaCamera.transform.position = cameraPosition;
            arenaCamera.orthographicSize = cameraSize;
        }
        if (coins > 0) progression?.AddCurrency(coins);
        OnEncounterEnded?.Invoke(new BossEncounterResult(encounterId, outcome, score, coins));
    }

    private void OnDisable() { Cancel(); }

    private void OnDestroy()
    {
        if (gameState != null) gameState.OnStateTypeChanged -= HandleStateChanged;
        if (square != null) Destroy(square);
    }
}
