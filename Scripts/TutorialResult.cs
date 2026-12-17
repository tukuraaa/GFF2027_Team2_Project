using AtsumareGyogun;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class TutorialResult : MonoBehaviour
{
    private static readonly int _resultTriggerID = Animator.StringToHash("OnRescue");
    private Animator _animator;

    private float _resultDisplayTime = 3.0f;
    private string _changeSceneName = "MainStage";
    public static TutorialResult Instance { get; private set; }

    private bool _isResultRunning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        _animator = GetComponent<Animator>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void OutputTutorialResult()
    {
        if (_isResultRunning) return;
        _isResultRunning = true;

        // 救出結果を表示するコルーチンを開始
        StartCoroutine(TutorialResultCoroutine());
    }

    /// <summary>
    /// 救出結果を表示するコルーチン
    /// </summary>
    /// <returns></returns>
    private IEnumerator TutorialResultCoroutine()
    {
        // --- 各オブジェクトの動作状態を停止 ---------
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.IsCanMove = false;
        }
        //TimerManager.Instance.StopTimer();
        // --------------------------------------------

        // --- 救出結果の処理 -------------------------------
        if (ResultUIManager.Instance != null)
        {
            ResultUIManager.Instance.ShowHide(true);
        }
        else
        {
            Debug.LogWarning("ResultUIManager がシーンにありません。", this);
        }

        if (_animator != null)
        {
            _animator.SetTrigger(_resultTriggerID);
        }
        else
        {
            Debug.LogWarning("Animator が同じ GameObject にありません。結果UIを表示してシーンを移動します。", this);
        }
        yield return new WaitForSeconds(_resultDisplayTime);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        SceneManager.LoadScene(_changeSceneName);
        // --------------------------------------------------
    }

}
