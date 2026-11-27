using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 예약 카드의 UI를 관리한다.
/// - 예약 시 ReservedPanelSlot에서 독립적인 CardSlot을 획득한다.
/// - 카드 실행/예약 취소 Result를 재생할 때 예약 슬롯을 반환한다.
/// - 사용 연출은 별도 시각 복제본을 사용하며, 풀 소유 슬롯/버튼의 부모를 변경하지 않는다.
/// 실제 예약 Flow, 에테르 소비, Card의 영역 변경은 이 클래스의 책임이 아니다.
/// </summary>
public class FlowScheduleUIManager : BaseUI<FlowScheduleManager>
{
    [Header("Reserved cards")]
    [SerializeField] private ReservedPanelSlot m_reservedPanelSlot;

    [Header("Card use animation (optional)")]
    [SerializeField] private RectTransform m_motionRoot;
    [SerializeField] private Transform m_centerPosition;
    [SerializeField, Min(0f)] private float m_centerDuration = 0.25f;
    [SerializeField, Min(0f)] private float m_parabolaDuration = 0.7f;
    [SerializeField, Range(0f, 1f)] private float m_arcHeightRatio = 0.4f;
    [SerializeField, Min(0f)] private float m_minArcHeight = 40f;

    [Header("Reservation cancellation")]
    [SerializeField, Min(0f)] private float m_cancelDuration = 0.4f;

    private CharacterUIManager m_characterUIManager;
    private MonsterUIManager m_monsterUIManager;

    // 연출 중 일시적으로 생성한 복제본만 추적한다. 예약 CardSlot은 패널이 소유한다.
    private readonly HashSet<GameObject> m_motionVisuals = new HashSet<GameObject>();

    public override void Initialize()
    {
        if (m_reservedPanelSlot == null)
        {
            Debug.LogError($"{nameof(FlowScheduleUIManager)}: ReservedPanelSlot 참조가 없습니다.", this);
            return;
        }

        m_reservedPanelSlot.gameObject.SetActive(true);
    }

    public override void InitializeReference(MasterManager masterManager)
    {
        base.InitializeReference(masterManager);
        m_characterUIManager = masterManager.CharacterUIManager;
        m_monsterUIManager = masterManager.MonsterUIManager;
    }

    public override void DataInitialize()
    {
        // MasterManager의 초기화 순서상 ResourcesManager 연결은 DataInitialize 시점에 완료된다.
        if (m_reservedPanelSlot == null)
            return;

        m_reservedPanelSlot.Initialize(ResourcesManager);
        m_reservedPanelSlot.ClearCards();
    }

    /// <summary>
    /// 기존 MasterManager.RequestReservedCard(CardSlot, Unit) 호출부용 진입점.
    /// 손패 CardSlot을 이동/소유하지 않으며, Card 데이터만 참조한다.
    /// </summary>
    public bool ReservedCard(CardSlot handCardSlot)
    {
        return handCardSlot != null && ReservedCard(handCardSlot.Card);
    }

    /// <summary>
    /// 새 구조용 진입점. MasterManager에서 Card만 전달하도록 변경해도 된다.
    /// </summary>
    public bool ReservedCard(Card card)
    {
        if (card == null || m_reservedPanelSlot == null)
            return false;

        // AddCard는 Card 인스턴스를 키로 등록한다. 이미 등록된 Card에는 같은 슬롯을 반환한다.
        CardSlot slot = m_reservedPanelSlot.AddCard(card);
        if (slot == null)
            return false;

        // 이전 취소 페이드가 남은 재사용 슬롯도 정상적으로 표시되도록 초기화한다.
        ResetCanvasGroup(slot);
        return true;
    }

