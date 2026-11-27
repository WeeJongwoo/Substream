using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Coordinator only: updates panels, connects a hand-card click to target selection,
// and forwards a finished selection to MasterManager.
public class CardUIManager : BaseUI<CardManager>
{
    [Header("Battle Entry")]
    [SerializeField, Min(0f)]
    private float m_handEntryDelay = 0.5f;

    [Header("Target selection")]
    [SerializeField] private UnitSelectHelper m_unitSelectHelper;
    [SerializeField] private HandPanelSlot m_handPanelSlot;

    [Header("Collection browser")]
    [SerializeField] private DeckGraveyardCardPanelSlot m_deckGraveyardCardPanelSlotPrefab;
    [SerializeField] private Transform m_deckSlot;
    [SerializeField] private Transform m_graveyardSlot;
    [SerializeField] private GameObject m_deckGraveyardPanel;
    [SerializeField] private GameObject m_deckPanel;
    [SerializeField] private GameObject m_graveyardPanel;
    [SerializeField] private Button m_viewDeckButton;
    [SerializeField] private Button m_closeCardPanelButton;
    [SerializeField] private Button m_selectDeckButton;
    [SerializeField] private Button m_selectGraveyardButton;

    [Header("Feedback")]
    [SerializeField] private Image m_textMessageImage;
    [SerializeField] private Text m_textMessageText;

    private readonly Dictionary<Unit, DeckGraveyardCardPanelSlot> m_deckPanels =
        new Dictionary<Unit, DeckGraveyardCardPanelSlot>();
    private readonly Dictionary<Unit, DeckGraveyardCardPanelSlot> m_graveyardPanels =
        new Dictionary<Unit, DeckGraveyardCardPanelSlot>();

    private TurnManager m_turnManager;
    private Unit m_displayedUnit;
    private CardSlot m_selectedSlot;
    private Coroutine m_selectionRoutine;
    private Coroutine m_messageRoutine;
    private bool m_collectionDirty = true;
    private bool m_initialized;

    public override void Initialize()
    {
        if (m_initialized) return;
        m_initialized = true;

        m_unitSelectHelper.Initialize();

        m_viewDeckButton.onClick.AddListener(OpenCollection);
        m_closeCardPanelButton.onClick.AddListener(CloseCollection);
        m_selectDeckButton.onClick.AddListener(ShowDeck);
        m_selectGraveyardButton.onClick.AddListener(ShowGraveyard);

        m_deckGraveyardPanel.SetActive(false);
    }

    public override void DataInitialize()
    {
        m_turnManager = m_masterManager.TurnManager;
        m_handPanelSlot.gameObject.SetActive(false);
        m_handPanelSlot.Initialize(ResourcesManager);
        m_handPanelSlot.CardClicked += OnHandCardClicked;
        m_unitSelectHelper.DataInitialize();

        foreach (var entry in m_model.Deck)
        {
            if (!entry.Key.IsCharacter) continue;
            var panel = Instantiate(m_deckGraveyardCardPanelSlotPrefab, m_deckSlot, false);
            panel.Initialize(ResourcesManager);
            m_deckPanels.Add(entry.Key, panel);
        }

        foreach (var entry in m_model.Graveyard)
        {
            if (!entry.Key.IsCharacter) continue;
            var panel = Instantiate(m_deckGraveyardCardPanelSlotPrefab, m_graveyardSlot, false);
            panel.Initialize(ResourcesManager);
            m_graveyardPanels.Add(entry.Key, panel);
        }
        m_collectionDirty = true;
    }

    public override void Synchronization()
    {
        RefreshCurrentTurnHand();

        DeckAndGraveyardGridUpdate();
    }

    public override void OnTurnEnd()
    {
        RefreshCurrentTurnHand();

        DeckAndGraveyardGridUpdate();
    }

    public IEnumerator PlayInitialHandEntry()
    {
        // 추후 카드 등장 애니메이션으로 교체할 부분
        yield return new WaitForSecondsRealtime(
            m_handEntryDelay
        );

        m_handPanelSlot.gameObject.SetActive(true);

        // TODO:
        // CardSlot별 등장 애니메이션
        // 순차적인 카드 이동 및 확대
        // 카드 등장 사운드
    }

