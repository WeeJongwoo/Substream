using Spine.Unity;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public readonly struct SelectedUnitData
{
    public int UnitID { get; }
    public int Position { get; }

    public SelectedUnitData(int unitID, int position)
    {
        UnitID = unitID;
        Position = position;
    }
}

public class SelectCharacter : MonoBehaviour
{
    private GameManager gameManager;

    [SerializeField]
    private PageManager m_pageManager;

    [SerializeField]
    private CRTShutdown m_crtShutdown;
    
    [SerializeField]
    private StartRogLikeLoadPage m_startRogLikeLoad;

    [Header("PositionSlot")]
    [SerializeField]
    private Button m_positionSlot1;
    [SerializeField]
    private Button m_positionSlot2;
    [SerializeField]
    private Button m_positionSlot3;
    [SerializeField]
    private Button m_positionSlot4;

    [Header("CharacterSlot")]
    [SerializeField]
    private GameObject m_characterPanel;
    [SerializeField]
    private List<CharacterSelectButton> m_characterButtonList;

    [Header("Button")]
    [SerializeField]
    private Button m_return;
    [SerializeField]
    private Button m_goHone;
    [SerializeField]
    private Button m_start;
    [SerializeField]
    private Button m_remove;

    [Header("Spine")]
    [SerializeField]
    private Transform m_spinePool;
    [SerializeField]
    private List<SkeletonAnimation> m_spine;
    [SerializeField]
    private Vector3 m_spineOffset = new Vector3(-10f, -300f, -1f);

    [Header("Info")]
    [SerializeField]
    private GameObject m_infoPanel;
    [SerializeField]
    private Text m_name;
    [SerializeField]
    private Image m_unitArt;
    [SerializeField]
    private Button m_decide;

    [Header("Game Start")]
    [SerializeField, Range(1, 4)]
    private int m_minimumPartySize = 4;

    [Header("Position Animation")]

    [SerializeField, Min(0.01f)]
    private float m_slotMoveDuration = 0.3f;
    [SerializeField]
    private Vector3 m_slotFocusPosition = Vector3.zero;

    private Vector3 m_slotOriginPosition;
    private Button m_focusedSlot;
    private bool m_isSlotAnimating = false;
    private Coroutine m_slotMoveCoroutine;

    private int m_selectPosition = 0;
    private CharacterSelectButton m_previewCharacter;
    private bool m_isInitialized = false;
    private bool m_isStarting = false;

    // 확정된 임시 파티 편성 데이터
    private readonly List<SelectedUnitData> m_selectedUnits = new();

    // UnitID를 통한 캐릭터 Button 접근
    private readonly Dictionary<int, CharacterSelectButton>m_characterDictionary = new();

    public void Update()
    {
        if (Input.GetKeyDown(KeyCode.V))
        {
            StartCoroutine(m_crtShutdown.Shutdown());
        }
    }

    private void Awake()
    {
        gameManager = GameManager.Instance;

        if (gameManager == null || !gameManager.IsReady)
        {
            Debug.LogError("GameManager is not ready.", this);
            return;
        }

        InitializePositionButtons();
        InitializeCharacterButtons();
        InitializeControlButtons();

        m_isInitialized = true;
    }

    private void OnEnable()
    {
        if (!m_isInitialized) return;

        m_positionSlot1.gameObject.SetActive(true);
        m_positionSlot2.gameObject.SetActive(true);
        m_positionSlot3.gameObject.SetActive(true);
        m_positionSlot4.gameObject.SetActive(true);

        CloseSelection();
    }

    // ==========================================
    // Button Initialization
    // ==========================================

    private void InitializePositionButtons()
    {
        m_positionSlot1.onClick.RemoveAllListeners();
        m_positionSlot2.onClick.RemoveAllListeners();
        m_positionSlot3.onClick.RemoveAllListeners();
        m_positionSlot4.onClick.RemoveAllListeners();

        m_positionSlot1.onClick.AddListener(() => SelectPosition(1));
        m_positionSlot2.onClick.AddListener(() => SelectPosition(2));
        m_positionSlot3.onClick.AddListener(() => SelectPosition(3));
        m_positionSlot4.onClick.AddListener(() => SelectPosition(4));
    }

