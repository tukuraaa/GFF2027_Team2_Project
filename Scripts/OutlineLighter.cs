using System.Collections.Generic;
using UnityEngine;

namespace AtsumareGyo
{
    [Tooltip("オブジェクトにアウトラインをかけるクラス")]
    public class OutlineLighter : MonoBehaviour
    {
        [SerializeField, Tooltip("アウトラインの型抜き用シェーダー")]
        private Shader _outlineMaskShader;
        [SerializeField, Tooltip("アウトラインの線の描画用シェーダー")]
        private Shader _outlineFillShader;

        [SerializeField, Tooltip("アウトラインの色")]
        private Color _outlineColor = new Color(1.0f, 0.8f, 0.2f, 1.0f);

        [SerializeField, Range(0f, 50f), Tooltip("アウトラインの太さ")]
        private float _outlineWidth = 20.0f;

        [Tooltip("アウトラインの色を設定するシェーダープロパティID")]
        private static readonly int _outlineColorId = Shader.PropertyToID("_OutlineColor");
        [Tooltip("アウトラインの太さを設定するシェーダープロパティID")]
        private static readonly int _outlineWidthId = Shader.PropertyToID("_OutlineWidth");

        [Tooltip("各レンダラーの元のマテリアル配列")]
        private Material[][] _originalSharedMaterials;
        [Tooltip("元のマテリアルにアウトライン用マテリアルを足した配列")]
        private Material[][] _outlineSharedMaterials;
        [Tooltip("アウトラインの「型抜き」用マテリアル")]
        private Material _outlineMaskMaterial;
        [Tooltip("アウトラインの「線の描画」用マテリアル")]
        private Material _outlineFillMaterial;

        [Tooltip("アウトラインを付ける対象のレンダラー")]
        private Renderer[] _outlineRenderers;

        [Tooltip("現在ハイライト中かどうかを示すフラグ")]
        private bool _isHighlighting = false;

        /// <summary>
        /// NPCが破棄される時の処理を行うメソッド
        /// </summary>
        private void OnDestroy()
        {
            // ---アウトライン用に作ったマテリアルは破棄する----------
            if (_outlineMaskMaterial != null)
            {
                Destroy(_outlineMaskMaterial);
                _outlineMaskMaterial = null;
            }

            if (_outlineFillMaterial != null)
            {
                Destroy(_outlineFillMaterial);
                _outlineFillMaterial = null;
            }
        }

        /// <summary>
        /// アウトラインをかけるかどうかを更新するメソッド
        /// </summary>
        /// <param name="isActive">アウトラインかけるか判別するフラグ</param>
        public void SetActiveHighlight(bool isActive)
        {
            if (isActive)
            {
                // 最初にハイライトする時に、アウトラインに必要なものを準備しておく
                if (_outlineRenderers == null)
                {
                    CacheOutlineRenderers();
                }

                // すでにハイライト中、または、アウトラインを付ける対象が無ければ、何もしない
                if (_isHighlighting || _outlineRenderers.Length == 0) { return; }

                // 各レンダラーのマテリアルを、アウトライン用マテリアルを足したものに入れ替える
                // （足したマテリアルは、壁を貫通して輪郭の線を描く）
                for (int i = 0; i < _outlineRenderers.Length; i++)
                {
                    _outlineRenderers[i].sharedMaterials = _outlineSharedMaterials[i];
                }

                _isHighlighting = true;
            }
            else
            {
                // ハイライト中でなければ、元に戻す必要は無い（毎フレーム呼ばれても、ここで終わる）
                if (!_isHighlighting) { return; }

                // 各レンダラーのマテリアルを、元の配列に戻す（アウトラインは描かれなくなる）
                for (int i = 0; i < _outlineRenderers.Length; i++)
                {
                    _outlineRenderers[i].sharedMaterials = _originalSharedMaterials[i];
                }

                _isHighlighting = false;
            }
        }

        /// <summary>
        /// アウトラインに必要なマテリアルを作り、付ける対象のレンダラーを集める関数
        /// 最初にハイライトする時に、1度だけ呼ばれる
        /// </summary>
        private void CacheOutlineRenderers()
        {
            // 準備に失敗した場合でも、毎フレーム準備し直さないように、先に空の配列を入れておく
            _outlineRenderers = new Renderer[0];

            // Inspectorで指定されたシェーダーを使う。未指定なら、名前で探す
            Shader maskShader = _outlineMaskShader;
            Shader fillShader = _outlineFillShader;

            // このNPC専用のマテリアルを作る（色と太さを、NPCごとに調整できるようにするため）
            _outlineMaskMaterial = new Material(maskShader);
            _outlineFillMaterial = new Material(fillShader);
            ApplyOutlineSettings();

            List<Renderer> rendererList = new List<Renderer>();
            List<Material[]> originalList = new List<Material[]>();
            List<Material[]> outlineList = new List<Material[]>();

            // 子オブジェクトを含む、全ての描画（魚の見た目）を調べる
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                // パーティクルやトレイルなど、魚の体ではない描画は対象外にする
                if (!(renderers[i] is MeshRenderer) && !(renderers[i] is SkinnedMeshRenderer)) { continue; }

                // 元のマテリアルの配列を保存する（ハイライトを止める時に戻すため）
                Material[] originalMaterials = renderers[i].sharedMaterials;

                // 元のマテリアルの後ろに、「型抜き」と「線の描画」の順でマテリアルを足した配列を作る
                // （マテリアルがメッシュの部分の数より多い場合、足したマテリアルは最後の部分に対して描かれる）
                Material[] outlineMaterials = new Material[originalMaterials.Length + 2];
                for (int j = 0; j < originalMaterials.Length; j++)
                {
                    outlineMaterials[j] = originalMaterials[j];
                }
                outlineMaterials[originalMaterials.Length] = _outlineMaskMaterial;
                outlineMaterials[originalMaterials.Length + 1] = _outlineFillMaterial;

                rendererList.Add(renderers[i]);
                originalList.Add(originalMaterials);
                outlineList.Add(outlineMaterials);
            }

            _outlineRenderers = rendererList.ToArray();
            _originalSharedMaterials = originalList.ToArray();
            _outlineSharedMaterials = outlineList.ToArray();
        }

        /// <summary>
        /// Inspectorで設定したアウトラインの色と太さを、マテリアルに反映する関数
        /// </summary>
        private void ApplyOutlineSettings()
        {
            _outlineFillMaterial.SetColor(_outlineColorId, _outlineColor);
            _outlineFillMaterial.SetFloat(_outlineWidthId, _outlineWidth);
        }
    }
}