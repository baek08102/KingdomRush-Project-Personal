
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class TransitionManager : MonoBehaviour
{
    public Animator gateAnimator;
    public GameObject gateAnimation;

    public static TransitionManager Instance { get; private set; }

    private bool isTransitioning = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        gateAnimation.SetActive(false);
    }

    public void ChangeScene(string sceneName)
    {
        if (isTransitioning) return;
        
        Time.timeScale = 1f;

        StartCoroutine(TransitionRoutine(sceneName));
    }

    IEnumerator TransitionRoutine(string sceneName)
    {
        isTransitioning = true;

        // 성문 애니메이션 활성화
        gateAnimation.SetActive(true);

        // 성문 닫기
        yield return StartCoroutine(PlayAnimation("Gate_Close"));

        // 성문 충돌 효과
        GameAudio.PlayTransitionImpact();
        yield return StartCoroutine(PlayAnimation("Gate_Impact"));

        // 씬 전환
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        yield return operation;

        // 성문 열기
        yield return StartCoroutine(PlayAnimation("Gate_Open"));

        // 성문 숨기기
        gateAnimation.SetActive(false);

        isTransitioning = false;
    }

    IEnumerator PlayAnimation(string animationName)
    {
        gateAnimator.Play(animationName, 0, 0f);

        yield return null;

        yield return new WaitUntil(() =>
        {
            AnimatorStateInfo state =
                gateAnimator.GetCurrentAnimatorStateInfo(0);

            return state.IsName(animationName)
                   && state.normalizedTime >= 1f;
        });
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
