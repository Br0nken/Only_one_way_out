using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown fullscreenDropdown;
    [SerializeField] private Slider volumeSlider;

    [SerializeField] private GameObject panel;

    private Resolution[] resolutions;

    private void Awake()
    {
        Debug.Log($"[Settings] Awake START - scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");

        SetupResolutions();
        SetupFullscreen();
        SetupVolume();

        Debug.Log($"[Settings] Awake - hiding panel");
        panel.SetActive(false);

        Debug.Log($"[Settings] Awake END");
    }

    private void SetupResolutions()
    {
        Debug.Log($"[Settings] SetupResolutions");
        resolutions = Screen.resolutions;

        resolutionDropdown.ClearOptions();

        List<string> options = new List<string>();
        int currentIndex = 0;

        for (int i = 0; i < resolutions.Length; i++)
        {
            string option = resolutions[i].width + " x " + resolutions[i].height;
            options.Add(option);

            if (resolutions[i].width == Screen.currentResolution.width &&
                resolutions[i].height == Screen.currentResolution.height)
            {
                currentIndex = i;
            }
        }

        resolutionDropdown.AddOptions(options);

        int savedIndex = PlayerPrefs.GetInt("resolution", currentIndex);
        Debug.Log($"[Settings] Resolution saved={savedIndex}, current={currentIndex}");

        resolutionDropdown.value = savedIndex;
        resolutionDropdown.RefreshShownValue();

        SetResolution(savedIndex);

        resolutionDropdown.onValueChanged.AddListener(SetResolution);
    }

    private void SetupFullscreen()
    {
        Debug.Log($"[Settings] SetupFullscreen");
        fullscreenDropdown.ClearOptions();

        List<string> options = new List<string>()
        {
            "В окне",
            "Полноэкранный в окне",
            "На весь экран"
        };

        fullscreenDropdown.AddOptions(options);

        int saved = PlayerPrefs.GetInt("fullscreen", 1);
        Debug.Log($"[Settings] Fullscreen saved={saved}");

        fullscreenDropdown.value = saved;
        fullscreenDropdown.RefreshShownValue();

        SetFullscreen(saved);

        fullscreenDropdown.onValueChanged.AddListener(SetFullscreen);
    }

    private void SetupVolume()
    {
        float saved = PlayerPrefs.GetFloat("volume", 1f);
        Debug.Log($"[Settings] SetupVolume: saved={saved}, slider before={volumeSlider.value}, AudioListener before={AudioListener.volume}");

        // Ставим значение БЕЗ вызова SetVolume
        volumeSlider.SetValueWithoutNotify(saved);
        AudioListener.volume = saved;

        // Только теперь добавляем слушатель
        volumeSlider.onValueChanged.AddListener(SetVolume);

        Debug.Log($"[Settings] SetupVolume AFTER: slider={volumeSlider.value}, AudioListener={AudioListener.volume}");
    }

    public void SetResolution(int index)
    {
        Debug.Log($"[Settings] SetResolution: {index}");
        Resolution res = resolutions[index];

        Screen.SetResolution(
            res.width,
            res.height,
            Screen.fullScreenMode
        );

        PlayerPrefs.SetInt("resolution", index);
        PlayerPrefs.Save();
    }

    public void SetFullscreen(int index)
    {
        Debug.Log($"[Settings] SetFullscreen: {index}");
        FullScreenMode mode = FullScreenMode.FullScreenWindow;

        switch (index)
        {
            case 0:
                mode = FullScreenMode.Windowed;
                break;
            case 1:
                mode = FullScreenMode.FullScreenWindow;
                break;
            case 2:
                mode = FullScreenMode.ExclusiveFullScreen;
                break;
        }

        Screen.fullScreenMode = mode;

        PlayerPrefs.SetInt("fullscreen", index);
        PlayerPrefs.Save();
    }

    public void SetVolume(float value)
    {
        Debug.Log($"[Settings] SetVolume: {value}");
        AudioListener.volume = value;

        PlayerPrefs.SetFloat("volume", value);
        PlayerPrefs.Save();

        Debug.Log($"[Settings] SetVolume AFTER: AudioListener={AudioListener.volume}");
    }

    // -----------------------

    public void Open()
    {
        float saved = PlayerPrefs.GetFloat("volume", 1f);
        Debug.Log($"[Settings] Open START: saved={saved}, slider before={volumeSlider.value}, AudioListener before={AudioListener.volume}");

        panel.SetActive(true);
        volumeSlider.SetValueWithoutNotify(saved);
        AudioListener.volume = saved;

        Debug.Log($"[Settings] Open END: slider after={volumeSlider.value}, AudioListener after={AudioListener.volume}");
    }

    public void Close()
    {
        Debug.Log($"[Settings] Close");
        panel.SetActive(false);
    }
}