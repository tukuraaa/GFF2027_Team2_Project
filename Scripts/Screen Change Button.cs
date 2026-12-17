using UnityEngine;
using UnityEngine.SceneManagement;
using AtsumareGyogun;

public class SceneLoadManager : MonoBehaviour
{
    [SerializeField]
    [Tooltip("移動先にするメインゲームのシーン名を入力してください")]
    private string mainGameSceneName = "TestStageScene";

    /// <summary>
    /// ボタンが押されたときの処理
    /// </summary>
    public void StartGame()
    {
        // ポーズなどで timeScale が 0 になっていた場合に備えて、必ず 1 に戻す
        Time.timeScale = 1f;

        AudioManager.Instance.PlaySE("UIConfirm");

        if (!string.IsNullOrEmpty(mainGameSceneName))
        {
            SceneManager.LoadScene(mainGameSceneName);
        }
        else
        {
            Debug.LogError("メインゲームのシーン名が設定されていません。");
        }

    }

    /// <summary>
    /// ゲームを終了する。
    /// PCビルドでは終了するが、Unity Editor上では終了しない。
    /// </summary>
    public void QuitGame()
    {
        AudioManager.Instance.PlaySE("UIConfirm");

        Debug.Log("ゲームを終了します。");
        Application.Quit();
    }
}