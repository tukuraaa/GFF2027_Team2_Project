/*
Author : tosa yuto
Date   : 2026/10/21
*/

using System.Collections.Generic;
using UnityEngine;

namespace AtsumareGyogun
{
    public class FishHouseManager : MonoBehaviour
    {
        [SerializeField]
        private int _maxHealth = 100;
        [SerializeField]
        private List<FishHouse> _fishHouses = new List<FishHouse>(30);
        public List<FishHouse> FishHouses { get =>  _fishHouses; }

        [SerializeField]
        private ValueGauge _hpGauge = null;

        private bool _notifiedWarning = false;

        private void Awake()
        {
            var healthPool = new HealthPool(_maxHealth);
            healthPool.OnChangeValue += UpdateHealthBar;
            healthPool.OnDied += OnDied;
            healthPool.OnDied += healthPool.Release;

            foreach (var house in _fishHouses)
            {
                house.Init(healthPool, _hpGauge);
            }
        }

        private void OnDied()
        {
            Debug.Log("基地は壊されました あーあ");

            // ゲームオーバー処理を追加、アルファ版間に合わせるためなので変なコード設計はお許しを（中山より）
            GameOverUIManager.Instance.StartGameOverSequence();

            AudioManager.Instance.PlaySE("BaseBreak");
        }

        private void UpdateHealthBar(float current, float max)
        {
            if(!_notifiedWarning && current <= 30)
            {
                _notifiedWarning = true;
                AudioManager.Instance.PlaySE("BaseWarning");
            }
        }
    }
}