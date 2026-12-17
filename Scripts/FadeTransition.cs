using Cysharp.Threading.Tasks;
using SchwesteriumLibrary.UI;
using SchwesteriumLibrary.Utility;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class FadeTransition : TransitionControllerBase
{
    [SerializeField]
    private Image _transitionImage = null;

    protected override async UniTask OnTransitionIn(float animTime, CancellationToken token)
    {
        float elapsed = 0f;
        var color = _transitionImage.color;

        while (elapsed < animTime)
        {
            var t = elapsed / animTime;

            var x = EasingUtility.EaseInOutCubic(Mathf.Clamp01(t));

            color = _transitionImage.color;
            color.a = x;
            _transitionImage.color = color;

            elapsed += Time.deltaTime;

            await UniTask.WaitForEndOfFrame(cancellationToken: token);
        }

        color.a = 1f;
        _transitionImage.color = color;
    }

    protected override async UniTask OnTransitionOut(float animTime, CancellationToken token)
    {
        float elapsed = 0f;
        var color = _transitionImage.color;

        while (elapsed < animTime)
        {
            var t = elapsed / animTime;

            var x = 1 - EasingUtility.EaseInOutCubic(Mathf.Clamp01(t));

            color = _transitionImage.color;
            color.a = x;
            _transitionImage.color = color;

            elapsed += Time.deltaTime;

            await UniTask.WaitForEndOfFrame(cancellationToken: token);
        }

        color.a = 0f;
        _transitionImage.color = color;
    }
}