    // Call from UIDrawCardEvent. 'replaceHand' must be true for a fresh turn hand,
    // and false for extra card draw effects.
    public IEnumerator DrawNewHandCard(Unit drawer, List<Card> cards, bool replaceHand = false)
    {
        if (drawer == null || !drawer.IsCharacter) yield break;

        if (replaceHand || m_displayedUnit != drawer)
        {
            CancelSelection();
            m_handPanelSlot.ClearCards();
            m_displayedUnit = drawer;
        }

        if (cards != null)
        {
            foreach (Card card in cards)
            {
                m_handPanelSlot.AddCard(card);
                // Insert a draw animation here when available; keep UIFacade's yield contract.
            }
        }

        DeckAndGraveyardGridUpdate();
        yield break;
    }

    // Note: called by MasterManager when card reservation/discard changes a collection.
    public void DeckAndGraveyardGridUpdate()
    {
        m_collectionDirty = true;
        if (m_deckGraveyardPanel.activeSelf) RefreshVisibleCollection();
    }

    public void TurnInputLockOn()
    {
        CancelSelection();
    }

    private void RefreshCurrentTurnHand()
    {
        // 기존 카드 및 대상 선택 종료
        CancelSelection();

        Unit currentUnit = m_turnManager != null
            ? m_turnManager.CurrentTurnUnit
            : null;

        // 몬스터 턴 또는 유효하지 않은 턴
        if (currentUnit == null || !currentUnit.IsCharacter)
        {
            m_handPanelSlot.ClearCards();
            m_displayedUnit = null;

            return;
        }

        // 캐릭터의 Hand 데이터 조회
        if (!m_model.Hand.TryGetValue(
            currentUnit,
            out var hand))
        {
            m_handPanelSlot.ClearCards();
            m_displayedUnit = null;

            return;
        }

        // 현재 턴의 캐릭터 카드 표시
        m_displayedUnit = currentUnit;

        m_handPanelSlot.ReplaceCards(hand);
    }

    /// <summary>
    /// 웨이브/유닛 UI 슬롯 재생성 완료 후 외부에서 명시적으로 호출한다.
    /// 현재 카드를 선택 중이면 먼저 취소한다.
    /// </summary>
    public void RefreshUnitSelectionTargets()
    {
        CancelSelection();
        m_unitSelectHelper.RefreshTargets();
    }

    private void OnHandCardClicked(CardSlot slot)
    {
        if (slot == null || slot.Card == null ||
            m_turnManager.IsTurnInputLocked)
            return;

        // 동일 카드 재선택 시 선택 취소
        if (m_selectedSlot == slot)
        {
            CancelSelection();
            return;
        }

        // 기존 카드 및 대상 선택 취소
        CancelSelection();

        if (!m_handPanelSlot.SelectCard(slot))
            return;

        m_selectedSlot = slot;

        m_selectionRoutine = StartCoroutine(
            SelectionRoutine(slot, slot.Card)
        );
    }

    private IEnumerator SelectionRoutine(CardSlot selectedSlot, Card selectedCard)
    {
        m_unitSelectHelper.BeginSelection(
            targetIsCharacter: TargetsCharacters(selectedCard),
            allowNoTarget: !RequiresTarget(selectedCard));

        while (m_unitSelectHelper.IsSelecting &&
               m_selectedSlot == selectedSlot && selectedSlot.Card == selectedCard)
        {
            if (m_turnManager.IsTurnInputLocked) break;

            m_unitSelectHelper.PollKeyboardInput();

            if (m_unitSelectHelper.TryGetSelection(out UnitSelectResult selection) &&
                ProcessSelection(selectedSlot, selectedCard, selection))
            {
                break;
            }
            yield return null;
        }

        // Cleanup without stopping the running coroutine itself.
        m_selectionRoutine = null;
        ResetSelectionUI();
    }

    private bool ProcessSelection(CardSlot slot, Card card, UnitSelectResult selection)
    {
        switch (selection.Type)
        {
            case EUnitSelectResultType.Discard:
                if (m_turnManager.IsTurnInputLocked) return false;
                m_masterManager.DiscardCard(card);
                m_handPanelSlot.RemoveCard(card);
                DeckAndGraveyardGridUpdate();
                return true;

            case EUnitSelectResultType.NoTarget:
                if (RequiresTarget(card))
                {
                    ShowMessage("대상을 선택해야 합니다.");
                    return false;
                }
                return TryReserve(slot, card, null);

            case EUnitSelectResultType.Unit:
                if (selection.Unit == null || selection.Unit.IsDead ||
                    selection.Unit.IsCharacter != TargetsCharacters(card))
                {
                    ShowMessage("잘못된 대상입니다.");
                    return false;
                }
                return TryReserve(slot, card, selection.Unit);
        }
        return false;
    }

