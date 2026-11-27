using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Text;
using UnityEngine.TextCore.Text;

public class TurnUIManager : BaseUI<TurnManager>
{
    [SerializeField]
    private GameObject m_portraitPrefab;
    [SerializeField]
    private List<PortraitSlot> m_portraits;
    [SerializeField]
    private Transform m_portraitsParent;

    [SerializeField]
    private PortraitSlot m_currentTurnUnitPortrait;

    private CharacterUIManager m_characterUIManager;
    private MonsterUIManager m_monsterUIManager;


    [SerializeField]
    private Button m_turnEndButton;
    [SerializeField]
    private Text m_turnText;
    [SerializeField]
    private Text m_aetherText2;
    [SerializeField]
    private Text m_aetherText3;
    private StringBuilder m_stringBuilder = new StringBuilder(32);

    [SerializeField]
    private Transform m_aetherText;

    public override void Initialize() 
    {
        m_portraits = new List<PortraitSlot>();

        m_turnEndButton.onClick.AddListener(() => {
            if (!m_model.IsTurnInputLocked)
                m_masterManager.RequestSetTurn();
        });
    }

    public override void InitializeReference(MasterManager masterManager)
    {
        m_masterManager = masterManager;
        m_characterUIManager = masterManager.CharacterUIManager;
        m_monsterUIManager = masterManager.MonsterUIManager;
    }

    public override void DataInitialize()
    {
        m_portraits.Clear();

        foreach (var unit in m_model.Units)
        {
            PortraitSlot NPS = Instantiate(m_portraitPrefab).GetComponent<PortraitSlot>();
            NPS.transform.parent = m_portraitsParent;
            NPS.transform.localScale = Vector3.one;
            NPS.transform.localPosition = Vector3.zero;
            m_portraits.Add(NPS);
        }

        SetRoundAetherInfo();
        SetPlayerTurnUI();

        if (m_model.CurrentTurnUnit == null)
            return;

        SetPortrait();
        SetNowTurnIndicator();
    }

    [SerializeField]
    private Text m_availableAetherText;

    public void RefreshAvailableAether()
    {
        if (m_availableAetherText == null)
            return;

        m_availableAetherText.text =
            m_model.CurrentAetherCount.ToString();
    }

    private void SetPlayerTurnUI()
    {
        Unit currentUnit = m_model.CurrentTurnUnit;

        bool isCharacterTurn =
            currentUnit != null &&
            currentUnit.IsCharacter;

        m_aetherText.gameObject.SetActive(isCharacterTurn);
        m_turnEndButton.gameObject.SetActive(isCharacterTurn);
    }

    public void SetRoundAetherInfo()
    {
        m_stringBuilder.Clear();
        m_stringBuilder
            .Append("Round ")
            .Append(m_model.RoundCount);
        m_turnText.text = m_stringBuilder.ToString();

        m_stringBuilder.Clear();
        m_stringBuilder
            .Append(m_model.CurrentAetherCount);
        m_aetherText2.text = m_stringBuilder.ToString();

        m_stringBuilder.Clear();
        m_stringBuilder
            .Append(m_model.CurrentTurnMaxAetherCount);
        m_aetherText3.text = m_stringBuilder.ToString();
    }


    public IEnumerator ChangeAetherInfo(
        bool ChangePossessed, bool ChangeMax,
        int PossessedPrevious, int PossessedCurrent,
        int MaxPrevious, int MaxCurrent)
    {
        const float stepDuration = 0.08f;

        bool possessedChanged =
            PossessedPrevious != PossessedCurrent;

        bool maxChanged =
            MaxPrevious != MaxCurrent;

        // 실제 변경이 없으면 연출 생략
        if (!possessedChanged && !maxChanged)
            yield break;

        int possessed = PossessedPrevious;
        int max = MaxPrevious;

        // 변경 전 수치부터 출력
        if (possessedChanged)
            m_aetherText2.text = possessed.ToString();

        if (maxChanged)
            m_aetherText3.text = max.ToString();

        // 두 수치 중 변경 폭이 큰 쪽을 기준으로 반복
        int stepCount = Mathf.Max(
            Mathf.Abs(PossessedCurrent - PossessedPrevious),
            Mathf.Abs(MaxCurrent - MaxPrevious)
        );

        for (int i = 0; i < stepCount; i++)
        {
            yield return new WaitForSecondsRealtime(stepDuration);

            // 보유 에테르 변경
            if (possessed != PossessedCurrent)
            {
                possessed += possessed < PossessedCurrent ? 1 : -1;
                m_aetherText2.text = possessed.ToString();
            }

            // 최대 에테르 변경
            if (max != MaxCurrent)
            {
                max += max < MaxCurrent ? 1 : -1;
                m_aetherText3.text = max.ToString();
            }
        }
    }


    public void SetPortrait()
    {
        for (int i = m_model.Units.Count ; i < m_portraits.Count; i++)
        {
            m_portraits[i].gameObject.SetActive(false);
        }
                
        m_currentTurnUnitPortrait.Portrait.sprite = ResourcesManager.Unit_Portrait(m_model.CurrentTurnUnit.IngameUnitID());
        m_currentTurnUnitPortrait.NameText.text = ((UnitTableData)m_model.CurrentTurnUnit).Name;

        int j = 0;
        foreach (var unit in m_model.Units)
        {
            m_portraits[j].Portrait.sprite = ResourcesManager.Unit_Portrait(unit.IngameUnitID());
            m_portraits[j].NameText.text = ((UnitTableData)unit).Name;
            if (unit.IsCharacter) m_portraits[j].Arrow.color = Color.blue;
            else m_portraits[j].Arrow.color = Color.red;
            j++;
        }
    }

    public override void OnTurnEnd()
    {
        SetPlayerTurnUI();

        if (m_model.CurrentTurnUnit == null)
            return;

        SetPortrait();
        SetNowTurnIndicator();
    }

    public override void OnRoundEnd()
    {
        SetRoundAetherInfo();
    }

    public void SetNowTurnIndicator()
    {
        m_characterUIManager.SetNowTurnIndicator(m_model.CurrentTurnUnit);
        m_monsterUIManager.SetNowTurnIndicator(m_model.CurrentTurnUnit);
    }

    public override IEnumerator UnitDying(Unit unit)
    {
        SetPortrait();
        yield return null;
    }
}
