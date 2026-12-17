/*
Author : _tf y
Date   : 2026/12/10
*/

using AtsumareGyogun;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtumareGyogun
{
    public class AttackMarkerContoller : MonoBehaviour
    {
        private class Entry
        {
            public FishHouse House;
            public TargetMarker Marker;
            public float RemainingTime;
            public Action OnDamageHandler;

            ~Entry()
            {
                OnDamageHandler = null;
            }
        }

        [SerializeField]
        private FishHouseManager _fishHouseManager = null;
        [SerializeField]
        private OffscreenIndicator _indicator = null;
        [SerializeField]
        private TargetMarker _markerPrefab = null;

        [SerializeField, Min(0f), Tooltip("最後の攻撃から何秒で「攻撃がやんだ」とみなすか")]
        private float _hideDelay = 3f;

        private readonly List<Entry> _entries = new List<Entry>();

        private void Start()
        {
            for(int i = 0; i < _fishHouseManager.FishHouses.Count; ++i)
            {
                var house = _fishHouseManager.FishHouses[i];

                var entry = new Entry
                {
                    House = house,
                    Marker = _indicator.CreateMarker(_markerPrefab, house.transform)
                };

                entry.Marker.gameObject.SetActive(false);
                entry.OnDamageHandler = () => Show(entry);
                house.OnDamage += entry.OnDamageHandler;
                _entries.Add(entry);
            }
        }

        private void Update()
        {
            for (int i = 0; i < _entries.Count; ++i)
            {
                var entry = _entries[i];

                if (entry.RemainingTime <= 0f) { continue; }

                entry.RemainingTime -= Time.deltaTime;
                if (entry.RemainingTime <= 0f)
                {
                    entry.Marker.gameObject.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _entries.Count; ++i)
            {
                var entry = _entries[i];

                if (entry.House != null)
                {
                    entry.House.OnDamage -= entry.OnDamageHandler;
                }
            }
        }

        private void Show(Entry entry)
        {
            // 攻撃されるたびにタイマーを巻き戻す
            entry.RemainingTime = _hideDelay;
            entry.Marker.gameObject.SetActive(true);
        }
    }
}