    private bool TryReserve(CardSlot slot, Card card, Unit target)
    {
        // Preserve the existing MasterManager(CardSlot, Unit) contract.
        // It copies card artwork to its own ReservedPanelSlot BEFORE we release the hand slot.
        if (!m_masterManager.RequestReservedCard(slot, target))
        {
            ShowMessage("카드를 예약할 수 없습니다.");
            return false;
        }

        m_handPanelSlot.RemoveCard(card);
        return true;
    }

    private static bool RequiresTarget(Card card)
    {
        return card.CardData.SelectType != ESelectType.E_NONE &&
               card.CardData.SelectType != ESelectType.E_SELF;
    }

    private static bool TargetsCharacters(Card card)
    {
        bool isEnemy = card.CardData.SelectType == ESelectType.E_ENEMY;
        return isEnemy ? !card.Unit.IsCharacter : card.Unit.IsCharacter;
    }

    private void CancelSelection()
    {
        if (m_selectionRoutine != null)
        {
            StopCoroutine(m_selectionRoutine);
            m_selectionRoutine = null;
        }
        ResetSelectionUI();
    }

    private void ResetSelectionUI()
    {
        m_selectedSlot = null;
        m_handPanelSlot.ClearSelection();
        m_unitSelectHelper.EndSelection();
    }

    private void OpenCollection()
    {
        m_deckGraveyardPanel.SetActive(true);
        ShowDeck();
    }

    private void CloseCollection() => m_deckGraveyardPanel.SetActive(false);

    private void ShowDeck()
    {
        m_deckPanel.SetActive(true);
        m_graveyardPanel.SetActive(false);
        RefreshVisibleCollection();
    }

    private void ShowGraveyard()
    {
        m_deckPanel.SetActive(false);
        m_graveyardPanel.SetActive(true);
        RefreshVisibleCollection();
    }

    private void RefreshVisibleCollection()
    {
        if (!m_collectionDirty || !m_deckGraveyardPanel.activeSelf) return;

        // Rebuild both collections once when anything changed; skip this work while closed.
        foreach (var pair in m_deckPanels)
            pair.Value.ReplaceCards(m_model.Deck[pair.Key]);
        foreach (var pair in m_graveyardPanels)
            pair.Value.ReplaceCards(m_model.Graveyard[pair.Key]);
        m_collectionDirty = false;
    }

    private void ShowMessage(string message)
    {
        if (m_messageRoutine != null) StopCoroutine(m_messageRoutine);
        m_messageRoutine = StartCoroutine(MessageRoutine(message));
    }

    private IEnumerator MessageRoutine(string message)
    {
        if (m_textMessageText == null || m_textMessageImage == null) yield break;
        m_textMessageText.text = message;
        float time = 0f;
        const float duration = 1.4f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(time / duration);
            m_textMessageImage.color = new Color(0f, 0f, 0f, alpha);
            m_textMessageText.color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }
        m_messageRoutine = null;
    }

    private void OnDisable()
    {
        if (m_initialized && m_turnManager != null)
            CancelSelection();
    }

    /// <summary>
    /// 전투 UI가 종료될 때 명시적으로 호출한다. 씬 제거 이벤트에 의존하지 않는다.
    /// 씬을 재사용해 새 전투를 시작한다면 UI 패널의 DataInitialize도 별도로 재구성해야 한다.
    /// </summary>
    public void Release()
    {
        if (!m_initialized) return;

        CancelSelection();
        m_unitSelectHelper.Release();

        if (m_handPanelSlot != null)
            m_handPanelSlot.CardClicked -= OnHandCardClicked;
        if (m_viewDeckButton != null)
            m_viewDeckButton.onClick.RemoveListener(OpenCollection);
        if (m_closeCardPanelButton != null)
            m_closeCardPanelButton.onClick.RemoveListener(CloseCollection);
        if (m_selectDeckButton != null)
            m_selectDeckButton.onClick.RemoveListener(ShowDeck);
        if (m_selectGraveyardButton != null)
            m_selectGraveyardButton.onClick.RemoveListener(ShowGraveyard);

        if (m_messageRoutine != null)
        {
            StopCoroutine(m_messageRoutine);
            m_messageRoutine = null;
        }
        m_initialized = false;
    }
}
