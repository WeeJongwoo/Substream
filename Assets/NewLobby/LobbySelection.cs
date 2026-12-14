using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class LobbySelection : MonoBehaviour
{
    [Header("PageManaging")]
    [SerializeField]
    private PageManager m_pageManager;
    [SerializeField]
    private UIPage m_unitSelectPage;
    [SerializeField]
    private UIPage m_encyclopediaPage;
    [SerializeField]
    private StartRogLikeLoadPage m_startRogLikeLoadPage;

    private GameObject m_selectedContent;

    [Header("Menus")]
    [SerializeField]
    private GameObject m_content1;
    [SerializeField]
    private GameObject m_content2;
    [SerializeField]
    private GameObject m_content3;

    [Header("Menu Button")]
    [SerializeField]
    private Button m_storyMod;
    [SerializeField]
    private Button m_rogLikeMod;
    [SerializeField]
    private Button m_encyclopedia;
    [SerializeField]
    private Button m_disconnect;

    [Header("Story Mod")]
    [SerializeField]
    private Button m_storyNew;
    [SerializeField]
    private Button m_storyContinue;
    [SerializeField]
    private Button m_storyReturn;

    [Header("RogLike")]
    [SerializeField]
    private Button m_rogLikeNew;
    [SerializeField]
    private Button m_rogLikeContinue;
    [SerializeField]
    private Button m_rogLiteMeta;
    [SerializeField]
    private Button m_rogLikeReturn;

    [SerializeField]
    private RogLikeRunManager m_roglikeRunManager;

    private Vector3 m_contentOrigin = new Vector3(0,360,0);
    private Vector3 m_contentInvisable = new Vector3(640,360,0);

    [SerializeField] private float m_moveDuration = 0.25f;

    public void Awake()
    {
        m_content1.SetActive(true);
        m_content2.SetActive(true);
        m_content3.SetActive(true);

        m_content1.transform.localPosition = m_contentOrigin;
        m_content2.transform.localPosition = m_contentInvisable;
        m_content3.transform.localPosition = m_contentInvisable;

        m_selectedContent = m_content1;

        m_storyMod.onClick.AddListener(() => 
        {
            StartChange(m_content2);
        });
        m_rogLikeMod.onClick.AddListener(() =>
        {
            StartChange(m_content3);
        });

        m_storyReturn.onClick.AddListener(() =>
        {
            StartChange(m_content1);
        });
        m_rogLikeReturn.onClick.AddListener(() =>
        {
            StartChange(m_content1);
        });

        m_disconnect.onClick.AddListener(Exit);

        m_rogLikeNew.onClick.AddListener(OpenNewRogLike);
        m_rogLikeContinue.onClick.AddListener(RogLikeContinue);

        m_encyclopedia.onClick.AddListener(OpenmEncyclopediaPage);
    }

    private void StartChange(GameObject content)
    {
        StartCoroutine(MoveContent(m_selectedContent, content));
        m_selectedContent = content;
    }

    private IEnumerator MoveContent(GameObject previous, GameObject next)
    {
        yield return MoveTo(previous, m_contentInvisable);
        yield return new WaitForSecondsRealtime(0.17f);
        yield return MoveTo(next, m_contentOrigin);
    }

    private IEnumerator MoveTo(GameObject target, Vector2 destination)
    {
        RectTransform rect = target.GetComponent<RectTransform>();

        Vector2 startPos = rect.localPosition;
        float elapsed = 0f;

        while (elapsed < m_moveDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / m_moveDuration);
            t *= t;

            rect.localPosition =
                Vector2.Lerp(startPos, destination, t);

            yield return null;
        }

        rect.localPosition = destination;
    }

    private void Exit()
    {
        Application.Quit();
#if UNITY_EDITOR
        EditorApplication.ExitPlaymode();
#endif
    }

    private void OpenNewRogLike()
    { 
        m_pageManager.OpenPage(m_unitSelectPage);
    }

    private void OpenmEncyclopediaPage()
    {
        m_pageManager.OpenPage(m_encyclopediaPage);
    }

    private void RogLikeContinue()
    {
        if (GameManager.Instance == null)
        {
            Debug.Log("gameManager못찾았음");
            return;
        }
        if (GameManager.Instance.RogueLikeRunData == null)
        {
            Debug.Log("저장된 기록 없음");
            return;
        }
        if (GameManager.Instance.RogueLikeRunData.CurrentNodeID > -1)
        {
            m_pageManager.OpenPage(m_startRogLikeLoadPage);
        }
        else 
        {
            Debug.Log("정상 저장되지 않았습니다.");
            return;
        }
    }
}
