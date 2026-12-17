using System.Collections.Generic;
using UnityEngine;

namespace AtsumareGyogun
{
    /// <summary>
    /// インスペクターでBGMを設定・管理するためのデータクラス
    /// </summary>
    [System.Serializable]
    public class BGMData
    {
        /// <summary>
        /// BGM素材そのものを参照する変数
        /// </summary>
        public AudioClip BGMClip;

        /// <summary>
        /// BGM名を参照する変数
        /// </summary>
        public string BGMName;

        /// <summary>
        /// BGM音量を参照する変数
        /// </summary>
        [Range(0f, 1f)]
        public float BGMVolume = 1.0f;
    }

    /// <summary>
    /// インスペクターでSEを設定・管理するためのデータクラス
    /// </summary>
    [System.Serializable]
    public class SEData
    {
        /// <summary>
        /// SE素材そのものを参照する変数
        /// </summary>
        public AudioClip SEClip;

        /// <summary>
        /// SE名を参照する変数
        /// </summary>
        public string SEName;

        /// <summary>
        /// SE音量を参照する変数
        /// </summary>
        [Range(0f, 1f)]
        public float SEVolume = 1.0f;

        /// <summary>
        /// ループするかを判別するフラグを参照する変数
        /// </summary>
        public bool IsLoopingSE = false;
    }

    /// <summary>
    /// 音響を管理するクラス
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        /// <summary>
        /// BGMデータを参照する変数の配列を参照する変数
        /// </summary>
        [SerializeField]
        private BGMData[] _bgmDataArray;
        /// <summary>
        /// SEデータを参照する変数の配列を参照する変数
        /// </summary>
        [SerializeField]
        private SEData[] _seDataArray;

        /// <summary>
        /// 同時に鳴らせるSEの最大数を参照する変数
        /// </summary>
        [SerializeField]
        private int _maxSEChannels = 10;

        /// <summary>
        /// シングルトンインスタンスを参照する変数
        /// </summary>
        public static AudioManager Instance { get; private set; }

        /// <summary>
        /// BGMの種類・データをまとめて参照するディクショナリ変数
        /// </summary>
        private Dictionary<string, BGMData> _bgmDictionary = new Dictionary<string, BGMData>();
        /// <summary>
        /// SEの種類・データをまとめて参照するディクショナリ変数
        /// </summary>
        private Dictionary<string, SEData> _seDictionary = new Dictionary<string, SEData>();

        /// <summary>
        /// BGMのソースを参照する変数
        /// </summary>
        private AudioSource _bgmSource;

        /// <summary>
        /// SE同時再生のためのAudioSourceプールを参照するリスト変数
        /// </summary>
        private List<AudioSource> _seSourceList = new List<AudioSource>();

        /// <summary>
        /// 初期設定を行う関数
        /// </summary>
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                // 音響設定の初期化
                Initialize();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 音響設定の初期化を行う関数
        /// </summary>
        private void Initialize()
        {
            // --- BGMソースの初期化 -----------------------------
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            // ---------------------------------------------------

            // BGMデータをスキャン
            foreach (var bgmData in _bgmDataArray)
            {
                // もしディクショナリ内にBGM名のデータが無い場合
                if (!_bgmDictionary.ContainsKey(bgmData.BGMName))
                {
                    // ディクショナリ変数にデータを追加
                    _bgmDictionary.Add(bgmData.BGMName, bgmData);
                }
            }

            for (int i = 0; i < _maxSEChannels; i++)
            {
                // --- SEソースの初期化 --------------------------------------
                AudioSource seSource = gameObject.AddComponent<AudioSource>();
                seSource.playOnAwake = false;
                // -----------------------------------------------------------

                // リストにSEソースを追加
                _seSourceList.Add(seSource);
            }

            // SEのデータをスキャン
            foreach (var seData in _seDataArray)
            {
                // もしディクショナリ内にSE名のデータが無い場合
                if (!_seDictionary.ContainsKey(seData.SEName))
                {
                    // ディクショナリ変数にデータを追加
                    _seDictionary.Add(seData.SEName, seData);
                }
            }
        }

        /// <summary>
        /// BGMを再生する関数
        /// </summary>
        /// <param name="bgmName">BGM名を参照する変数</param>
        public void PlayBGM(string bgmName)
        {
            // もしディクショナリ内にBGM名のデータがある場合
            if (_bgmDictionary.TryGetValue(bgmName, out BGMData bgmData))
            {
                // もしBGM再生中ソースが一致している場合
                if (_bgmSource.clip == bgmData.BGMClip && _bgmSource.isPlaying)
                {
                    return;
                }

                // --- BGMソースを指定の設定にして再生 ---
                _bgmSource.clip = bgmData.BGMClip;
                _bgmSource.volume = bgmData.BGMVolume;
                _bgmSource.Play();
                // ---------------------------------------
            }
        }

        /// <summary>
        /// BGMを停止する関数
        /// </summary>
        public void StopBGM() => _bgmSource.Stop();

        /// <summary>
        /// ループSEを停止する関数
        /// </summary>
        /// <param name="seName">SE名を参照する変数</param>
        public void StopLoopSE(string seName)
        {
            // もしディクショナリ内にSE名のデータがある場合
            if (_seDictionary.TryGetValue(seName, out SEData seData))
            {
                foreach (var source in _seSourceList)
                {
                    // もしプレイ中のソースが一致する場合
                    if (seData.SEClip == source.clip && source.isPlaying)
                    {
                        source.Stop();
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// SEを再生する関数
        /// </summary>
        /// <param name="seName">SE名を参照する変数</param>
        public void PlaySE(string seName)
        {
            // もしディクショナリ内にSE名のデータがある場合
            if (_seDictionary.TryGetValue(seName, out SEData seData))
            {
                foreach (var source in _seSourceList)
                {
                    if (!source.isPlaying)
                    {
                        // --- SEソースを指定の設定にして再生 ---
                        source.clip = seData.SEClip;
                        source.volume = seData.SEVolume;
                        // --------------------------------------

                        if (seData.IsLoopingSE)
                        {
                            source.loop = true;
                        }
                        else
                        {
                            source.loop = false;
                        }

                        source.Play();
                        return;
                    }
                }
            }
        }
    }
}