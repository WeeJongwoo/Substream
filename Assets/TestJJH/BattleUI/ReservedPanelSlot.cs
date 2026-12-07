using System;

public sealed class ReservedPanelSlot : CardPanelSlot
{
    protected override bool AllowInput => false;
    protected override float BaseVisualScale => 1f;

    // Compatibility-style names, now safe and based on Card object identity.
    public CardSlot CardSlot(Card card)
    {
        return TryGetSlot(card, out CardSlot slot) ? slot : null;
    }

    public bool ReleaseObject(Card card)
    {
        return RemoveCard(card);
    }

    public override CardSlot AddCard(Card card)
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

        slot.SetSortingPriority(false, 0);

        m_active.Add(card, slot);
        if (AllowInput) slot.Clicked += ForwardClick;
        slot.transform.SetAsFirstSibling();
        return slot;
    }
}
