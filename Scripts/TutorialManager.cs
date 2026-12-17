using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // シーン移動用に追加
using AtsumareGyogun;
using PESDISASTER;

public class TutorialManager : MonoBehaviour
{
    [System.Serializable]
    public class TutorialPage
    {
        public GameObject pagePanel;           // 説明テキストのUIパネル
        public List<GameObject> highlightUIs;  // このページで暗転せずに明るく見せたいUI（拠点HP、ミニマップなど）
    }

    [System.Serializable]
    public class TutorialStep
    {
        public string stepName;                // 管理用のメモ（例：01_UIとクリア条件）
        public List<TutorialPage> pages;       // このステップ内で順番に表示するUIパネル
    }

    [Header("チュートリアルの全ステップ")]
    [SerializeField] private List<TutorialStep> steps = new List<TutorialStep>();

    [Header("暗転用の背景パネル")]
    [SerializeField] private GameObject dimBackground; // 画面全体を覆う半透明の黒Image
    [SerializeField] private int highlightSortingOrder = 100; // 強調UIを手前に出す際の描画順

    [Header("クリア判定とリザルト・シーン移動")]
    [SerializeField] private GameObject targetBossFish; // インスペクターでボス魚をセット
    [SerializeField] private Transform resultUI;       // リザルトUI（パネル）をセット
    [SerializeField] private string mainStageSceneName = "TestStageScene"; // 移動先のメインステージ名

    private int currentStepIndex = 0;
    private int currentPageIndex = 0;
    private bool isShowingTutorial = false;
    private bool isCleared = false;
    private bool hasBossSpawned = false;

    // 一時的に手前に持ってきたUIを元に戻すための記録リスト
    private List<GameObject> currentHighlightedObjects = new List<GameObject>();

    void Start()
    {
        // ゲーム開始時にすべてのチュートリアルパネルを一度非表示にする
        HideAllPages();

        // 暗転用の背景パネルも最初は非表示にしておく
        SetDimBackground(false);

    // 範囲に入ってから出すため、開始時の自動表示は行わない
}

    void Update()
    {
        // ボス魚が倒されたか監視する
        CheckBossDefeated();
    }

    private void CheckBossDefeated()
    {
        if (isCleared) return;

        // 最初にボス魚がシーンに存在していることを記憶する
        if (targetBossFish != null && targetBossFish.activeInHierarchy)
        {
            hasBossSpawned = true;
        }

        // 存在していたボス魚が「Destroyされてnullになった」または「非表示になった」らクリア！
        if (hasBossSpawned && (targetBossFish == null || !targetBossFish.activeInHierarchy))
        {
            OnTutorialClear();
        }
    }

    
    // クリア時の処理（リザルトUI表示）
    private void OnTutorialClear()
    {
        isCleared = true;

        // プレイヤーの操作を停止
        SetPlayerControl(false);

        // リザルトUIを表示
        if (resultUI != null)
        {
            UIGeneralManager.Instance.SetActiveChildUI(true, resultUI);

            // リザルトUI内のボタンを探して自動選択（Enterキーで押せるようにする）
            Button nextStageButton = resultUI.GetComponentInChildren<Button>();
            if (nextStageButton != null)
            {
                nextStageButton.Select();
            }
        }
    }

    // リザルトUIの「メインステージへ」ボタンから呼び出す処理
    public void LoadMainStage()
    {
        if (!string.IsNullOrEmpty(mainStageSceneName))
        {
            SceneManager.LoadScene(mainStageSceneName);
        }
        else
        {
            Debug.LogWarning("メインステージのシーン名が設定されていません！");
        }
    }

