using UnityEngine;

public class SceneChangeButton : MonoBehaviour
{
    public string sceneName;

    public void ChangeScene()
    {
        if (TransitionManager.Instance != null)
        {
            TransitionManager.Instance.ChangeScene(sceneName);
        }
    }
}