    private void InitializeCharacterButtons()
    {
        m_characterDictionary.Clear();

        // 모든 Spine 객체를 최초 Pool로 반환
        foreach (var spine in m_spine)
        {
            if (spine == null) continue;

            spine.transform.SetParent(m_spinePool, false);
            spine.gameObject.SetActive(false);
        }

        for (int i = 0; i < m_characterButtonList.Count; i++)
        {
            int id = i + 1;
            var characterButton = m_characterButtonList[i];
            var unitData = gameManager.DataBaseManager.UnitTable(id);
            characterButton.m_button.onClick.RemoveAllListeners();

            if (unitData == null)
            {
                characterButton.gameObject.SetActive(false);
                continue;
            }

            // Button과 Spine의 대응 관계 검증
            if (i >= m_spine.Count || m_spine[i] == null)
            {
                Debug.LogError($"Spine is missing. UnitID : {id}", this);

                characterButton.gameObject.SetActive(false);
                continue;
            }

            var spine = m_spine[i];

            characterButton.Initialize(unitData.ID, unitData, gameManager.ResourceManager.Unit_Portrait(id), spine);

            m_characterDictionary.Add(unitData.ID, characterButton);

            characterButton.gameObject.SetActive(true);

            characterButton.m_button.onClick.AddListener(() => {
                PreviewCharacter(characterButton);
            });
        }
    }

    private void InitializeControlButtons()
    {
        m_return.onClick.RemoveAllListeners();
        m_decide.onClick.RemoveAllListeners();
        m_start.onClick.RemoveAllListeners();

        m_return.onClick.AddListener(CancelSelection);
        m_decide.onClick.AddListener(Decide);
        m_start.onClick.AddListener(StartGame);

        if (m_remove != null)
        {
            m_remove.onClick.RemoveAllListeners();

            m_remove.onClick.AddListener(RemoveSelectedUnit);
        }
    }

    // ==========================================
    // Position Selection
    // ==========================================

    private void SelectPosition(int position)
    {
        if (m_isStarting || m_isSlotAnimating) return;
        if (m_selectPosition != 0) return;

        var button = PositionSlot(position);
        if (button == null) return;

        m_selectPosition = position;
        ClearPreview();

        // 현재 선택한 슬롯 및 기존 위치 저장
        m_focusedSlot = button;
        m_slotOriginPosition = button.transform.localPosition;
        m_isSlotAnimating = true;
        RefreshStartButton();
        
        m_goHone.gameObject.SetActive(false);
        m_slotMoveCoroutine = StartCoroutine(FocusSlot());
    }

    // ==========================================
    // Character Preview
    // ==========================================

    private void PreviewCharacter(
        CharacterSelectButton characterButton)
    {
        if (m_isStarting || m_isSlotAnimating)
            return;

        if (m_selectPosition == 0)
            return;

        if (characterButton == null)
            return;

        if (m_previewCharacter == characterButton)
            return;

        // 이전 미리보기 대상의 Mark 제거
        if (m_previewCharacter != null)
            m_previewCharacter.SetPreview(false);

        // 새로운 미리보기 대상 지정
        m_previewCharacter = characterButton;
        m_previewCharacter.SetPreview(true);
        
        var unitData = characterButton.m_unitTableData;
        m_infoPanel.SetActive(true);
        m_name.text = unitData.Name;
        m_unitArt.sprite = gameManager.ResourceManager.Unit_ART(unitData.ID);
        m_decide.interactable = true;
        
        RefreshSpines();
    }

    // ==========================================
    // Character Decision
    // ==========================================

    private void Decide()
    {
        if (m_isStarting || m_isSlotAnimating) return;

        if (m_selectPosition == 0) return;

        if (m_previewCharacter == null) return;

        int unitID = m_previewCharacter.num;
        int position = m_selectPosition;

        int previousPosition = GetUnitPosition(unitID);

        if (previousPosition != position)
        {
            m_selectedUnits.RemoveAll(a =>
                a.Position == position ||
                a.UnitID == unitID
            );

            m_selectedUnits.Add(
                new SelectedUnitData(unitID, position)
            );
        }

        ReturnFromSelection();
    }

