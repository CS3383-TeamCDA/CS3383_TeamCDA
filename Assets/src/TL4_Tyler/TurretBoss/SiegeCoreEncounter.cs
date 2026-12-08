using System;
using EscapeThe90s.Contracts;
using UnityEngine;

public sealed class SiegeCoreEncounter : MonoBehaviour, IBossEncounter,
    IDependent<IGameState>, IDependent<IMetaProgressionManager>
{
    // Keep the arena above the streamed street, with its original horizontal bounds.
    private const float FloorY = 256f;
    private const float BossStartX = 6.5f;
    private const float BossVisualScale = 0.65f;
    private static readonly Vector2 PlantedBodySize = new Vector2(2.8f, 2.5f);

    [SerializeField] private TurretBossController bossPrefab;
    [SerializeField] private TurretBossVisualRig visualPrefab;
    [SerializeField] private TurretBossVfxSet attackVfx;

    private IGameState gameState;
    private IMetaProgressionManager progression;
    private GameObject arena;
    private TurretBossController boss;
    private PlayerHealth player;
    private Rigidbody2D playerBody;
    private Camera arenaCamera;
    private Vector3 returnPosition;
    private Vector3 cameraPosition;
    private float cameraSize;
    private Sprite square;
    private ulong encounterId;
    private bool pendingVictory;

    public bool IsActive => arena != null;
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
        if (!isActiveAndEnabled || IsActive || bossPrefab == null || request.Level < 1 ||
            gameState == null || gameState.CurrentStateType != GameStateType.Playing) return false;

        var target = GameObject.FindWithTag("Player");
        var camera = Camera.main;
        if (target == null || camera == null || !target.TryGetComponent(out PlayerHealth health) ||
            health.IsDead || !target.TryGetComponent(out Rigidbody2D body)) return false;

        player = health;
        playerBody = body;
        arenaCamera = camera;
        encounterId = request.EncounterId;
        returnPosition = target.transform.position;
        cameraPosition = camera.transform.position;
        cameraSize = camera.orthographicSize;

        if (square == null)
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width,
                Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);

        arena = new GameObject("Siege Core Arena");
        arena.transform.SetParent(transform, false);
        AddBoundary("Arena floor", new Vector2(0f, -.5f), new Vector2(22f, 1f), new Color(.2f, .16f, .35f));
        AddBoundary("Left wall", new Vector2(-10.5f, 6f), new Vector2(.5f, 12f), new Color(.1f, .1f, .2f));
        AddBoundary("Right wall", new Vector2(10.5f, 6f), new Vector2(.5f, 12f), new Color(.1f, .1f, .2f));

        MovePlayer(new Vector3(-5f, FloorY + 1.5f, returnPosition.z));
        camera.transform.position = new Vector3(0f, FloorY + 2.5f, cameraPosition.z);
        camera.orthographicSize = Mathf.Max(6.5f, 11f / camera.aspect);

        var field = arena.AddComponent<TurretBossAttackField>();
        field.Initialize(player, square, FloorY);
        field.ConfigureVfx(attackVfx);
        boss = Instantiate(bossPrefab, new Vector3(BossStartX, FloorY + .1f, 0f), Quaternion.identity, arena.transform);
        boss.Begin(player.transform, field, request.Level, request.Seed);
        boss.gameObject.AddComponent<TurretBossBodyCollision>().Initialize(boss, player, FloorY, PlantedBodySize);
        var hud = arena.AddComponent<TurretBossHUD>();
        if (visualPrefab != null)
        {
            var rig = Instantiate(visualPrefab, new Vector3(BossStartX, FloorY, 0f), Quaternion.identity, arena.transform);
            arena.AddComponent<TurretBossCombatVisuals>().Initialize(boss, rig, field, FloorY, BossVisualScale);
            hud.Bind(boss, rig.BossPortrait);
            hud.SetPortraitOverlay(rig.BossPortraitBarrel);
        }
        else
        {
            hud.Bind(boss, null);
        }

        boss.Defeated += HandleDefeat;
        player.OnPlayerDied += Cancel;
        return true;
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

    private void HandleDefeat(EnemyBase enemy) { pendingVictory = true; }

    private void LateUpdate()
    {
        if (!IsActive) return;
        if (pendingVictory) End(BossEncounterOutcome.Defeated);
        else if (boss == null || player == null) End(BossEncounterOutcome.Despawned);
    }

    private void HandleStateChanged(GameStateChange change)
    {
        if (change.IsNewRun || (change.Current != GameStateType.Playing && change.Current != GameStateType.Paused))
            Cancel();
    }

    public void Cancel() { End(BossEncounterOutcome.Cancelled); }

    private void End(BossEncounterOutcome outcome)
    {
        if (!IsActive) return;
        pendingVictory = false;
        if (player != null) player.OnPlayerDied -= Cancel;
        if (boss != null) boss.Defeated -= HandleDefeat;
        int score = outcome == BossEncounterOutcome.Defeated && boss != null ? boss.ScoreValue : 0;
        int coins = outcome == BossEncounterOutcome.Defeated && boss != null ? boss.CoinReward : 0;
        arena.SetActive(false);
        Destroy(arena);
        arena = null;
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
