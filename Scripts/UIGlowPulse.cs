using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UIGlowPulse : MonoBehaviour
{
    [Header("テクスチャ品質・グラデーション設定")]
    [SerializeField] private int textureSize = 512;       // 解像度（512なら拡大しても非常に滑らか）
    [Range(1f, 5f)]
    [SerializeField] private float falloffPower = 2.5f;   // 光の減衰カーブ（大きいほど中心が鋭く光る）

    [Header("拡大縮小・明滅の設定")]
    [SerializeField] private float pulseSpeed = 3.0f;     // 脈動の速さ
    [SerializeField] private float scaleAmplitude = 0.2f; // 拡大縮小の振り幅（0.2 = ±20%）
    [Range(0f, 1f)]
    [SerializeField] private float minAlpha = 0.5f;       // 最も暗くなったときの不透明度
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 1.0f;       // 最も明るくなったときの不透明度

    private RectTransform rectTransform;
    private Image glowImage;
    private Vector3 initialScale;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        glowImage = GetComponent<Image>();
        initialScale = rectTransform.localScale;

        // 起動時に高解像度の光の画像を自動生成してセットする
        glowImage.sprite = CreateSmoothGlowSprite(textureSize, falloffPower);
    }

    void OnEnable()
    {
        if (rectTransform != null)
        {
            rectTransform.localScale = initialScale;
        }
    }

    void Update()
    {
        // -1 〜 1 の波を作る
        float wave = Mathf.Sin(Time.unscaledTime * pulseSpeed);

        // 1. 滑らかな拡大・縮小
        rectTransform.localScale = initialScale * (1.0f + wave * scaleAmplitude);

        // 2. 拡大に合わせて明るさ（透明度）も明滅させる
        float t = (wave + 1f) * 0.5f; // 0 〜 1 に変換
        Color c = glowImage.color;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
        glowImage.color = c;
    }

    // 中心が白く輝き、外側に向かって完全に透明になる高解像度テクスチャを生成
    private Sprite CreateSmoothGlowSprite(int size, float power)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxRadius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 中心からの距離の割合（0.0 = 中心, 1.0 = 外周）
                float dist = Vector2.Distance(new Vector2(x, y), center) / maxRadius;
                float normalized = Mathf.Clamp01(1.0f - dist);

                // 累乗カーブで「中心が強く光り、周囲へふわっと消える」グラデーションにする
                float alpha = Mathf.Pow(normalized, power);

                // 色は純白（RGB=1）にし、ImageのColorで好きな光の色をつけられるようにする
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}