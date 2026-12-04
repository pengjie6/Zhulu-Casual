// 局内迷雾：仅用贴图 + UV 偏移实现，无自定义 Shader、无粒子系统，开销几乎为零。
// 用法：挂在 Game Screen 下任意一个铺满屏幕的空 RectTransform 上，运行时自动生成雾层。
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FogOverlay : MonoBehaviour
{
    private sealed class Layer
    {
        public RawImage Image;
        public Vector2 Speed;
        public Vector2 Offset;
        public Vector2 Size;
        public float Alpha;
    }

    private Layer[] m_Layers = new Layer[0];
    private RawImage m_Edge;
    private float m_Clock;

    private void Start()
    {
        Texture2D tile = Resources.Load<Texture2D>("Fog/FogTile");
        if (tile == null)
        {
            enabled = false;
            return;
        }
        tile.wrapMode = TextureWrapMode.Repeat;
        tile.filterMode = FilterMode.Bilinear;

        m_Layers = new Layer[]
        {
            Build(tile, 0, new Vector2(1.00f, 1.00f),   new Vector2(0.0062f, 0.0020f), 0.34f, new Vector2(0.13f, 0.61f)),
            Build(tile, 1, new Vector2(-1.70f, 1.70f),  new Vector2(-0.0040f, 0.0055f), 0.20f, new Vector2(0.72f, 0.28f))
        };

        Texture2D edge = Resources.Load<Texture2D>("Fog/FogEdge");
        if (edge != null)
        {
            edge.wrapMode = TextureWrapMode.Clamp;
            m_Edge = NewQuad("Fog Edge", edge, 2);
            m_Edge.color = new Color(0.94f, 0.97f, 0.99f, 0.52f);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        m_Clock += dt;

        for (int i = 0; i < m_Layers.Length; i++)
        {
            Layer layer = m_Layers[i];
            layer.Offset += layer.Speed * dt;

            Color c = layer.Image.color;
            c.a = layer.Alpha * (0.90f + 0.10f * Mathf.Sin(m_Clock * 0.22f + i * 1.9f));
            layer.Image.color = c;

            layer.Image.uvRect = new Rect(layer.Offset.x, layer.Offset.y,
                layer.Size.x, layer.Size.y);
        }

        if (m_Edge != null)
        {
            Color e = m_Edge.color;
            e.a = 0.50f + 0.06f * Mathf.Sin(m_Clock * 0.16f);
            m_Edge.color = e;
        }
    }

    private Layer Build(Texture2D tex, int index, Vector2 uvSize, Vector2 speed, float alpha, Vector2 offset)
    {
        var layer = new Layer
        {
            Image = NewQuad("Fog Layer " + index, tex, index),
            Size = uvSize,
            Speed = speed,
            Alpha = alpha,
            Offset = offset
        };
        layer.Image.color = new Color(0.92f, 0.96f, 0.98f, alpha);
        layer.Image.uvRect = new Rect(offset.x, offset.y, uvSize.x, uvSize.y);
        return layer;
    }

    private RawImage NewQuad(string name, Texture2D tex, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = gameObject.layer;

        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        var img = go.GetComponent<RawImage>();
        img.texture = tex;
        img.raycastTarget = false;
        img.maskable = false;
        img.uvRect = new Rect(0f, 0f, 1f, 1f);
        go.transform.SetSiblingIndex(Mathf.Min(order, transform.childCount - 1));
        return img;
    }
}
