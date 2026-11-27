using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardSlot : UIObject, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private Button m_cardButton;
    [SerializeField] private RectTransform m_visualRoot;
    [SerializeField] private Image m_costImage;
    [SerializeField] private Text m_cardText;
    [SerializeField] private Text m_cardName;
    [SerializeField] private Image m_cardIllust;
    [SerializeField] private Image m_cardFrame;

    [Header("Hand hover")]
    [SerializeField] private float m_hoverY = 100f;
    [SerializeField] private float m_hoverScaleMultiplier = 1.3f;

    
    [SerializeField]
    private Canvas m_canvas;

    public void SetSortingPriority(bool isFront, int priority)
    {
        m_canvas.overrideSorting = isFront;
        m_canvas.sortingOrder = isFront ? (11 + priority) : 10;
    }

    private Card m_card;
    private bool m_initialized;
    private bool m_canInteract;
    private bool m_selected;
    private bool m_hovered;
    private float m_baseScale = 1f;
    private Vector2 m_baseAnchoredPosition;

    public event Action<CardSlot> Clicked;
    
    public Card Card => m_card;
    public bool IsBound => m_card != null;
    public bool IsSelected => m_selected;
    public bool IsHovered => m_hovered;
    public Button Button => m_cardButton;

    // Compatibility with the current FlowScheduleUIManager / other legacy calls.
    public Card s_card => m_card;
    public Sprite costSprite => m_costImage.sprite;
    public Sprite cardIllust => m_cardIllust.sprite;
    public Sprite cardFrame => m_cardFrame.sprite;


    /// <summary>
    /// 생성 직후 CardPanelSlot이 명시적으로 호출한다. 반복 호출해도 안전하다.
    /// 이 시점에는 Button의 onClick 리스너를 등록하지 않는다.
    /// </summary>
    public void Initialize()
    {
        if (m_initialized)
            return;

        if (m_cardButton == null || m_costImage == null || m_cardText == null ||
            m_cardName == null || m_cardIllust == null || m_cardFrame == null)
        {
            throw new InvalidOperationException($"{name}: CardSlot의 Inspector 참조가 누락되었습니다.");
        }

        if (m_visualRoot == null)
            m_visualRoot = m_cardButton.transform as RectTransform;

        if (m_visualRoot == null)
            throw new InvalidOperationException($"{name}: VisualRoot가 RectTransform이 아닙니다.");

        m_baseAnchoredPosition = m_visualRoot.anchoredPosition;
        m_cardButton.interactable = false;
        m_initialized = true;
    }

    public void Bind(Card card, Sprite costSprite, Sprite illustration, Sprite frame,
        bool interactive, float baseScale)
    {
        if (!m_initialized)
            throw new InvalidOperationException($"{name}: Bind 이전에 Initialize()를 호출해야 합니다.");
        if (card == null)
            throw new ArgumentNullException(nameof(card));
        if (IsBound)
            throw new InvalidOperationException($"{name}: 이미 Card에 바인딩된 슬롯입니다. Unbind() 이후 재사용하세요.");

        m_card = card;
        m_canInteract = interactive;
        m_selected = false;
        m_hovered = false;
        m_baseScale = baseScale;

        m_cardName.text = card.CardData.Name;
        m_cardText.text = card.CardData.CardText;
        m_costImage.sprite = costSprite;
        m_cardIllust.sprite = illustration;
        m_cardFrame.sprite = frame;

        m_cardButton.interactable = interactive;
        if (interactive)
            m_cardButton.onClick.AddListener(HandleButtonClick);

        UpdateVisual();
    }

    public void Unbind()
    {
        if (!m_initialized)
            return;

        // RemoveAllListeners()는 프리팹/다른 시스템의 리스너까지 제거하므로 사용하지 않는다.
        m_cardButton.onClick.RemoveListener(HandleButtonClick);
        Clicked = null;

        m_card = null;
        m_canInteract = false;
        m_selected = false;
        m_hovered = false;
        m_baseScale = 1f;
        m_cardButton.interactable = false;

        UpdateVisual();
    }

    public void SetSelected(bool value)
    {
        m_selected = m_canInteract && IsBound && value;
        UpdateVisual();
    }

    public void ClearHover()
    {
        m_hovered = false;
        UpdateVisual();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!m_canInteract || !IsBound)
            return;

        m_hovered = true;
        UpdateVisual();
        SetSortingPriority(true, 1);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!m_canInteract || !IsBound)
            return;

        m_hovered = false;
        UpdateVisual();
        if(!m_selected) SetSortingPriority(false, 0);
    }

    private void HandleButtonClick()
    {
        if (!m_canInteract || !IsBound)
            return;

        Clicked?.Invoke(this);
    }

    private void UpdateVisual()
    {
        if (!m_initialized)
            return;

        bool raised = m_canInteract && (m_selected || m_hovered);
        m_visualRoot.anchoredPosition = m_baseAnchoredPosition +
            (raised ? Vector2.up * m_hoverY : Vector2.zero);

        float scale = m_baseScale * (raised ? m_hoverScaleMultiplier : 1f);
        m_visualRoot.localScale = Vector3.one * scale;
    }
}
