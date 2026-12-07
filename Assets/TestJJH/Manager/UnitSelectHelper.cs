using Spine;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Spine.Unity.Editor.SkeletonBaker.BoneWeightContainer;

public enum EUnitSelectResultType
{
    Waiting,
    Unit,
    NoTarget,
    Discard
}

public struct UnitSelectResult
{
    public EUnitSelectResultType Type;
    public Unit Unit;

    public UnitSelectResult(EUnitSelectResultType type, Unit unit = null)
    {
        Type = type;
        Unit = unit;
    }
}

/// <summary>
/// 카드가 지정할 Unit을 입력받는 UI 서비스.
/// - 카드 사용/예약 및 대상 유효성 최종 검사는 CardUIManager/MasterManager의 책임이다.
/// - Initialize -> DataInitialize/RefreshTargets -> BeginSelection -> TryGetSelection -> EndSelection
/// - 씬 종료 또는 명시적 재초기화 시 Release를 호출한다.
/// - Awake/OnDestroy/OnDisable 및 Unity의 자동 수명 콜백에 의존하지 않는다.
/// </summary>
public sealed class UnitSelectHelper : MonoBehaviour
{
    [Header("Unit sources")]
    [SerializeField] private UnitManagingSystem m_characterManager;
    [SerializeField] private UnitManagingSystem m_monsterManager;
    [SerializeField] private CharacterUIManager m_characterUIManager;
    [SerializeField] private MonsterUIManager m_monsterUIManager;

    [Header("Selection UI")]
    [SerializeField] private GameObject m_selectPanel;
    [SerializeField] private GameObject m_selectScope;
    [SerializeField] private Button m_selectNoneButton;
    [SerializeField] private Button m_selectAbandonButton;
    [SerializeField] private Vector3 m_scopeWorldOffset = new Vector3(0f, -250f, 0f);
    [Tooltip("선택 패널의 배경·장식 Graphic만 등록합니다. 대상 없음/버리기 Button 그래픽은 등록하지 마세요.")]
    [SerializeField] private Graphic[] m_inputPassThroughGraphics;

    // Helper가 등록한 리스너만 정확하게 제거하기 위한 정보.
    private sealed class UnitSlotBinding
    {
        public Unit Unit;
        public Button SelectButton;
        public UnityAction ClickHandler;
        public EventTrigger Trigger;
        public EventTrigger.Entry EnterEntry;
        public EventTrigger.Entry ExitEntry;
    }

    private readonly Dictionary<UnitSlot, UnitSlotBinding> m_bindings =
    new Dictionary<UnitSlot, UnitSlotBinding>();
    private readonly List<RaycastResult> m_raycastResults = new List<RaycastResult>();

    private UnitSelectResult m_pendingResult;
    private UnitSlot m_hoveredSlot;
    private bool m_initialized;
    private bool m_selecting;
    private bool m_targetIsCharacter;
    private bool m_allowNoTarget;
    private bool m_allowDiscard;

    public bool IsSelecting => m_selecting;

