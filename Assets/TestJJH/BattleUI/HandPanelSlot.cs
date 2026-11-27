using Spine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class HandPanelSlot : CardPanelSlot
{
    private const float DEFAULT_CELL_WIDTH = 256f;
    private const float MIN_CELL_WIDTH = 75f;
    private const int DEFAULT_CARD_COUNT = 5;

    protected override bool AllowInput => true;
    protected override float BaseVisualScale => 1f;

    private CardSlot m_selectedSlot;
    public CardSlot SelectedSlot => m_selectedSlot;

    public bool SelectCard(CardSlot slot)
    {
        if (slot == null || !slot.IsBound ||
            !TryGetSlot(slot.Card, out CardSlot active) || active != slot)
            return false;

        if (m_selectedSlot == slot) 
            return false;

        if (m_selectedSlot != null)
        {
            // 다른 카드로 선택을 옮길 때 이전 카드는 원래 크기로 돌아간다.
            m_selectedSlot.ClearHover();
            m_selectedSlot.SetSelected(false);
            m_selectedSlot.SetSortingPriority(false, 0);
        }

        m_selectedSlot = slot;
        m_selectedSlot.SetSelected(true);
        m_selectedSlot.SetSortingPriority(true, 0);
        return true;
    }

    public void ClearSelection()
    {
        if (m_selectedSlot == null)
            return;

        m_selectedSlot.ClearHover();
        m_selectedSlot.SetSelected(false);
        m_selectedSlot.SetSortingPriority(false, 0);
        m_selectedSlot = null;
    }

    public override bool RemoveCard(Card card)
    {
        if (card != null &&
            m_selectedSlot != null &&
            m_selectedSlot.Card == card)
        {
            ClearSelection();
        }

        bool removed = base.RemoveCard(card);

        if (removed)
        {
            RefreshGridLayout();
        }

        return removed;
    }

    public override void ClearCards()
    {
        ClearSelection();
        base.ClearCards();
    }

    public override void ReplaceCards(IReadOnlyList<Card> cards)
    {
        ClearSelection();
        base.ReplaceCards(cards);
    }

    private void RefreshGridLayout()
    {
        float cellWidth = DEFAULT_CELL_WIDTH;

        if (Count > DEFAULT_CARD_COUNT)
        {
            float availableWidth =
                DEFAULT_CELL_WIDTH * DEFAULT_CARD_COUNT
                - DEFAULT_CELL_WIDTH;

            cellWidth = Mathf.Max(
                MIN_CELL_WIDTH,
                availableWidth / (Count - 1)
            );
        }

        Vector2 cellSize = m_gridLayoutGroup.cellSize;
        cellSize.x = cellWidth;

        m_gridLayoutGroup.cellSize = cellSize;
    }

    public override CardSlot AddCard(Card card)
    {
        CardSlot slot = base.AddCard(card);

        RefreshGridLayout();
        slot.SetSortingPriority(false, 0);
        return slot;
    }
}