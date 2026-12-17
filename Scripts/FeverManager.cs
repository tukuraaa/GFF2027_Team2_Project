/*
Author : tosa yuto
Date   : 2026/11/25
*/

using SchwesteriumLibrary.LibSystem;
using UnityEngine;

namespace AtsumareGyogun
{
    public class FeverManager : SingletonMonoBehaviour<FeverManager>
    {
        [SerializeField,Tooltip("NPCのプレハブ")]
        private GameObject _npcPrefab;

        [SerializeField,Tooltip("生成数")]
        private int _bonusCount = 50;

        public void Register(EnemyBase enemy)
        {
            enemy.OnDefeat += HandleDefeat;
        }

        private void HandleDefeat(EnemyBase enemy)
        {
            enemy.OnDefeat -= HandleDefeat;
            if (!enemy.IsMidBoss) { return; }

            Debug.Log("ボーナス取得");
            Vector3 spawnPos = enemy.transform.position;

            for (int i = 0; i < _bonusCount; i++)
            {
                Instantiate(_npcPrefab, spawnPos, Quaternion.identity);
            }
        }
    }
}