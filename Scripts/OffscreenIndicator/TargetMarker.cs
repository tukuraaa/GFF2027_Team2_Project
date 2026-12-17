/*
Author : _tf y
Date   : 2026/12/10
*/

using SchwesteriumLibrary.UI;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace AtsumareGyogun
{
    // [MUST] Inspectorでの並びは以下のようにすること！
    // Marker (+TargetMarker)
    //    |-- Icon
    //    |-- Arrow
    //
    public class TargetMarker : UIMonoBehaviour
    {
        [SerializeField]
        private Transform _target = null;
        [SerializeField]
        private MarkerSet _markerSet = null;

        private Image _icon = null;
        private Image _arrow = null;

        //Camera.WorldToScreenPoint
        private Func<Vector3, Vector3> _worldToScreenPointFunc = null;

        public void SetUp(Transform target, Func<Vector3, Vector3> worldToScreenPointFunc)
        {
            _target = target != null ? target : _target;
            _worldToScreenPointFunc = worldToScreenPointFunc;

            _icon = transform.GetChild(0).GetComponent<Image>();
            _arrow = transform.GetChild(1).GetComponent<Image>();

            var set = _markerSet.Sprites;
            _icon.sprite = set.Item1;
            _arrow.sprite = set.Item2;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="canvasScale">transform. (root.) localScale.z</param>
        public void UpdatePosition(float canvasScale)
        {
            var center = 0.5f * new Vector3(Screen.width, Screen.height);

            var pos = _worldToScreenPointFunc(_target.position) - center;
            if (pos.z < 0f)
            {
                pos.x = -pos.x;
                pos.y = -pos.y;

                if (Mathf.Approximately(pos.y, 0f))
                {
                    pos.y = -center.y;
                }
            }

            var halfSize = 0.5f * canvasScale * rectTransform.sizeDelta;

            float x = Mathf.Abs(pos.x / (center.x - halfSize.x));
            float y = Mathf.Abs(pos.y / (center.y - halfSize.y));
            float d = (x > y) ? x : y;

            bool isOffscreen = pos.z < 0f || d > 1f;
            _arrow.enabled = isOffscreen;
            if (isOffscreen)
            {
                pos.x /= d;
                pos.y /= d;

                _arrow.rectTransform.eulerAngles = new Vector3(0f, 0f, Mathf.Atan2(pos.y, pos.x) * Mathf.Rad2Deg);
            }
            rectTransform.anchoredPosition = pos / canvasScale;
        }
    }
}