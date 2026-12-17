using UnityEngine;

public class TutorialTrigger : MonoBehaviour
{
    [SerializeField] private TutorialManager tutorialManager;
    [SerializeField] private int targetStepIndex; // 呼び出したいステップ番号（0から数える）

    private bool isTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        // 一度発動済みなら無視する
        if (isTriggered) return;

        // プレイヤーが触れたら発動（※Playerタグを設定しておいてください）
        if (other.CompareTag("Player"))
        {
            isTriggered = true;
            tutorialManager.StartStep(targetStepIndex);
        }
    }
}
