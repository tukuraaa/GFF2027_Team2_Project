/*
Author : tosa yuto
Date   : 2026/10/14
*/

using UnityEngine;

namespace AtsumareGyogun
{
    //電気クラゲ
    public class ElectricalJerryFish : EnemyBase, IGetStunInfo
    {
        [SerializeField]
        private ElectricalJerryFishParam _param = null;

        private SphereCollider _source = null;

        private float _currentTime = 0f;

        private enum EnemyState
        {
            Alive,  //生きている
            Died    //死んだ
        }
        private EnemyState _currentState = EnemyState.Alive;

        private bool _canAttack = false;

        protected override void OnInit()
        {
            _source = _damageSource.GetComponent<SphereCollider>();
            _source.radius = _param.AttackRadius;
            _damageSource.enabled = false;

            SetMinimumRepelNum(_param);
        }

        protected override void OnAttack(Collider other)
        {
            if (!_canAttack) { return; }

            Debug.Log($"ATTAAAACK!!!brbrbrbrbrbrbrb {other.gameObject.name}");

            var info = new AttackInfo(0, _param.StunTime);

            if (other.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(info);
            }
        }

        protected override void OnTakeDamage(AttackInfo info)
        {
            //攻撃可能時は無敵
            if (_canAttack) { return; }


            if (IsRepelled(_param.MinimumRepelNum, info.DamageAmount))
            {
                Debug.Log("ElectricalJerryFish >> oh s**_tf help me");
                Defeat();
                Destroy(gameObject);
            }
        }

        protected override void OnFixedUpdate()
        {
            if(_currentState == EnemyState.Died) { return; }

            //攻撃を繰り返す
            _currentTime += Time.fixedDeltaTime;

            if(_currentTime >= _param.AttackInterval)
            {
                _canAttack = !_canAttack;
                _source.enabled = _canAttack;
                _currentTime = 0f;
            }
        }

        public StunInfo GetStunInfo()
        {
            return new StunInfo(_param.StunTime, 0f);
        }
    }
}