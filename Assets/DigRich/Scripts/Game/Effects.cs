using System;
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
        private float flashTimer;
        private float hpRatio = 1f;
        private Vector3 baseScale;

        private void Awake()
        {
            mainRenderer = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            baseScale = transform.localScale;
        }

        /// <summary>맞았을 때: 하얗게 번쩍 + 찌그러짐 + 남은 체력만큼 어두워짐</summary>
        public void Punch(float ratio, bool strong)
        {
            hpRatio = Mathf.Clamp01(ratio);
            punchTimer = strong ? 0.18f : 0.12f;
            flashTimer = 0.06f;
            ApplyColor(Color.white);
        }

        private void ApplyColor(Color c)
        {
            if (mainRenderer == null) return;
            c.a = 1f;
            mainRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            mainRenderer.SetPropertyBlock(block);
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f) ApplyColor(BaseColor * Mathf.Lerp(0.45f, 1f, hpRatio));
            }

            if (punchTimer <= 0f) return;
            punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(punchTimer / 0.15f);
            transform.localScale = baseScale * (1f - 0.16f * t);
            if (punchTimer <= 0f) transform.localScale = baseScale;
        }
    }

    /// <summary>블록이 부서질 때 튀는 작은 조각</summary>
    public sealed class Debris : MonoBehaviour
    {
        public Vector3 Velocity;
        public float Life = 0.7f;
        private float maxLife;
        private Vector3 startScale;

        private void Start()
        {
            startScale = transform.localScale;
            maxLife = Life;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Velocity += Vector3.down * 16f * dt;
            transform.position += Velocity * dt;
            transform.Rotate(420f * dt, 260f * dt, 0f);
            Life -= dt;
            transform.localScale = startScale * Mathf.Clamp01(Life / maxLife);
            if (Life <= 0f) Destroy(gameObject);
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
            transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 3.2f, t);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>계속 빙글빙글 도는 것 (드릴, 보석)</summary>
    public sealed class Spinner : MonoBehaviour
    {
        public Vector3 Speed = new Vector3(0f, 0f, 720f);

        private void Update()
        {
            transform.Rotate(Speed * Time.deltaTime, Space.Self);
        }
    }

    /// <summary>"+12원", "치명타!" 같은 떠오르는 글자 (UI)</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        public float Life = 0.9f;
        public float Rise = 90f;
        public float StartScale = 1.6f;

        private Text text;
        private RectTransform rt;
        private float time;
        private Color baseColor;
        private Vector2 drift;

        private void Awake()
        {
            text = GetComponent<Text>();
            rt = GetComponent<RectTransform>();
            drift = new Vector2(UnityEngine.Random.Range(-30f, 30f), 0f);
        }

        private void Start()
        {
            baseColor = text.color;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            time += dt;
            float t = time / Life;
            rt.anchoredPosition += (new Vector2(0f, Rise) + drift) * dt * (1f - t);
            float pop = time < 0.1f ? Mathf.Lerp(StartScale, 1f, time / 0.1f) : 1f;
            rt.localScale = Vector3.one * pop;
            Color c = baseColor;
            c.a = Mathf.Clamp01((1f - t) * 2.5f);
            text.color = c;
            if (time >= Life) Destroy(gameObject);
        }
    }

    /// <summary>동전이 블록에서 돈 표시까지 포물선으로 날아감</summary>
    public sealed class CoinFly : MonoBehaviour
    {
        public Vector2 From;
        public Vector2 To;
        public float Duration = 0.55f;
        public Action OnArrive;

        private RectTransform rt;
        private float time;
        private Vector2 control;

        private void Start()
        {
            rt = GetComponent<RectTransform>();
            control = (From + To) / 2f + new Vector2(UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(80f, 200f));
            rt.anchoredPosition = From;
        }

        private void Update()
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / Duration);
            float e = t * t;
            Vector2 a = Vector2.Lerp(From, control, e);
            Vector2 b = Vector2.Lerp(control, To, e);
            rt.anchoredPosition = Vector2.Lerp(a, b, e);
            rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.7f, t);
            if (t >= 1f)
            {
                OnArrive?.Invoke();
                Destroy(gameObject);
            }
        }
    }

    /// <summary>화면 가운데 큰 알림 (새 지층!, FEVER! 등)</summary>
    public sealed class BannerPop : MonoBehaviour
    {
        public float Life = 1.8f;
        private float time;
        private CanvasGroup group;

        private void Awake()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        private void Update()
        {
            time += Time.deltaTime;
            float scale = time < 0.15f ? Mathf.Lerp(0.3f, 1.15f, time / 0.15f) : (time < 0.25f ? Mathf.Lerp(1.15f, 1f, (time - 0.15f) / 0.1f) : 1f);
            transform.localScale = Vector3.one * scale;
            group.alpha = time > Life - 0.4f ? Mathf.Clamp01((Life - time) / 0.4f) : 1f;
            if (time >= Life) Destroy(gameObject);
        }
    }

    /// <summary>값이 바뀔 때 글자를 살짝 키웠다 돌아오게</summary>
    public sealed class TextPunch : MonoBehaviour
    {
        private float timer;
        private float strength = 0.15f;

        public void Punch(float amount = 0.15f)
        {
            timer = 0.15f;
            strength = amount;
        }

        private void Update()
        {
            if (timer <= 0f) return;
            timer -= Time.deltaTime;
            float t = Mathf.Clamp01(timer / 0.15f);
            transform.localScale = Vector3.one * (1f + strength * t);
            if (timer <= 0f) transform.localScale = Vector3.one;
        }
    }
}
