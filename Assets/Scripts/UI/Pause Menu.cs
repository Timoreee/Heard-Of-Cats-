using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("References")]
    [Tooltip("The cat's input script. Leave empty to find it automatically.")]
    [SerializeField] private PlayerManager _input;
    [Tooltip("The panel holding Resume / Options / Quit.")]
    [SerializeField] private GameObject _pausePanel;
    [Tooltip("The panel holding Controls / Accessibility / Video / Audio.")]
    [SerializeField] private GameObject _optionsPanel;

    [Header("Pause Menu Buttons")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _optionsButton;
    [SerializeField] private Button _quitButton;

    [Header("Options Menu Buttons")]
    [SerializeField] private Button _controlsButton;
    [SerializeField] private Button _accessibilityButton;
    [SerializeField] private Button _videoButton;
    [SerializeField] private Button _audioButton;
    [Tooltip("Goes back from Options to the pause menu. Escape / controller Start does the same.")]
    [SerializeField] private Button _backButton;

    private float _timeScaleBeforePause = 1f;

    private void Awake()
    {
        if (_input == null) _input = FindAnyObjectByType<PlayerManager>();

        // Hook up every button here, so nothing needs setting up in each button's OnClick list.
        AddClick(_resumeButton, Resume);
        AddClick(_optionsButton, ShowOptionsMenu);
        AddClick(_quitButton, Quit);

        // Placeholders: these will open their own screens later.
        AddClick(_controlsButton, () => Debug.Log("Controls options: coming soon"));
        AddClick(_accessibilityButton, () => Debug.Log("Accessibility options: coming soon"));
        AddClick(_videoButton, () => Debug.Log("Video options: coming soon"));
        AddClick(_audioButton, () => Debug.Log("Audio options: coming soon"));
        AddClick(_backButton, ShowPauseMenu);

        HideAllPanels();
        IsPaused = false;
    }

    private void OnEnable()
    {
        if (_input != null) _input.OnPausePressed += HandlePausePressed;
    }

    private void OnDisable()
    {
        if (_input != null) _input.OnPausePressed -= HandlePausePressed;
    }

    private void OnDestroy()
    {
        if (!IsPaused) return;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;
    }

    private void Update()
    {
        if (!IsPaused || EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject != null) return;

        SelectButton(_optionsPanel != null && _optionsPanel.activeSelf ? _controlsButton : _resumeButton);
    }

    private void HandlePausePressed()
    {
        if (!IsPaused) Pause();
        else if (_optionsPanel != null && _optionsPanel.activeSelf) ShowPauseMenu();
        else Resume();
    }


    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;

        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;

        AudioListener.pause = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowPauseMenu();
    }

    public void Resume()
    {
        if (!IsPaused) return;

        HideAllPanels();

        Time.timeScale = _timeScaleBeforePause > 0f ? _timeScaleBeforePause : 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        IsPaused = false;
    }

    private void ShowPauseMenu()
    {
        SetActive(_pausePanel, true);
        SetActive(_optionsPanel, false);
        SelectButton(_resumeButton);
    }

    private void ShowOptionsMenu()
    {
        SetActive(_pausePanel, false);
        SetActive(_optionsPanel, true);
        SelectButton(_controlsButton);
    }

    private void HideAllPanels()
    {
        SetActive(_pausePanel, false);
        SetActive(_optionsPanel, false);
    }

    private void Quit()
    {
        Debug.Log("Quit pressed (not done up yet)");
    }


    private static void SelectButton(Button button)
    {
        if (button == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static void AddClick(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private static void SetActive(GameObject panel, bool active)
    {
        if (panel != null) panel.SetActive(active);
    }
}