    /// <summary>
    /// UIDraw/Use 계층이 아니라 UIUseCardEvent에서 호출한다.
    /// 반환되는 IEnumerator를 UIFacade가 기다리므로 연출 완료 전 다음 단계로 넘어가지 않는다.
    /// </summary>
    public IEnumerator StartCardUse(Card card)
    {
        if (card == null || m_reservedPanelSlot == null)
            yield break;

        CardSlot reservedSlot = m_reservedPanelSlot.CardSlot(card);
        if (reservedSlot == null)
        {
            // 예: 일반 예약 슬롯을 사용하지 않는 궁극기 CardUseResult.
            // 다른 예약 슬롯을 잘못 제거하지 않고 정상적으로 종료한다.
            yield break;
        }

        // 연출 설정 또는 시전자 표시 위치가 없다면 UI의 예약 슬롯만 안전하게 정리한다.
        if (m_motionRoot == null || card.Unit == null ||
            !TryGetCasterWorldPosition(card.Unit, out Vector3 casterWorld))
        {
            m_reservedPanelSlot.ReleaseObject(card);
            yield break;
        }

        // 레이아웃 갱신 후 현재 화면상의 슬롯 위치를 취득한다.
        Canvas.ForceUpdateCanvases();
        Vector3 slotWorld = reservedSlot.transform.position;

        // 풀 소유 객체를 이동시키지 않는다. 연출이 끝나면 즉시 파괴할 복제본만 생성한다.
        GameObject visual = Instantiate(reservedSlot.gameObject, m_motionRoot, true);
        if (visual == null)
        {
            m_reservedPanelSlot.ReleaseObject(card);
            yield break;
        }

        m_motionVisuals.Add(visual);
        RectTransform visualRect = visual.GetComponent<RectTransform>();
        if (visualRect == null)
        {
            m_motionVisuals.Remove(visual);
            Destroy(visual);
            m_reservedPanelSlot.ReleaseObject(card);
            yield break;
        }

        CanvasGroup visualGroup = EnsureCanvasGroup(visual);
        visualGroup.alpha = 1f;
        visualGroup.interactable = false;
        visualGroup.blocksRaycasts = false;

        // 모든 위치를 m_motionRoot의 로컬 공간으로 환산한다.
        Vector3 start = ToMotionLocal(slotWorld);
        Vector3 center = m_centerPosition != null
            ? ToMotionLocal(m_centerPosition.position)
            : new Vector3(m_motionRoot.rect.center.x, m_motionRoot.rect.center.y, 0f);
        Vector3 end = ToMotionLocal(casterWorld);

        visualRect.localPosition = start;
        visualRect.SetAsLastSibling();
        Vector3 startScale = visualRect.localScale;

        // 이제 원래 예약 슬롯은 자신의 패널 풀에 반환한다.
        // 화면에는 위에서 만든 복제본만 남아 연출을 수행한다.
        m_reservedPanelSlot.ReleaseObject(card);

        try
        {
            Vector3 centerScale = startScale * 2f;
            Vector3 endScale = startScale * 0.1f;

            yield return MoveAndScale(
                visualRect, start, center, startScale, centerScale, m_centerDuration);

            float arcHeight = Mathf.Max(
                m_minArcHeight,
                m_motionRoot.rect.height * m_arcHeightRatio);

            yield return MoveParabola(
                visualRect, center, end, arcHeight,
                centerScale, endScale, m_parabolaDuration);
        }
        finally
        {
            m_motionVisuals.Remove(visual);
            if (visual != null)
                Destroy(visual);
        }

        yield return null;
    }

