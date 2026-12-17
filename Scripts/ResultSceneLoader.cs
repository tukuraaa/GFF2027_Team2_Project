using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultSceneLoader : MonoBehaviour
{
    // クラス図にある「+ LoadResultScene()」
    public void LoadResultScene()
    {
        Debug.Log("リザルトシーンの読み込みを開始します。");

        // Unityの機能を使って「ResultScene」という名前のシーンに切り替える
        SceneManager.LoadScene("ResultScene");
    }
}
