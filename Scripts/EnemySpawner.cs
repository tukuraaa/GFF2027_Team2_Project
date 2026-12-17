/*
Author : tosa yuto
Date   : 2026/11/15
*/

using UnityEngine;

namespace AtsumareGyogun
{
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField]
        private EnemySpawnData _spawnData = null;

        [SerializeField]
        private Transform[] _spawnPoints = new Transform[0];

        [SerializeField]
        private Transform _playerTransform = null;
        [SerializeField]
        private Transform[] _nestTransforms = new Transform[0];

        [SerializeField]
        private float _spawnRange = 3f;

        [ContextMenu("ManualSpawn")]
        public void Spawn()
        {
            var spawnData = _spawnData.Data;

            foreach(var spawnEntry in spawnData)
            {
                //各生成回数に応じてforを回す
                for(int i = 0; i < spawnEntry.Second; ++i)
                {
                    Transform spawnPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];

                    var neuPosition = spawnPoint.localPosition + Random.insideUnitSphere * _spawnRange;

                    var enemy = Instantiate(spawnEntry.First, neuPosition, Quaternion.identity);
                    enemy.Init();

                    //====== セットアップ ==========
                    switch (enemy.ActionType)
                    {
                        case EnemyActionType.AttackPlayer:
                            //プレイヤーを攻撃する敵
                            (enemy as ITargetSettable).SetTarget(_playerTransform);
                            break;
                        case EnemyActionType.AttackNest:
                            //住処を攻撃する敵
                            (enemy as ITargetSettable).SetTarget(_nestTransforms[Random.Range(0, _nestTransforms.Length)]);
                            break;
                        case EnemyActionType.Sabotage:
                            break;
                        default:
                            Debug.LogWarning(enemy.ActionType.ToString() + " は生成対象の種類ではありません");
                            break;
                    }
                }
            }
        }

    }
}