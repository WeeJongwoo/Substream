using System;
using System.Collections.Generic;
using TMPro.EditorUtilities;
using UnityEngine;
using UnityEngine.UI;

// Single owner of the pooled CardSlot instances belonging to one panel.
public abstract class CardPanelSlot : MonoBehaviour
{
    [Header("Slot prefab / pooling")]
    [SerializeField] protected CardSlot m_cardSlot;
    [SerializeField] protected int m_slotMaxCount = 8; // Prewarm count; NOT the maximum number of active cards.
    [SerializeField] protected Transform m_slotPoolTransform;
    [SerializeField] protected Transform m_gridTranform;
    [SerializeField] protected GridLayoutGroup m_gridLayoutGroup;

    protected virtual bool AllowInput => false;
    protected virtual float BaseVisualScale => 1f;

    protected readonly Dictionary<Card, CardSlot> m_active = new Dictionary<Card, CardSlot>();
    protected readonly Stack<CardSlot> m_inactive = new Stack<CardSlot>();
    protected readonly HashSet<CardSlot> m_owned = new HashSet<CardSlot>();

    protected ResourceManager m_resources;
    protected bool m_initialized;

    public event Action<CardSlot> CardClicked;
    public int Count => m_active.Count;
    public Transform GridTransform => m_gridTranform;

    public virtual void Initialize(ResourceManager resources)
    {
        if (resources == null) throw new ArgumentNullException(nameof(resources));
        m_resources = resources;
        if (m_initialized) return;

        if (m_cardSlot == null || m_gridTranform == null || m_slotPoolTransform == null)
            throw new InvalidOperationException($"{name}: CardPanelSlot inspector references are missing.");

        m_initialized = true;
        for (int i = 0; i < m_gridTranform.childCount; i++)
        {
            Destroy(m_gridTranform.GetChild(i).gameObject);
        }
        for (int i = 0; i < Mathf.Max(0, m_slotMaxCount); i++)
        {
            CardSlot slot = Instantiate(m_cardSlot, m_slotPoolTransform, false);
            slot.Initialize(); // 프리팹 생성 직후 1회: Awake에 의존하지 않는다.
            slot.Unbind();
            m_owned.Add(slot);
            slot.gameObject.SetActive(false);
            m_inactive.Push(slot);
        }
    }

    public virtual CardSlot AddCard(Card card)
    {
        if (!m_initialized) throw new InvalidOperationException($"{name}: Initialize() not called.");
        if (card == null) return null;
        if (m_active.TryGetValue(card, out var existing)) return existing;

        CardSlot slot = Acquire();
        int costType = card.CardData.Cost % 3;

        slot.Bind(
            card,
            m_resources.Card_Cost(costType),
            m_resources.Card_Image(1001), // Existing placeholder; replace with the actual card illustration lookup.
            m_resources.Card_Frame(costType),
            AllowInput,
            BaseVisualScale);

        m_active.Add(card, slot);
        if (AllowInput) slot.Clicked += ForwardClick;
        slot.transform.SetAsLastSibling();
        return slot;
    }

    public virtual bool RemoveCard(Card card)
    {
        if (card == null || !m_active.TryGetValue(card, out var slot)) return false;
        m_active.Remove(card);
        ReleaseOwnedSlot(slot);
        return true;
    }

    public bool TryGetSlot(Card card, out CardSlot slot)
    {
        if (card == null)
        {
            slot = null;
            return false;
        }
        return m_active.TryGetValue(card, out slot);
    }

    public virtual void ClearCards()
    {
        var cards = new List<Card>(m_active.Keys);
        foreach (Card card in cards) RemoveCard(card);
    }

    public virtual void ReplaceCards(IReadOnlyList<Card> cards)
    {
        ClearCards();
        if (cards == null) return;
        foreach (Card card in cards) AddCard(card);
    }

    protected CardSlot Acquire()
    {
        CardSlot slot;
        if (m_inactive.Count > 0)
            slot = m_inactive.Pop();
        else
        {
            slot = Instantiate(m_cardSlot, m_slotPoolTransform, false);
            m_owned.Add(slot);
        }

        // 프리웜 슬롯에는 영향이 없고, 새로 Instantiate한 슬롯은 여기서 초기화된다.
        slot.Initialize();
        if (slot.IsBound)
            throw new InvalidOperationException($"{name}: Pool에 바인딩된 CardSlot이 존재합니다.");

        slot.transform.SetParent(m_gridTranform, false);
        slot.gameObject.SetActive(true);
        return slot;
    }

    private void ReleaseOwnedSlot(CardSlot slot)
    {
        if (slot == null || !m_owned.Contains(slot))
            throw new InvalidOperationException($"{name}: Trying to release a slot not owned by this panel.");

        slot.Clicked -= ForwardClick;
        slot.Unbind();
        slot.transform.SetParent(m_slotPoolTransform, false);
        slot.gameObject.SetActive(false);
        m_inactive.Push(slot);
    }

    protected void ForwardClick(CardSlot slot)
    {
        if (slot == null || !slot.IsBound) return;
        if (m_active.TryGetValue(slot.Card, out var activeSlot) && activeSlot == slot)
            CardClicked?.Invoke(slot);
    }
}
