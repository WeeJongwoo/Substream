using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PageManager : MonoBehaviour
{
    [SerializeField] private UIPage m_rootPage;

    private Stack<UIPage> m_pageStack = new();

    private bool m_isTransitioning;

    public UIPage CurrentPage =>
        m_pageStack.Count > 0 ? m_pageStack.Peek() : null;

    public bool CanGoBack =>
        m_pageStack.Count > 1 && !m_isTransitioning;

    public bool IsTransitioning => m_isTransitioning;

    public int Depth => m_pageStack.Count;

    [SerializeField]
    private List<UIPage> m_allUIPage;

    private void Start()
    {
        foreach (var page in m_allUIPage)
        {
            page.gameObject.SetActive(false);
        }

        m_pageStack.Push(m_rootPage);

        m_rootPage.gameObject.SetActive(true);
        m_rootPage.SetPage(true);
    }

    // 새로운 Page 진입
    public void OpenPage(UIPage page)
    {
        if (m_isTransitioning || page == null)
            return;

        if (m_pageStack.Contains(page))
            return;

        m_isTransitioning = true;

        StartCoroutine(PushPage(page));
    }

    // 이전 Page로 돌아가기
    public void GoBack()
    {
        if (!CanGoBack)
            return;

        m_isTransitioning = true;

        StartCoroutine(PopPage());
    }

    private IEnumerator PushPage(UIPage nextPage)
    {
        UIPage previousPage = CurrentPage;

        yield return Transition(previousPage, nextPage);

        m_pageStack.Push(nextPage);

        nextPage.SetPage(true);

        m_isTransitioning = false;
    }

    private IEnumerator PopPage()
    {
        UIPage previousPage = m_pageStack.Pop();
        UIPage nextPage = m_pageStack.Peek();

        yield return Transition(previousPage, nextPage);

        nextPage.SetPage(true);

        m_isTransitioning = false;
    }

    private IEnumerator Transition(UIPage previousPage, UIPage nextPage)
    {
        previousPage.SetPage(false);
        nextPage.SetPage(false);

        // 새로운 Page를 기존 Page보다 위에 배치
        nextPage.transform.SetAsLastSibling();

        // 배경별 중첩 FadeIn 및 Contents 표현
        if (nextPage == m_rootPage)
        {
            nextPage.gameObject.SetActive(true);
        }
        else
        {
            yield return nextPage.FadeIn();
        }

        // 전환 완료 후 기존 Page 비활성화
        previousPage.gameObject.SetActive(false);
    }
}
