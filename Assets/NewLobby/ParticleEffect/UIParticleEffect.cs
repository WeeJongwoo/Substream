using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIParticleEffect : MonoBehaviour
{
    public enum EParticleType
    {
        A,
        B
    }

    [Header("Particle Effect")]
    [SerializeField]
    private EParticleType m_particleType;

    [SerializeField]
    private RectTransform m_particleContainer;

    [SerializeField]
    private Image m_particlePrefab;

    [Header("Particle A")]
    [SerializeField, Min(1)]
    private int m_particleCount = 100;

    [SerializeField]
    private float m_minScaleA = 0.01f;

    [SerializeField]
    private float m_maxScaleA = 1f;

    [Header("Particle B")]
    [SerializeField]
    private float m_minScaleB = 0.005f;

    [SerializeField]
    private float m_maxScaleB = 0.025f;

    [SerializeField, Min(0.01f)]
    private float m_spawnInterval = 0.03f;

    [SerializeField, Min(0.01f)]
    private float m_particleLifeTime = 1.2f;

    [SerializeField]
    private float m_particleFallDistance = 200f;

    [SerializeField, Range(0f, 1f)]
    private float m_particleAlpha = 0.5f;


    // Runtime
    private Slider m_progressSlider;

    private Coroutine m_particleCoroutine;

    private bool m_isRunning;

    public bool IsRunning => m_isRunning;

    public EParticleType ParticleType => m_particleType;
    // ==========================================
    // Particle Data (B)
    // ==========================================

    private class FallingParticle
    {
        public Image Image;

        public Vector2 OriginPosition;

        public float OriginScale;

        public float LifeTime;

        public float Elapsed;
    }


    // ==========================================
    // Start / Stop
    // ==========================================

    public void StartEffect(Slider progressSlider)
    {
        if (progressSlider == null ||
            m_particleContainer == null ||
            m_particlePrefab == null)
        {
            Debug.LogError(
                "Particle Effect reference is missing.", this);

            return;
        }
        if (!isActiveAndEnabled)
            return;

        StopEffect();

        m_progressSlider = progressSlider;

        m_isRunning = true;
        m_particleCoroutine = StartCoroutine(RunEffect());
    }

    private IEnumerator RunEffect()
    {
        yield return null;

        switch (m_particleType)
        {
            case EParticleType.A:

                yield return ParticleEffectA();

                break;

            case EParticleType.B:

                yield return ParticleEffectB();

                break;
        }

        m_isRunning = false;

        m_particleCoroutine = null;
    }

    public void StopEffect()
    {
        if (m_particleCoroutine != null)
        {
            StopCoroutine(m_particleCoroutine);

            m_particleCoroutine = null;
        }

        m_isRunning = false;

        ClearParticles();

        m_progressSlider = null;
    }

    private void OnDisable()
    {
        StopEffect();
    }


    // ==========================================
    // Common Methods
    // ==========================================

    private Image CreateParticle()
    {
        var particle = Instantiate(
            m_particlePrefab,
            m_particleContainer
        );

        var rect = particle.rectTransform;

        rect.anchorMin = new Vector2(0.5f, 0.5f);

        rect.anchorMax = new Vector2(0.5f, 0.5f);

        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta = m_particleContainer.rect.size;

        rect.localRotation = Quaternion.identity;

        particle.raycastTarget = false;

        particle.gameObject.SetActive(true);

        return particle;
    }

    private Vector2 RandomParticlePosition()
    {
        Vector2 size = m_particleContainer.rect.size;

        return new Vector2(
            Random.Range(-size.x / 2f, size.x / 2f),
            Random.Range(-size.y / 2f, size.y / 2f)
        );
    }

    private void SetParticleAlpha(Image particle, float alpha)
    {
        Color color = particle.color;

        color.a = Mathf.Clamp01(alpha);

        particle.color = color;
    }

    private float GetProgress()
    {
        return Mathf.Clamp01(
            m_progressSlider.value
        );
    }

    private void ClearParticles()
    {
        if (m_particleContainer == null)
            return;

        foreach (Transform child in m_particleContainer)
        {
            child.gameObject.SetActive(false);

            Destroy(child.gameObject);
        }
    }


    // ==========================================
    // Particle Effect A
    // ==========================================

    private IEnumerator ParticleEffectA()
    {
        int count = Mathf.Max(1, m_particleCount);

        var particles = new List<Image>();

        var positions = new List<Vector2>();

        // 최초 파티클 생성
        for (int i = 0; i < count; i++)
        {
            var particle = CreateParticle();

            Vector2 position = RandomParticlePosition();

            particle.rectTransform.anchoredPosition =
                position;

            particle.rectTransform.localScale =
                Vector3.one * m_minScaleA;

            particles.Add(particle);

            positions.Add(position);
        }

        // 진행률에 따른 파티클 변화
        while (true)
        {
            float progress = GetProgress();

            // 파티클 개수 감소
            int activeCount = Mathf.CeilToInt(
                Mathf.Lerp(count, 1, progress)
            );

            // 파티클 크기 증가
            float scale = Mathf.Lerp(
                m_minScaleA,
                m_maxScaleA,
                progress * progress
            );

            for (int i = 0; i < particles.Count; i++)
            {
                var particle = particles[i];

                bool isActive = i < activeCount;

                if (particle.gameObject.activeSelf != isActive)
                    particle.gameObject.SetActive(isActive);

                if (!isActive)
                    continue;

                particle.rectTransform.localScale =
                    Vector3.one * scale;

                // 마지막 파티클은 화면 중앙으로 이동
                if (i == 0)
                {
                    particle.rectTransform.anchoredPosition =
                        Vector2.Lerp(
                            positions[i],
                            Vector2.zero,
                            progress
                        );
                }
            }

            if (progress >= 1f)
                break;

            yield return null;
        }

        // 마지막 파티클을 제외한 나머지 제거
        for (int i = 1; i < particles.Count; i++)
        {
            Destroy(particles[i].gameObject);
        }

        // 마지막 파티클은 배경으로 유지
        particles[0].rectTransform.anchoredPosition =
            Vector2.zero;

        particles[0].rectTransform.localScale =
            Vector3.one * m_maxScaleA;
    }


    // ==========================================
    // Particle Effect B
    // ==========================================

    private IEnumerator ParticleEffectB()
    {
        var particles = new List<FallingParticle>();

        float spawnTimer = 0f;

        while (GetProgress() < 1f ||
               particles.Count > 0)
        {
            float deltaTime = Time.unscaledDeltaTime;

            float progress = GetProgress();

            // 1. 신규 파티클 생성
            if (progress < 1f)
            {
                spawnTimer -= deltaTime;

                if (spawnTimer <= 0f)
                {
                    particles.Add(CreateFallingParticle());

                    spawnTimer = Mathf.Max(
                        0.01f,
                        m_spawnInterval
                    );
                }
            }

            // 2. 기존 파티클 상태 갱신
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var particle = particles[i];

                particle.Elapsed += deltaTime;

                float t = Mathf.Clamp01(
                    particle.Elapsed / particle.LifeTime
                );

                // 아래 방향으로 이동
                particle.Image.rectTransform.anchoredPosition =
                    particle.OriginPosition +
                    Vector2.down * m_particleFallDistance * t;

                // 크기 감소
                float scale = Mathf.Lerp(
                    particle.OriginScale,
                    0f,
                    t
                );

                particle.Image.rectTransform.localScale =
                    Vector3.one * scale;

                // 투명도 감소
                SetParticleAlpha(
                    particle.Image,
                    Mathf.Lerp(m_particleAlpha, 0f, t)
                );

                // 수명 종료
                if (t >= 1f)
                {
                    Destroy(particle.Image.gameObject);

                    particles.RemoveAt(i);
                }
            }

            yield return null;
        }
    }

    private FallingParticle CreateFallingParticle()
    {
        var image = CreateParticle();

        var particle = new FallingParticle()
        {
            Image = image,

            OriginPosition = RandomParticlePosition(),

            OriginScale = Random.Range(
                m_minScaleB,
                m_maxScaleB
            ),

            LifeTime = Mathf.Max(
                0.01f,
                m_particleLifeTime * Random.Range(0.7f, 1.3f)
            ),

            Elapsed = 0f
        };

        image.rectTransform.anchoredPosition =
            particle.OriginPosition;

        image.rectTransform.localScale =
            Vector3.one * particle.OriginScale;

        SetParticleAlpha(image, m_particleAlpha);

        return particle;
    }
}