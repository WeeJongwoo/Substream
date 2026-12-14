using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class RogLikeRunManager : MonoBehaviour
{
    [SerializeField]
    private GameManager gameManager;

    public RogueLikeRunData runData = new RogueLikeRunData();

    public void Awake()
    {
        RogLikeRunManager clone = FindAnyObjectByType<RogLikeRunManager>();
        if (clone != null)
        {
            Destroy(this);
        }
        SearchGameManager();
    }

    public void OnEnable()
    {
        SearchGameManager();
    }

    private void SearchGameManager()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
        }
        else
        {
            StartCoroutine(SearchGameManagerCor());
        }
    }

    private IEnumerator SearchGameManagerCor()
    {
        yield return new WaitForSecondsRealtime(2f);

        SearchGameManager();
    }

    public void InitializeData()
    {
        // 신규 RunData 생성
        runData = new RogueLikeRunData();
    }

    public void InitializeUnits(IReadOnlyList<SelectedUnitData> selectedUnits)
    {
        if (selectedUnits == null)
            throw new ArgumentNullException(nameof(selectedUnits));

        if (selectedUnits.Count == 0 || selectedUnits.Count > 4)
            throw new InvalidOperationException("Invalid party size.");

        var units = new List<UnitRunSaveData>();

        var unitIDs = new HashSet<int>();
        var positions = new HashSet<int>();

        foreach (var selectedUnit in selectedUnits)
        {
            int id = selectedUnit.UnitID;
            int position = selectedUnit.Position;

            if (position < 1 || position > 4)
                throw new InvalidOperationException(
                    $"Invalid Position : {position}");

            if (!unitIDs.Add(id))
                throw new InvalidOperationException(
                    $"Duplicated UnitID : {id}");

            if (!positions.Add(position))
                throw new InvalidOperationException(
                    $"Duplicated Position : {position}");

            var unit = gameManager.DataBaseManager.UnitTable(id);

            if (unit == null)
                throw new InvalidOperationException(
                    $"UnitData not found : {id}");

            var unitSaveData = new UnitRunSaveData()
            {
                UnitID = id,
                Position = position,
                IsDead = false,
                CurrentHP = unit.HP,
                SkillPoint = 0,
                Assimilation = 0,
                IsSkillUpgraded = false
            };

            units.Add(unitSaveData);
        }

        runData.Units = units;
    }

    public void InitializeCards()
    {
        if (runData == null)
            throw new InvalidOperationException(
                "RunData is not initialized.");

        if (runData.Units == null || runData.Units.Count == 0)
            throw new InvalidOperationException(
                "Units are not initialized.");

        var cards = new List<CardRunSaveData>();

        var useCardTableList = gameManager.DataBaseManager
            .UseCardDataBase.UseCardTableList;

        foreach (var unit in runData.Units)
        {
            var unitCards = useCardTableList
                .Where(a => a.UnitID == unit.UnitID);

            foreach (var card in unitCards)
            {
                for (int i = 0; i < card.Count; i++)
                {
                    var cardSaveData = new CardRunSaveData()
                    {
                        UnitID = card.UnitID,
                        CardID = card.CardID,
                        IsUpgrade = false,
                        MemoryImprintRate = 0
                    };

                    cards.Add(cardSaveData);
                }
            }
        }

        runData.Cards = cards;
    }

    public void InitializeProgression()
    {
        // 3. 로그라이트 성장 효과 적용

    }

    public void InitializeResources()
    {
        // 4. 초기 자원 설정
        runData.Credit = 100;
    }

    public void InitializeOparts()
    {
        // 5. 초기 오파츠 설정
    }

    public void InitializeParty(RogueLikeRunData runData)
    {
        gameManager.ReloadNormalCheckpoint();
    }

    public void UpdateData()
    {
        gameManager.CommitNormalRun(runData);  
    }
}
