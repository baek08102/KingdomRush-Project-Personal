using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    public void LoadStage()
    {
        SceneManager.LoadScene("StageScene");
    }

    public void LoadLobby()
    {
        SceneManager.LoadScene("LobbyScene");
    }

    public void LoadBattleField()
    {
        SceneManager.LoadScene("BattleFieldScene");
    }
}
