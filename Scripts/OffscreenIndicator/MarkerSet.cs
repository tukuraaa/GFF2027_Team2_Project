/*
Author : _tf y
Date   : 2026/12/10
*/

using System;
using UnityEngine;

namespace AtsumareGyogun
{
    [CreateAssetMenu(fileName = "MarkerSet", menuName = "Scriptable Object/MarkerSet")]
    public class MarkerSet : ScriptableObject
    {
        [SerializeField]
        private Sprite _icon = null;
        [SerializeField]
        private Sprite _arrow = null;

        /// <summary>
        /// (icon, sprite)
        /// </summary>
        public (Sprite,Sprite) Sprites { get => (_icon, _arrow); }
    }
}