    // ==========================================
    // Character Removal
    // ==========================================

    public void RemoveSelectedUnit()
    {
        if (m_isStarting || m_isSlotAnimating) return;

        if (m_selectPosition == 0) return;

        m_selectedUnits.RemoveAll(
            a => a.Position == m_selectPosition
        );

        ReturnFromSelection();
    }

    // ==========================================
    // Cancel Selection
    // ==========================================

    private void CancelSelection()
    {
        if (m_isStarting || m_isSlotAnimating)
            return;

        ReturnFromSelection();
    }

    private void CloseSelection()
    {
        if (m_focusedSlot != null)
        {
            m_focusedSlot.transform.localPosition =
                m_slotOriginPosition;
        }

        m_selectPosition = 0;
        ClearPreview();
        m_focusedSlot = null;
        m_isSlotAnimating = false;

        SetSlotVisibility();

        m_characterPanel.SetActive(false);
        m_infoPanel.SetActive(false);
        m_return.gameObject.SetActive(false);
        m_goHone.gameObject.SetActive(true);

        m_decide.interactable = false;

        if (m_remove != null)
            m_remove.gameObject.SetActive(false);

        RefreshFormation();
    }


    // ==========================================
    // Formation Refresh
    // ==========================================

    private void RefreshFormation()
    {
        RefreshCharacterButtons();
        RefreshSpines();
        RefreshStartButton();
    }

    private void RefreshCharacterButtons()
    {
        foreach (var pair in m_characterDictionary)
        {
            int position = GetUnitPosition(pair.Key);
            pair.Value.SetPosition(position);
        }
    }

    private void RefreshStartButton()
    {
        m_start.interactable =
        !m_isStarting &&
        !m_isSlotAnimating &&
        m_selectPosition == 0 &&
        m_selectedUnits.Count >= m_minimumPartySize;
    }

    // ==========================================
    // Spine Refresh
    // ==========================================

    private void RefreshSpines()
    {
        foreach (var pair in m_characterDictionary)
        {
            var characterButton = pair.Value;

            // 확정된 편성 위치
            int position = GetUnitPosition(pair.Key);

            if (m_previewCharacter != null && m_selectPosition != 0)
            {
                // 현재 미리보기 중인 캐릭터
                if (characterButton == m_previewCharacter)
                {
                    position = m_selectPosition;
                }

                // 기존 슬롯의 캐릭터는 임시 반환
                else if (position == m_selectPosition)
                {
                    position = 0;
                }
            }

            if (position == 0)
            {
                ReturnSpine(characterButton.Spine);
            }
            else
            {
                PlaceSpine(characterButton.Spine, position);
            }
        }
    }

    private void PlaceSpine(SkeletonAnimation spine, int position)
    {
        var button = PositionSlot(position);

        if (button == null || spine == null)
            return;

        var spineTransform = spine.transform;

        if (spineTransform.parent != button.transform)
        {
            spineTransform.SetParent(button.transform, false);
        }

        spineTransform.localPosition = m_spineOffset;

        if (!spine.gameObject.activeSelf)
            spine.gameObject.SetActive(true);
    }

    private void ReturnSpine(SkeletonAnimation spine)
    {
        if (spine == null) return;

        if (spine.gameObject.activeSelf)
            spine.gameObject.SetActive(false);

        if (spine.transform.parent != m_spinePool)
        {
            spine.transform.SetParent(
                m_spinePool, false);
        }
    }

    // ==========================================
    // Formation Data Search
    // ==========================================

    private int GetUnitPosition(int unitID)
    {
        foreach (var unit in m_selectedUnits)
        {
            if (unit.UnitID == unitID)
                return unit.Position;
        }

        return 0;
    }

    private int GetUnitIDAtPosition(int position)
    {
        foreach (var unit in m_selectedUnits)
        {
            if (unit.Position == position)
                return unit.UnitID;
        }

        return 0;
    }

    public Button PositionSlot(int num)
    {
        switch (num)
        {
            case 1:
                return m_positionSlot1;
            case 2:
                return m_positionSlot2;
            case 3:
                return m_positionSlot3;
            case 4:
                return m_positionSlot4;
            default:
                return null;
        }
    }

