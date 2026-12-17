/*
Author : tosa yuto
Date   : 2026/11/15
*/

using UnityEngine;

using SpawnEntry = SchwesteriumLibrary.Collections.Pair<AtsumareGyogun.EnemyBase, int>;

namespace AtsumareGyogun
{
    [CreateAssetMenu(menuName = "Scriptable Object/EnemySpawnData", fileName = "SpawnData_Stage0")]
    public class EnemySpawnData : ScriptableObject
    {
        [SerializeField]
        private SpawnEntry[] _spawnArray = new SpawnEntry[0];

        public SpawnEntry[] Data { get { return _spawnArray; } }
    }
}