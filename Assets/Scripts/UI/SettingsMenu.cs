using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    private const string VolumeKey = "MasterVolume";
    private const string FullscreenKey = "Fullscreen";
    private const string QualityKey = "QualityLevel";

    [Header("Settings Controls")]
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private Toggle _fullscreenToggle;
    [SerializeField] private TMP_Dropdown _qualityDropdown;

    private void Start()
    {
        FillQualityDropdown();
        LoadSettings();

        _volumeSlider.onValueChanged.AddListener(SetVolume);
        _fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        _qualityDropdown.onValueChanged.AddListener(SetQuality);
    }

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VolumeKey, volume);
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt(FullscreenKey, isFullscreen ? 1 : 0);
    }

    public void SetQuality(int qualityIndex)
    {
        QualitySettings.SetQualityLevel(qualityIndex);
        PlayerPrefs.SetInt(QualityKey, qualityIndex);
    }

    private void FillQualityDropdown()
    {
        _qualityDropdown.ClearOptions();
        _qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
    }

    private void LoadSettings()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        bool isFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        int quality = PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel());

        _volumeSlider.SetValueWithoutNotify(volume);
        _fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);
        _qualityDropdown.SetValueWithoutNotify(quality);

        SetVolume(volume);
        SetFullscreen(isFullscreen);
        SetQuality(quality);
    }
}