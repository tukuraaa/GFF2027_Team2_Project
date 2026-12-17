using TMPro; // TextMeshProを使用する場合
using UnityEngine;

namespace AtsumareGyogun
{
    public class StageSelectUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI totalScoreText;

        void Start()
        {
            // シーン開始時に合計スコアを取得して表示
            int totalScore = ScoreManager.GetTotalScore();
            totalScoreText.text = totalScore.ToString();
        }
    }
}