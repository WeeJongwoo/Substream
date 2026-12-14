using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GoBack : MonoBehaviour
{
    [SerializeField]
    private Button m_homeButton;

    [SerializeField]
    private PageManager m_pageManager;

    private void Awake()
    {
        m_homeButton.onClick.AddListener(m_pageManager.GoBack);
    }
}
