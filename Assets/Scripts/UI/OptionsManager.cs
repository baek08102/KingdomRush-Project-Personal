using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsManager : MonoBehaviour
{
    [Header("Music Button")]
    [SerializeField] private Image musicButtonImage;
    [SerializeField] private TMP_Text musicButtonText;
    [SerializeField] private Sprite musicOnSprite;
    [SerializeField] private Sprite musicOffSprite;

    [Header("Sound Button")]
    [SerializeField] private Image soundButtonImage;
    [SerializeField] private TMP_Text soundButtonText;
    [SerializeField] private Sprite soundOnSprite;
    [SerializeField] private Sprite soundOffSprite;

    [Header("Options Window")]
    [SerializeField] private GameObject optionsWindow;
    [SerializeField] private PauseManager pauseManager;

    private bool isMusicOn = true;
    private bool isSoundOn = true;

    private void Start()
    {
        isMusicOn = GameAudio.MusicEnabled;
        isSoundOn = GameAudio.SoundEnabled;
        UpdateMusicButton();
        UpdateSoundButton();
    }

    public void ToggleMusic()
    {
        isMusicOn = !isMusicOn;
        GameAudio.SetMusicEnabled(isMusicOn);

        UpdateMusicButton();
    }

    private void UpdateMusicButton()
    {
        musicButtonImage.sprite = isMusicOn
            ? musicOnSprite
            : musicOffSprite;

        musicButtonText.text = isMusicOn
            ? "ON"
            : "OFF";

        musicButtonText.color = isMusicOn
            ? Color.black
            : Color.white;
    }

    public void ToggleSound()
    {
        isSoundOn = !isSoundOn;
        GameAudio.SetSoundEnabled(isSoundOn);

        UpdateSoundButton();
    }

    private void UpdateSoundButton()
    {
        soundButtonImage.sprite = isSoundOn
            ? soundOnSprite
            : soundOffSprite;

        soundButtonText.text = isSoundOn
            ? "ON"
            : "OFF";

        soundButtonText.color = isSoundOn
            ? Color.black
            : Color.white;
    }

    // 옵션창 열기
    public void OpenOptions()
    {
        pauseManager.PauseForOptions();
        optionsWindow.SetActive(true);
    }

    // 옵션창에서 Resume
    public void ResumeFromOptions()
    {
        optionsWindow.SetActive(false);
        pauseManager.ResumeGame();
    }
}
