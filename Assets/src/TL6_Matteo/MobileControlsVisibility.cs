using UnityEngine;
using EscapeThe90s.Contracts;
using EscapeThe90s.Infrastructure.Unity;

public class MobileControlsVisibility : DependencyBehaviour,
    IDependent<IGameState>
{
    [SerializeField] private GameObject _mobileControls;
    [SerializeField] private bool _forceMobileControls;

    private IGameState _gameState;
    private bool _isListening;

    public void Inject(IGameState gameState)
    {
        StopListening();
        _gameState = gameState;

        if (IsInitialized && isActiveAndEnabled)
            StartListening();
    }

    protected override void Awake()
    {
        base.Awake();

        if (_mobileControls != null)
            _mobileControls.SetActive(false);
    }

    protected override void OnSetupComplete()
    {
        StartListening();
    }

    protected override void OnEnabledAfterInitialization()
    {
        StartListening();
    }

    protected override void OnDisabledAfterInitialization()
    {
        StopListening();

        if (_mobileControls != null)
            _mobileControls.SetActive(false);
    }

    private void StartListening()
    {
        if (_gameState == null || _isListening)
            return;

        _gameState.OnStateTypeChanged += HandleStateChanged;
        _isListening = true;

        RefreshVisibility();
    }

    private void StopListening()
    {
        if (_gameState == null || !_isListening)
            return;

        _gameState.OnStateTypeChanged -= HandleStateChanged;
        _isListening = false;
    }

    private void HandleStateChanged(GameStateChange change)
    {
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        if (_mobileControls == null)
            return;

        bool isMobile =
            _forceMobileControls ||
            MobileDeviceDetector.IsMobile();

        bool shouldShow =
            isMobile &&
            _gameState != null &&
            _gameState.CurrentStateType == GameStateType.Playing;

        _mobileControls.SetActive(shouldShow);
    }

    public void PauseGame()
    {
        _gameState.RequestPause();
    }
}