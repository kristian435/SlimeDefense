using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("UI-paneelit")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject SettingsPanel;

    [Header("Ääniasetukset")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private float volumeStep = 0.1f;

    private const string MasterVolumeKey = "MasterVolume";
    private float savedVolume = 1f;
    private void Start()
    {
        Time.timeScale = 1.0f;
        float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        AudioListener.volume = volume;
        savedVolume = volume > 0.001f ? volume : 1f;

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(volume);
        }

        if (SettingsPanel != null)
        {
            SettingsPanel.SetActive(false);
        }
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }
    }
    public void PlayGame()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("GameScene");
    }
    public void OpenSettings()
    {
        if (SettingsPanel != null)
        {
            SettingsPanel.SetActive(true);
        }
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }
    }
    public void CloseSettings()
    {
        if (SettingsPanel != null)
        {
            SettingsPanel.SetActive(false);
        }
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }
    }
    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    public void OnVolumeSliderChanged(float value)
    {
        ApplyVolume(value, updateSlider: false);
    }

    public void MuteAudio()
    {
        if (AudioListener.volume > 0.001f)
        {
            savedVolume = AudioListener.volume;
        }
        ApplyVolume(0f, updateSlider: true);
    }

    public void UnmuteAudio()
    {
        float restore = savedVolume > 0.001f ? savedVolume : 1f;
        ApplyVolume(restore, updateSlider: true);
    }

    public void ToggleMuteAudio()
    {
        if (AudioListener.volume <= 0.001f)
        {
            UnmuteAudio();
        }
        else
        {
            MuteAudio();
        }
    }

    public void IncreaseVolume()
    {
        ApplyVolume(AudioListener.volume + volumeStep, updateSlider: true);
    }

    public void DecreaseVolume()
    {
        ApplyVolume(AudioListener.volume - volumeStep, updateSlider: true);
    }

    private void ApplyVolume(float newVolume, bool updateSlider)
    {
        float clamped = Mathf.Clamp01(newVolume);
        AudioListener.volume = clamped;

        if (clamped > 0.001f)
        {
            savedVolume = clamped;
        }

        PlayerPrefs.SetFloat(MasterVolumeKey, clamped);
        PlayerPrefs.Save();

        if (updateSlider && volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(clamped);
        }
    }
}
