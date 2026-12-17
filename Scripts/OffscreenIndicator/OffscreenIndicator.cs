/*
Author : _tf y
Date   : 2026/12/10
*/

using System.Collections.Generic;
using UnityEngine;

namespace AtsumareGyogun
{
    [RequireComponent(typeof(Canvas))]  
    public class OffscreenIndicator : MonoBehaviour
    {
        private readonly List<TargetMarker> _markers = new(20);

        [SerializeField]
        private Camera _camera = null;

        private float _canvasScale = 0f;

        private void Awake()
        {
            _canvasScale = GetComponent<Canvas>().transform.localScale.z;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _markers.Count; ++i)
            {
                _markers[i].UpdatePosition(_canvasScale);
            }
        }

        public TargetMarker CreateMarker(TargetMarker prefab, Transform target)
        {
            Debug.Log("skjashkask");

            var marker = Instantiate(prefab, transform);
            marker.SetUp(target, _camera.WorldToScreenPoint);
            _markers.Add(marker);
            return marker;
        }
    }
}