    /// <summary>
    /// 프리팹의 UI 버튼 리스너를 명시적으로 최초 1회 연결한다.
    /// UnitSlot은 다른 UIManager의 DataInitialize 이후 RefreshTargets에서 수집한다.
    /// </summary>
    public void Initialize()
    {
        if (m_initialized)
            return;

        if (m_selectPanel == null || m_selectScope == null ||
            m_selectNoneButton == null || m_selectAbandonButton == null)
        {
            throw new InvalidOperationException(
                $"{name}: UnitSelectHelper 선택 UI Inspector 참조가 누락되었습니다.");
        }

        // 선택용 배경 이미지가 카드·유닛의 클릭과 Hover를 가로채지 않게 한다.
        // 선택 버튼의 Image는 그대로 Raycast 대상이어야 한다.
        Graphic panelGraphic = m_selectPanel.GetComponent<Graphic>();
        if (panelGraphic != null)
            panelGraphic.raycastTarget = false;

        if (m_inputPassThroughGraphics != null)
        {
            foreach (Graphic graphic in m_inputPassThroughGraphics)
                if (graphic != null) graphic.raycastTarget = false;
        }

        // 유닛 선택 범위는 순수 시각화이므로 입력을 가로채지 않는다.
        foreach (Graphic graphic in m_selectScope.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        m_initialized = true;
        m_selectNoneButton.onClick.AddListener(HandleNoTarget);
        m_selectAbandonButton.onClick.AddListener(HandleDiscard);
        EndSelection();
    }

    public void DataInitialize()
    {
        EnsureInitialized();
        RefreshTargets();
    }

    /// <summary>
    /// 웨이브 변경/UnitSlot 재생성 후, Character/Monster UI의 슬롯 구성이 완료된 시점에 호출한다.
    /// 이전에 선택 중이었다면 안전하게 선택을 종료한다.
    /// </summary>
    public void RefreshTargets()
    {
        EnsureInitialized();
        EndSelection();
        UnregisterUnitSlots();

        if (m_characterManager == null || m_monsterManager == null ||
            m_characterUIManager == null || m_monsterUIManager == null)
        {
            throw new InvalidOperationException(
                $"{name}: 유닛 모델/유닛 UI Inspector 참조가 누락되었습니다.");
        }

        foreach (Unit unit in m_characterManager.Units)
            RegisterUnitSlot(unit);

        foreach (Unit unit in m_monsterManager.Units)
            RegisterUnitSlot(unit);
    }

    /// <summary>
    /// 카드 선택 시작. targetIsCharacter는 숫자키 탐색과 유효 후보 하이라이트에 사용된다.
    /// 클릭/드래그로 전달된 유닛의 최종 카드 적합성은 CardUIManager가 검사한다.
    /// </summary>
    public void BeginSelection(
        bool targetIsCharacter,
        bool allowNoTarget,
        bool allowDiscard = true)
    {
        EnsureInitialized();
        EndSelection();

        m_selecting = true;
        m_targetIsCharacter = targetIsCharacter;
        m_allowNoTarget = allowNoTarget;
        m_allowDiscard = allowDiscard;
        ResetSelector();

        m_selectPanel.SetActive(true);
        m_selectNoneButton.gameObject.SetActive(allowNoTarget);
        m_selectAbandonButton.gameObject.SetActive(allowDiscard);
    }

    /// <summary>선택 취소/성공/턴 종료를 포함한 모든 종료 경로에서 호출한다.</summary>
    public void EndSelection()
    {
        if (!m_initialized)
            return;

        m_selecting = false;
        m_allowNoTarget = false;
        m_allowDiscard = false;
        ResetSelector();
        TurnOffSelectScope();
        m_selectPanel.SetActive(false);
        m_selectNoneButton.gameObject.SetActive(false);
        m_selectAbandonButton.gameObject.SetActive(false);
    }

    public void ResetSelector()
    {
        m_pendingResult = new UnitSelectResult(EUnitSelectResultType.Waiting);
    }

    /// <summary>완성된 선택 결과를 한 번만 전달한다. 잘못된 선택이면 호출자가 계속 대기할 수 있다.</summary>
    public bool TryGetSelection(out UnitSelectResult result)
    {
        if (!m_selecting || m_pendingResult.Type == EUnitSelectResultType.Waiting)
        {
            result = default;
            return false;
        }

        result = m_pendingResult;
        ResetSelector();
        return true;
    }

    /// <summary>
    /// 선택 중 CardUIManager의 코루틴이 매 프레임 1회 호출한다.
    /// 숫자 1~4는 해당 편의 Unit.Position 1~4에 대응한다.
    /// </summary>
    public void PollKeyboardInput()
    {
        if (!m_selecting || m_pendingResult.Type != EUnitSelectResultType.Waiting)
            return;

        int position = ReadPositionKey();
        if (position < 1)
            return;

        foreach (var binding in m_bindings.Values)
        {
            Unit unit = binding.Unit;
            if (unit == null || unit.IsDead || unit.IsCharacter != m_targetIsCharacter)
                continue;
            if (unit.Position != position)
                continue;

            Submit(new UnitSelectResult(EUnitSelectResultType.Unit, unit));
            return;
        }
    }

    /// <summary>
    /// 기존 카드 드래그 종료 이벤트와 연동하는 명시적 진입점.
    /// 자동 콜백이 아니므로 실제 드래그 발생 객체의 EndDrag 이벤트에서 호출해야 한다.
    /// </summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!m_selecting || eventData == null || EventSystem.current == null ||
            m_pendingResult.Type != EUnitSelectResultType.Waiting)
            return;

        m_raycastResults.Clear();
        EventSystem.current.RaycastAll(eventData, m_raycastResults);

        foreach (RaycastResult hit in m_raycastResults)
        {
            if (hit.gameObject == null)
                continue;

            UnitSlot slot = hit.gameObject.GetComponentInParent<UnitSlot>();
            if (slot == null || !m_bindings.TryGetValue(slot, out UnitSlotBinding binding))
                continue;

            Submit(new UnitSelectResult(EUnitSelectResultType.Unit, binding.Unit));
            break;
        }

