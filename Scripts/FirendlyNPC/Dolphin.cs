/*
Author : tosa yuto & claude
Date   : 2026/11/11
*/

using SchwesteriumLibrary.Collision;
using SchwesteriumLibrary.Utility;
using System;
using UnityEngine;

namespace AtsumareGyogun
{
    public class Dolphin : MonoBehaviour
    {
        //バフ適用可能時はその場でぐるぐると泳ぐ

        //探知範囲内にプレイヤが入ったら自分が近づく
        //バフ適用範囲内に入ったら発動

        //効果時間終了後、プレイヤからある程度離れたら止まる　＝＞ クールダウンになる
        private enum State
        {
            Idle,
            Approach,
            Buffing,
            Leaving,
            Cooldown
        }

        [Header("★変更可能パラメータ")]
        [Tooltip("泳ぐ速度")]
        public float _swimSpeed = 4f;
        [Tooltip("バフの効果時間(秒)")]
        public float _buffDuration = 10f;
        [Tooltip("バフ終了後のクールダウン(秒)")]
        public float _cooldown = 20f;

        [Header("バフ設定")]
        public float _speedMultiplier = 1.5f;

        [Header("範囲")]
        [Tooltip("この範囲にプレイヤーが入ると近づいてくる")]
        public float _detectionRange = 15f;
        [Tooltip("この範囲内にいる間バフが有効")]
        public float _buffRange = 3f;
        [Tooltip("離脱後、この距離まで離れたら止まる")]
        public float _leaveDistance = 20f;

        [Header("待機時のぐるぐる")]
        public float _circleRadius = 2f;

        [Header("参照")]
        public Transform _player;

        private State _currentState = State.Idle;
        private PlayerSpeedBuff _playerBuff;
        private Vector3 _anchor;        // ぐるぐるの中心
        private float _circleAngle;
        private float _timer;
        private Vector3 _leaveDir;

        private void Start()
        {
            if (_player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) { _player = p.transform; }
            }

            _playerBuff = _player.GetComponent<PlayerSpeedBuff>();
            _anchor = transform.position;
        }

        private void Update()
        {
            if (_player == null) return;

            switch (_currentState)
            {
                case State.Idle: UpdateIdle(); break;
                case State.Approach: UpdateApproach(); break;
                case State.Buffing: UpdateBuffing(); break;
                case State.Leaving: UpdateLeaving(); break;
                case State.Cooldown: UpdateCooldown(); break;
            }
        }

        // バフ適用可能時：その場でぐるぐる
        private void UpdateIdle()
        {
            _circleAngle += (_swimSpeed / Mathf.Max(_circleRadius, 0.1f)) * Time.deltaTime;

            Vector3 next = _anchor + new Vector3(Mathf.Cos(_circleAngle), 0f, Mathf.Sin(_circleAngle)) * _circleRadius;
            FaceAndSet(next);

            // 探知範囲内にプレイヤーが入ったら近づく
            if (MathUtility.SqrDistance(transform.position, _player.position) <= _detectionRange) { _currentState = State.Approach; }
        }

        private void UpdateApproach()
        {
            MoveToward(_player.position);

            // バフ適用範囲内に入ったら発動
            if (MathUtility.SqrDistance(transform.position, _player.position) <= _buffRange)
            {
                _currentState = State.Buffing;
                _timer = _buffDuration;
            }
        }

        private void UpdateBuffing()
        {
            _timer -= Time.deltaTime;

            // 離れすぎたら追いかける（近くにいる間だけバフ）
            if (MathUtility.SqrDistance(transform.position, _player.position) > (_buffRange * 0.8f) * (_buffRange * 0.8f)) { MoveToward(_player.position); }

            if (_playerBuff != null)
            {
                if (MathUtility.SqrDistance(transform.position, _player.position) <= _buffRange * _buffRange) { _playerBuff.SetBuff(_speedMultiplier); }
                else { _playerBuff.ClearBuff(); }
            }

            // 効果時間終了 → 離脱開始
            if (_timer <= 0f)
            {
                if (_playerBuff != null) { _playerBuff.ClearBuff(); }
                _leaveDir = MathUtility.NormalizedDirection(_player.position, transform.position);

                if (_leaveDir == Vector3.zero) { _leaveDir = -transform.forward; }
                _currentState = State.Leaving;
            }
        }

        // 効果時間終了後、プレイヤーから離れていく
        private void UpdateLeaving()
        {
            MoveToward(transform.position + _leaveDir);

            // ある程度離れたら止まる → クールダウン
            if (MathUtility.SqrDistance(transform.position, _player.position) >= _leaveDistance)
            {
                _timer = _cooldown;
                _currentState = State.Cooldown;
            }
        }

        private void UpdateCooldown()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _anchor = transform.position; // 今の場所を中心にぐるぐる再開
                _circleAngle = 0f;
                _currentState = State.Idle;
            }
        }

        // ---- ヘルパー ----

        private void MoveToward(Vector3 target)
        {
            //transformのネイティブ呼び出しを1回にする
            Transform t = transform;
            Vector3 pos = t.position;
            float dt = Time.deltaTime;

            //target - position を展開
            float dx = target.x - pos.x;
            float dy = target.y - pos.y;
            float dz = target.z - pos.z;

            //normalized + zero判定 => 2乗長のチェックだけにする
            if (dx * dx + dy * dy + dz * dz < 1E-10f) { return; }

            //LookRotationは内部で正規化するので、dirは正規化しなくてOK
            Quaternion look = Quaternion.LookRotation(new Vector3(dx, dy, dz));
            Quaternion rot = Quaternion.Slerp(t.rotation, look, 5f * dt);
            t.rotation = rot;

            //transform.forward = rot * Vector3.forward を展開
            //参照 https://jp.mathworks.com/help/aeroblks/quaternionrotation.html#mw_3e561cb2-035f-473a-8d3a-0b064824515c
            float fx = 2f * (rot.x * rot.z + rot.w * rot.y);
            float fy = 2f * (rot.y * rot.z - rot.w * rot.x);
            float fz = 1f - 2f * (rot.x * rot.x + rot.y * rot.y);

            float step = _swimSpeed * dt;
            t.position = new Vector3(pos.x + fx * step, pos.y + fy * step, pos.z + fz * step);
        }

        private void FaceAndSet(Vector3 next)
        {
            Vector3 dir = next - transform.position;
            if (dir.sqrMagnitude > 0.0001f) { transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime); }

            transform.position = next;
        }

        private void OnDisable()
        {
            if (_playerBuff != null) { _playerBuff.ClearBuff(); }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, _detectionRange);
            Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, _buffRange);
        }
    }
}