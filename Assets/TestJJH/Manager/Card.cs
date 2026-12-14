using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System;
using Unity.VisualScripting;

[Serializable]
public class Card
{
    [SerializeField]
    private Unit m_unit;
    [SerializeField]
    private CardTableData m_cardData;

    private float m_recordAmount;

    private float m_memoryImprintRate;

    public float MemoryImprintRate => m_memoryImprintRate;

    private bool m_isUpgrade = false;

    public bool ISUpgrade => m_isUpgrade;   

    public float RecordedAmount()
    {
        return m_recordAmount;
    }

    public void Record(float amount)
    {
        m_recordAmount += amount;
    }

    public void ReInit()
    {
        m_recordAmount = 0;
    }

    public void Initialize(Unit unit, CardTableData cardData)
    {
        m_recordAmount = 0;
        m_memoryImprintRate = 0;
        m_unit = unit;
        m_cardData = new CardTableData
        {
            ID = cardData.ID,
            Name = cardData.Name,
            ActionCategory = cardData.ActionCategory,
            CardRarity = cardData.CardRarity,
            Cost = cardData.Cost,
            SelectType = cardData.SelectType,
            CardText = cardData.CardText,
            SkillID = cardData.SkillID,
            Sound = cardData.Sound
        };
    }

    public CardTableData CardData
    {
        get { return m_cardData; }
        set { m_cardData = value; }
    }

    public Unit Unit
    {
        get { return m_unit; }
    }
}