    /// <summary>
    /// UIReservedCardCancel에서 호출한다. 여러 예약 카드의 Fade를 동시에 재생한다.
    /// 중복 Card 및 이미 제거된 Card는 안전하게 무시한다.
    /// </summary>
    public IEnumerator CancelReservation(List<Card> cards)
    {
        if (cards == null || cards.Count == 0 || m_reservedPanelSlot == null)
            yield break;

        List<Card> foundCards = new List<Card>();
        List<CardSlot> foundSlots = new List<CardSlot>();
        List<CanvasGroup> groups = new List<CanvasGroup>();
        HashSet<Card> visited = new HashSet<Card>();

        foreach (Card card in cards)
        {
            if (card == null || !visited.Add(card))
                continue;

            CardSlot slot = m_reservedPanelSlot.CardSlot(card);
            if (slot == null)
                continue;

            CanvasGroup group = EnsureCanvasGroup(slot.gameObject);
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            foundCards.Add(card);
            foundSlots.Add(slot);
            groups.Add(group);
        }

        if (foundCards.Count == 0)
            yield break;

        try
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0f, m_cancelDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float alpha = 1f - t;

                for (int i = 0; i < groups.Count; i++)
                {
                    // 다른 Flow가 이미 슬롯을 회수한 경우, 재사용된 다른 Card를 건드리지 않는다.
                    if (foundSlots[i] != null && foundSlots[i].Card == foundCards[i])
                        groups[i].alpha = alpha;
                }

                yield return null;
            }
        }
        finally
        {
            for (int i = 0; i < foundCards.Count; i++)
            {
                // 패널 반환 전에 재사용 시 남지 않도록 알파 상태를 원복한다.
                if (foundSlots[i] != null && foundSlots[i].Card == foundCards[i])
                {
                    ResetCanvasGroup(foundSlots[i]);
                    m_reservedPanelSlot.ReleaseObject(foundCards[i]);
                }
            }
        }
    }

    private bool TryGetCasterWorldPosition(Unit unit, out Vector3 worldPosition)
    {
        worldPosition = Vector3.zero;
        if (unit == null) return false;

        try
        {
            if (unit.IsCharacter)
            {
                if (m_characterUIManager == null) return false;
                worldPosition = m_characterUIManager.UnitTransformPosition(unit);
            }
            else
            {
                if (m_monsterUIManager == null) return false;
                worldPosition = m_monsterUIManager.UnitPos(unit);
            }
            return true;
        }
        catch (KeyNotFoundException)
        {
            // 캐스터가 이미 UI에서 제거된 경우에도 카드 예약 슬롯은 정리해야 한다.
            Debug.LogWarning($"{nameof(FlowScheduleUIManager)}: 시전자 UI를 찾지 못해 카드 사용 연출을 생략합니다.", this);
            return false;
        }
    }

    private Vector3 ToMotionLocal(Vector3 worldPosition)
    {
        Vector3 local = m_motionRoot.InverseTransformPoint(worldPosition);
        return new Vector3(local.x, local.y, 0f);
    }

    private static CanvasGroup EnsureCanvasGroup(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null)
            group = target.AddComponent<CanvasGroup>();
        return group;
    }

    private static void ResetCanvasGroup(CardSlot slot)
    {
        CanvasGroup group = slot.GetComponent<CanvasGroup>();
        if (group == null) return;

        group.alpha = 1f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private static IEnumerator MoveAndScale(
        RectTransform target,
        Vector3 start, Vector3 end,
        Vector3 startScale, Vector3 endScale,
        float duration)
    {
        if (duration <= 0f)
        {
            target.localPosition = end;
            target.localScale = endScale;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            target.localPosition = Vector3.Lerp(start, end, t);
            target.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }

        target.localPosition = end;
        target.localScale = endScale;
    }

    private static IEnumerator MoveParabola(
        RectTransform target,
        Vector3 start, Vector3 end,
        float arcHeight,
        Vector3 startScale, Vector3 endScale,
        float duration)
    {
        if (duration <= 0f)
        {
            target.localPosition = end;
            target.localScale = endScale;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += 4f * arcHeight * t * (1f - t);

            target.localPosition = position;
            target.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }

        target.localPosition = end;
        target.localScale = endScale;
    }

    private void OnDestroy()
    {
        // 소유 매니저가 파괴될 때 연출 복제본까지 정리한다.
        // MonoBehaviour.enabled=false여도 외부(MasterManager)에서 실행하는 코루틴은 계속될 수 있으므로
        // OnDisable에서 복제본을 강제로 파괴하지 않는다.
        foreach (GameObject visual in m_motionVisuals)
        {
            if (visual != null)
                Destroy(visual);
        }
        m_motionVisuals.Clear();
    }
}