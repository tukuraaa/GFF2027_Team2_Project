using UnityEngine;
using UnityEngine.SceneManagement;
using AtsumareGyogun;

public class SelectSceneButton : MonoBehaviour
{
    [Header("シーン遷移設定")]
    [SerializeField]
    [Tooltip("1回目に移動するチュートリアルのシーン名を入力してください")]
    private string tutorialSceneName = "Tutorial";

    [Header("切り替え挙動の設定")]
    [SerializeField]
    [Tooltip("チェックを入れると2回目以降はずっとMainStageに行きます。外すとTutorialとMainStageを交互に行き来します")]
    private bool _onlyTutorialOnce = true;

    // シーンを移動しても「チュートリアルに行ったことがあるか」を覚えておくための変数
    // ↑アルファに間に合わせるため今回は最初からフラグオン、staticも消した、後程直して（中山より）
    public static bool _hasVisitedTutorial = false;

    /// <summary>
    /// ボタンが押されたときの処理
    /// </summary>
    public void StartGame(string sceneName)
    {
        // ポーズなどで timeScale が 0 になっていた場合に備えて、必ず 1 に戻す
        Time.timeScale = 1f;

        AudioManager.Instance.PlaySE("UIConfirm");

        if (!_hasVisitedTutorial)
        {
            // 1回目：Tutorialシーンへ移動
            if (!string.IsNullOrEmpty(tutorialSceneName))
            {
                _hasVisitedTutorial = true;
                SceneManager.LoadScene(tutorialSceneName);
            }
            else
            {
                Debug.LogError("チュートリアルのシーン名が設定されていません。");
            }
        }
        else
        {
            // 2回目以降：MainStageシーンへ移動
            if (!string.IsNullOrEmpty(sceneName))
            {
                // 交互に切り替えたい設定（チェックなし）の場合はフラグを戻す
                if (!_onlyTutorialOnce)
                {
                    _hasVisitedTutorial = false;
                }

                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogError("メインステージのシーン名が設定されていません。");
            }
        }
    }

    /// <summary>
    /// ゲームを終了する。
    /// PCビルドでは終了するが、Unity Editor上では終了しない。
    /// </summary>
    public void QuitGame()
    {
        Application.Quit();
    }
}