        m_raycastResults.Clear();
    }

    /// <summary>
    /// 프리팹/씬을 재사용하거나 전투 이벤트 구독을 명시적으로 해제할 때 호출한다.
    /// 이 메서드는 Unity OnDestroy와 별개로 실행된다.
    /// </summary>
    public void Release()
    {
        if (!m_initialized)
            return;

        EndSelection();
        UnregisterUnitSlots();
        m_selectNoneButton.onClick.RemoveListener(HandleNoTarget);
        m_selectAbandonButton.onClick.RemoveListener(HandleDiscard);
        m_raycastResults.Clear();
        m_initialized = false;
    }

    private void RegisterUnitSlot(Unit unit)
    {
        if (unit == null)
            return;

        UnitSlot slot;
        try
        {
            slot = unit.IsCharacter
                ? m_characterUIManager.UnitSlot(unit)
                : m_monsterUIManager.UnitSlot(unit);
        }
        catch (KeyNotFoundException)
        {
            // 사망 후 UI 제거 중인 유닛 또는 웨이브 UI 초기화 전의 유닛.
            Debug.LogWarning($"{name}: {unit.IdentitierKey} 유닛의 UI 슬롯을 찾지 못했습니다.", this);
            return;
        }

        if (slot == null || m_bindings.ContainsKey(slot))
            return;

        Button selectButton = slot.SelectButton;
        EventTrigger trigger = slot.EventTrigger;
        if (selectButton == null)
        {
            Debug.LogWarning($"{name}: UnitSlot의 선택 버튼이 없습니다.", slot);
            return;
        }

        UnitSlot capturedSlot = slot;
        UnityAction clickHandler = () => HandleUnitClick(capturedSlot);
        selectButton.onClick.AddListener(clickHandler);

        var binding = new UnitSlotBinding
        {
            Unit = unit,
            SelectButton = selectButton,
            ClickHandler = clickHandler,
            Trigger = trigger
        };

        if (trigger != null)
        {
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => HandleUnitPointerEnter(capturedSlot));
            trigger.triggers.Add(enter);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => HandleUnitPointerExit(capturedSlot));
            trigger.triggers.Add(exit);

            binding.EnterEntry = enter;
            binding.ExitEntry = exit;
        }

        m_bindings.Add(slot, binding);
    }

    private void UnregisterUnitSlots()
    {
        foreach (var binding in m_bindings.Values)
        {
            if (binding.SelectButton != null)
                binding.SelectButton.onClick.RemoveListener(binding.ClickHandler);

            if (binding.Trigger != null)
            {
                // 다른 UI 시스템의 EventTrigger Entry는 삭제하지 않는다.
                if (binding.EnterEntry != null)
                    binding.Trigger.triggers.Remove(binding.EnterEntry);
                if (binding.ExitEntry != null)
                    binding.Trigger.triggers.Remove(binding.ExitEntry);
            }
        }
        m_bindings.Clear();
    }

    private void HandleUnitClick(UnitSlot slot)
    {
        if (!m_selecting || !m_bindings.TryGetValue(slot, out UnitSlotBinding binding))
            return;

        // 타겟 적합성 검증은 CardUIManager.ProcessSelection에서 수행한다.
        Submit(new UnitSelectResult(EUnitSelectResultType.Unit, binding.Unit));
    }

    private void HandleUnitPointerEnter(UnitSlot slot)
    {
        if (!m_selecting || !m_bindings.TryGetValue(slot, out UnitSlotBinding binding))
            return;

        if (binding.Unit == null || binding.Unit.IsDead ||
            binding.Unit.IsCharacter != m_targetIsCharacter)
            return;

        TurnOnSelectScope(slot);
    }

    private void HandleUnitPointerExit(UnitSlot slot)
    {
        if (m_hoveredSlot == slot)
            TurnOffSelectScope();
    }

    private void TurnOnSelectScope(UnitSlot slot)
    {
        m_hoveredSlot = slot;
        m_selectScope.transform.position = slot.transform.position + m_scopeWorldOffset;
        m_selectScope.SetActive(true);
    }

    private void TurnOffSelectScope()
    {
        m_hoveredSlot = null;
        if (m_selectScope != null)
            m_selectScope.SetActive(false);
    }

    private void HandleNoTarget()
    {
        if (m_selecting && m_allowNoTarget)
            Submit(new UnitSelectResult(EUnitSelectResultType.NoTarget));
    }

    private void HandleDiscard()
    {
        if (m_selecting && m_allowDiscard)
            Submit(new UnitSelectResult(EUnitSelectResultType.Discard));
    }

    private void Submit(UnitSelectResult result)
    {
        if (!m_selecting || m_pendingResult.Type != EUnitSelectResultType.Waiting)
            return;
        m_pendingResult = result;
    }

    private static int ReadPositionKey()
    {
        if (Input.GetKeyUp(KeyCode.Alpha1) || Input.GetKeyUp(KeyCode.Keypad1)) return 1;
        if (Input.GetKeyUp(KeyCode.Alpha2) || Input.GetKeyUp(KeyCode.Keypad2)) return 2;
        if (Input.GetKeyUp(KeyCode.Alpha3) || Input.GetKeyUp(KeyCode.Keypad3)) return 3;
        if (Input.GetKeyUp(KeyCode.Alpha4) || Input.GetKeyUp(KeyCode.Keypad4)) return 4;
        return -1;
    }

    private void EnsureInitialized()
    {
        if (!m_initialized)
            throw new InvalidOperationException($"{name}: Initialize()를 먼저 호출해야 합니다.");
    }
}