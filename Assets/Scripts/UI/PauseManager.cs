
using UnityEngine;

public class PauseManager : MonoBehaviour
{
    [SerializeField] private GameObject pauseWindow;

    private bool isPaused = false;

    private void Awake()
    {
        Time.timeScale = 1f;
    }

    private void Start()
    {
        pauseWindow.SetActive(false);
    }

    private void Update()
    {
        // PauseWindow가 열려 있을 때만
        // 화면 클릭으로 게임 재개
        if (isPaused &&
            pauseWindow.activeSelf &&
            Input.GetMouseButtonDown(0))
        {
            ResumeGame();
        }
    }

    // 일반 Pause 버튼
    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;

        pauseWindow.SetActive(true);
    }

    // Options 버튼
    public void PauseForOptions()
    {
        isPaused = true;
        Time.timeScale = 0f;

        pauseWindow.SetActive(false);
    }

    // 게임 재개
    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        pauseWindow.SetActive(false);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}