    // 指定した番号のステップを開始する（トリガーからも呼び出す）
    public void StartStep(int stepIndex)
    {
        if (stepIndex < 0 || stepIndex >= steps.Count) return;

        currentStepIndex = stepIndex;
        currentPageIndex = 0;
        isShowingTutorial = true;

        // プレイヤーの操作を停止
        SetPlayerControl(false);

        // 説明開始時に画面を少し暗くする
        SetDimBackground(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // 最初のページを表示
        ShowCurrentPage();
    }

    // 「次へ」ボタンやエンターキーから呼び出す処理
    public void NextPage()
    {
        if (!isShowingTutorial) return;

        AudioManager.Instance.PlaySE("UIConfirm");

        // 前のページで強調していたUIを元の状態に戻す
        ClearHighlights();

        // 今表示しているページを隠す
        steps[currentStepIndex].pages[currentPageIndex].pagePanel.SetActive(false);
        currentPageIndex++;

        // まだ同じステップ内に次のページがある場合
        if (currentPageIndex < steps[currentStepIndex].pages.Count)
        {
            ShowCurrentPage();
        }
        else
        {
            
            // このステップの説明がすべて終わったら操作を再開
            EndCurrentStep();
        }
    }

    private void ShowCurrentPage()
    {
        TutorialPage currentPage = steps[currentStepIndex].pages[currentPageIndex];
        currentPage.pagePanel.SetActive(true);

        // 指定されたUI（拠点HPやミニマップなど）を暗転幕より手前に浮かび上がらせる
        ApplyHighlights(currentPage.highlightUIs);

        // 説明パネル自体も暗転幕より手前に表示されるようにする
        BringToFront(currentPage.pagePanel, highlightSortingOrder + 1);

        // ページ内のButtonを探して自動選択する（エンターキーで押せるようにする）
        Button nextButton = currentPage.pagePanel.GetComponentInChildren<Button>();
        if (nextButton != null)
        {
            nextButton.Select();
        }
    }

    private void EndCurrentStep()
    {
        isShowingTutorial = false;

        Cursor.visible = false;

        // 強調表示をすべて元に戻し、画面の暗転を解除する
        ClearHighlights();
        SetDimBackground(false);

        // プレイヤーの操作を再開
        SetPlayerControl(true);
    }

    // 暗転用パネルの表示・非表示と描画順を切り替える
    private void SetDimBackground(bool isActive)
    {
        if (dimBackground != null)
        {
            dimBackground.SetActive(isActive);
            if (isActive)
            {
                // 暗転幕の描画順を設定（強調UIの1つ後ろに配置）
                BringToFront(dimBackground, highlightSortingOrder - 1);
            }
        }
    }

    // 指定したUIに一時的なCanvasを付けて暗転幕より手前に描画する
    private void ApplyHighlights(List<GameObject> targets)
    {
        if (targets == null) return;

        foreach (GameObject target in targets)
        {
            if (target == null) continue;

            BringToFront(target, highlightSortingOrder);
            currentHighlightedObjects.Add(target);
        }
    }

    // 強調表示を解除して元の描画順に戻す
    private void ClearHighlights()
    {
        foreach (GameObject target in currentHighlightedObjects)
        {
            if (target == null) continue;

            Canvas tempCanvas = target.GetComponent<Canvas>();
            if (tempCanvas != null)
            {
                // overrideSortingを解除して一時的なCanvasを削除し、元の親Canvasの描画順に戻す
                tempCanvas.overrideSorting = false;
                Destroy(tempCanvas);
            }
        }
        currentHighlightedObjects.Clear();
    }

    // 指定したUIオブジェクトの描画順（Sorting Order）を変更して手前に出す
    private void BringToFront(GameObject obj, int order)
    {
        //Canvas canvas = obj.GetComponent<Canvas>();
        //if (canvas == null)
        //{
        //    canvas = obj.AddComponent<Canvas>();
        //}
        //canvas.overrideSorting = true;
        //canvas.sortingOrder = order;
    }

    private void SetPlayerControl(bool canMove)
    {
        // 先輩のPlayerControllerに用意されている「IsCanMove」を切り替える
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.IsCanMove = canMove;
        }
    }

    private void HideAllPages()
    {
        foreach (var step in steps)
        {
            foreach (var page in step.pages)
            {
                if (page != null && page.pagePanel != null)
                {
                    page.pagePanel.SetActive(false);
                }
            }
        }
    }
}