    // ==========================================
    // Formation Reset
    // ==========================================

    public void ResetFormation()
    {
        if (!m_isInitialized || m_isStarting) return;

        m_selectedUnits.Clear();

        CloseSelection();
    }

    private void ClearPreview()
    {
        if (m_previewCharacter != null)
            m_previewCharacter.SetPreview(false);

        m_previewCharacter = null;
    }

    // ==========================================
    // Game Start
    // ==========================================

    private void StartGame()
    {
        if (m_isStarting)
            return;

        if (m_selectPosition != 0)
            return;

        if (m_selectedUnits.Count < m_minimumPartySize)
            return;

        m_isStarting = true;

        RefreshStartButton();

        StartCoroutine(Shutdown());
    }

    private IEnumerator Shutdown()
    {
        yield return StartCoroutine(m_crtShutdown.Shutdown());

        var selectedUnits = new List<SelectedUnitData>(m_selectedUnits);

        m_pageManager.OpenPage(m_startRogLikeLoad);
        m_startRogLikeLoad.SavePartyData(selectedUnits);
    }

    private IEnumerator MoveSlot(Transform target, Vector3 destination)
    {
        Vector3 origin = target.localPosition;

        float duration = Mathf.Max(0.01f, m_slotMoveDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Ease Out Cubic
            float progress = 1f - Mathf.Pow(1f - t, 3f);

            target.localPosition = Vector3.Lerp(
                origin,
                destination,
                progress
            );

            yield return null;
        }

        target.localPosition = destination;
    }

    private void SetSlotVisibility(int position = 0)
    {
        m_positionSlot1.gameObject.SetActive(position == 0 || position == 1);
        m_positionSlot2.gameObject.SetActive(position == 0 || position == 2);
        m_positionSlot3.gameObject.SetActive(position == 0 || position == 3);
        m_positionSlot4.gameObject.SetActive(position == 0 || position == 4);
    }

    private IEnumerator FocusSlot()
    {
        // 선택한 슬롯만 활성화
        SetSlotVisibility(m_selectPosition);

        // 선택 슬롯 중앙으로 이동
        yield return MoveSlot(
            m_focusedSlot.transform,
            m_slotFocusPosition
        );

        // 캐릭터 선택 패널 활성화
        m_characterPanel.SetActive(true);
        m_return.gameObject.SetActive(true);
        m_infoPanel.SetActive(false);
        m_decide.interactable = false;

        if (m_remove != null)
        {
            m_remove.gameObject.SetActive(
                GetUnitIDAtPosition(m_selectPosition) != 0
            );
        }

        m_isSlotAnimating = false;
        m_slotMoveCoroutine = null;
    }

    private void ReturnFromSelection()
    {
        if (m_isSlotAnimating)
            return;

        if (m_focusedSlot == null)
        {
            CloseSelection();
            return;
        }

        m_isSlotAnimating = true;

        m_slotMoveCoroutine = StartCoroutine(RestoreSlot());
    }

    private IEnumerator RestoreSlot()
    {
        // 선택 관련 UI 숨김
        m_characterPanel.SetActive(false);
        m_infoPanel.SetActive(false);
        m_return.gameObject.SetActive(false);
        m_decide.interactable = false;

        if (m_remove != null)
            m_remove.gameObject.SetActive(false);

        // 미리보기 종료
        ClearPreview();

        // 확정된 편성 정보를 기준으로 Spine 재배치
        RefreshSpines();

        // 선택 슬롯을 원래 위치로 복귀
        yield return MoveSlot(m_focusedSlot.transform, m_slotOriginPosition);

        // 모든 슬롯 활성화
        SetSlotVisibility();

        m_isSlotAnimating = false;
        m_slotMoveCoroutine = null;

        // 최종 선택 상태 초기화
        CloseSelection();
    }

    private void OnDisable()
    {
        if (m_slotMoveCoroutine != null)
        {
            StopCoroutine(m_slotMoveCoroutine);
            m_slotMoveCoroutine = null;
        }

        if (m_focusedSlot != null)
        {
            m_focusedSlot.transform.localPosition =
                m_slotOriginPosition;
        }

        m_isSlotAnimating = false;
    }
}
