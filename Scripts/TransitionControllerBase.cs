/*
Author : schwesterium
Date   : 2026/08/14
*/

using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

namespace SchwesteriumLibrary.UI
{
    public abstract class TransitionControllerBase : MonoBehaviour
    {
        [SerializeField]
        private float _defaultAnimTime = 1f;

        protected CancellationTokenSource _cts = new();

        protected Action OnFinish;

        public virtual void ShowTransition()
        {
            gameObject.SetActive(true);
        }

        public virtual void HideTransition()
        {
            gameObject.SetActive(false);
        }

        public virtual async UniTask TransitionIn(float? animTime, Action function = null, CancellationToken cancellationToken = default)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            OnFinish = function;

            if(animTime == null) { animTime = _defaultAnimTime; }

            try
            {
                await OnTransitionIn(animTime.Value, cancellationToken);
                OnFinish?.Invoke();
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        public virtual async UniTask TransitionOut(float? animTime, Action function = null, CancellationToken cancellationToken = default)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            OnFinish = function;

            if (animTime == null) { animTime = _defaultAnimTime; }

            try
            {
                await OnTransitionOut(animTime.Value, cancellationToken);
                OnFinish?.Invoke();
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        //0=>1
        protected abstract UniTask OnTransitionIn(float animTime, CancellationToken token);
        //1=>0
        protected abstract UniTask OnTransitionOut(float animTime, CancellationToken token);

        /// <summary>
        /// OnDestoryで呼ばれる
        /// </summary>
        protected virtual void ReleaseInternal() { }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            OnFinish = null;

            ReleaseInternal();
        }

    }
}