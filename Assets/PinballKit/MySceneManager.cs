using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MySceneManager : MonoBehaviour
{
    public static MySceneManager instance;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("PinBallGame");
    }

    public void GoToMainMenu()
    {
        // MainMenu 场景没打进包，跳回合集首页
        SceneManager.LoadScene("Main");
    }
    public void EndGame()
    {
        // 原版跳 EndGame 场景，这里没打包进去，统一回合集首页
        SceneManager.LoadScene("Main");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
