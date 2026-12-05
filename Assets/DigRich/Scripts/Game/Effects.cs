using UnityEngine;
using UnityEngine.UI;

namespace DigRich
{
    /// <summary>땅속 블록 하나의 화면 표시 (클릭하면 이 컴포넌트로 몇 번째 열·깊이인지 압니다)</summary>
    public sealed class BlockView : MonoBehaviour
    {
        public int Column;
        public int Row;
        public Color BaseColor;

        private Renderer mainRenderer;
        private MaterialPropertyBlock block;
        private float punchTimer;
        private Vector3 baseScale;

        private void Awake()
        {
            mainRenderer = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            baseScale = transform.localScale;
        }

        /// <summary>맞았을 때: 살짝 찌그러지고, 남은 체력만큼 어두워집니다.</summary>
        public void Punch(float hpRatio)
        {
            punchTimer = 0.12f;
            if (mainRenderer == null) return;
            Color c = BaseColor * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(hpRatio));
            c.a = 1f;
            mainRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            mainRenderer.SetPropertyBlock(block);
        }

        private void Update()
        {
            if (punchTimer <= 0f) return;
            punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(punchTimer / 0.12f);
            transform.localScale = baseScale * (1f - 0.12f * t);
            if (punchTimer <= 0f) transform.localScale = baseScale;
        }
    }

    /// <summary>블록이 부서질 때 튀는 작은 조각</summary>
    public sealed class Debris : MonoBehaviour
    {
        public Vector3 Velocity;
        private float life = 0.7f;
        private Vector3 startScale;

        private void Start()
        {
            startScale = transform.localScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Velocity += Vector3.down * 14f * dt;
            transform.position += Velocity * dt;
            transform.Rotate(360f * dt, 220f * dt, 0f);
            life -= dt;
            transform.localScale = startScale * Mathf.Clamp01(life / 0.7f);
            if (life <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>폭발할 때 커지는 불덩이</summary>
    public sealed class BlastFlash : MonoBehaviour
    {
        private float time;

        private void Update()
        {
            time += Time.deltaTime;
            float t = time / 0.3f;
            transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 2.6f, t);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>"+12원" 같은 떠오르는 글자 (UI)</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private Text text;
        private RectTransform rt;
        private float life = 1.1f;
        private Color baseColor;

        private void Awake()
        {
            text = GetComponent<Text>();
            rt = GetComponent<RectTransform>();
        }

        private void Start()
        {
            baseColor = text.color;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            rt.anchoredPosition += new Vector2(0f, 70f * dt);
            Color c = baseColor;
            c.a = Mathf.Clamp01(life / 0.5f);
            text.color = c;
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
