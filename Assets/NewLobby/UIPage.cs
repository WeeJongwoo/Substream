using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIPage : MonoBehaviour
{
    [SerializeField]
    protected List<CanvasGroup> m_backgrounds = new();

    [SerializeField]
    protected CanvasGroup m_contents;

    [SerializeField]
    protected CanvasGroup m_pageGroup;

    [SerializeField, Min(0.01f)]
    protected float m_fadeDuration = 0.15f;

    [SerializeField, Range(0f, 1f)]
    protected float m_nextLayerTiming = 2f / 3f;

    public virtual IEnumerator FadeIn()
    {
        float duration = Mathf.Max(0.01f, m_fadeDuration);
        float interval = duration * m_nextLayerTiming;

        float contentsStartTime =
            m_backgrounds.Count * interval;

        float totalDuration =
            contentsStartTime + duration;

        // 초기화
        SetPage(false);

        foreach (CanvasGroup background in m_backgrounds)
            background.alpha = 0f;

        m_contents.alpha = 0f;
        m_contents.gameObject.SetActive(false);

        gameObject.SetActive(true);

        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            // 각 배경의 FadeIn 처리
            for (int i = 0; i < m_backgrounds.Count; i++)
            {
                float startTime = i * interval;

                float progress = Mathf.Clamp01(
                    (elapsed - startTime) / duration
                );

                m_backgrounds[i].alpha = progress;
            }

            // Contents 등장
            if (elapsed >= contentsStartTime)
            {
                if (!m_contents.gameObject.activeSelf)
                    m_contents.gameObject.SetActive(true);

                m_contents.alpha = Mathf.Clamp01(
                    (elapsed - contentsStartTime) / duration
                );
            }

            yield return null;
        }

        // 최종 상태 보장
        foreach (CanvasGroup background in m_backgrounds)
            background.alpha = 1f;

        m_contents.gameObject.SetActive(true);
        m_contents.alpha = 1f;
    }

    public virtual void SetPage(bool value)
    {
        m_pageGroup.interactable = value;
        m_pageGroup.blocksRaycasts = value;
    }
}
