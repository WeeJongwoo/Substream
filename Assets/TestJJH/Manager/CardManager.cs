using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using static UnityEditor.Timeline.TimelinePlaybackControls;
using static UnityEngine.GraphicsBuffer;

public class CardManager : BaseSystem
{
    private TurnManager m_turnManager;
    private CharacterManager m_characterManager;
    private MonsterManager m_monsterManager;

    private Dictionary<Unit, List<Card>> m_hand;
    private Dictionary<Unit, List<Card>> m_deck;
    private Dictionary<Unit, List<Card>> m_graveyard;

    public Dictionary<Unit, List<Card>> Hand
    {
        get { return m_hand; }
    }
    public Dictionary<Unit, List<Card>> Deck
    {
        get { return m_deck; }
    }
    public Dictionary<Unit, List<Card>> Graveyard
    {
        get { return m_graveyard; }
    }

    public List<Card> NowHand
    {
        get { return m_hand[m_turnManager.CurrentTurnUnit]; }
    }

    public bool CardInHand(Card card)
    {
        return NowHand.Contains(card);
    }

    public override void Initialize()
    {
        m_hand = new Dictionary<Unit, List<Card>>();
        m_deck = new Dictionary<Unit, List<Card>>();
        m_graveyard = new Dictionary<Unit, List<Card>>();
    }

    public override void InitializeReference(MasterManager masterManager)
    {
        m_masterManager = masterManager;
        m_turnManager = masterManager.TurnManager;
        m_characterManager = masterManager.CharacterManager;
        m_monsterManager = masterManager.MonsterManager;

    }

    public override void DataInitialize()
    {
        Unit NowTurnUnit = m_turnManager.CurrentTurnUnit;
        m_deck.Add(NowTurnUnit, new List<Card>());
        m_hand.Add(NowTurnUnit, new List<Card>());
        m_graveyard.Add(NowTurnUnit, new List<Card>());

        foreach (var uc in DataBase.UseCardDataBase.UseCardTable)
        {
            if (NowTurnUnit.IngameUnitID() == uc.Value.UnitID)
            {
                Card newCard = new Card();
                newCard.Initialize(NowTurnUnit, DataBase.CardTable(uc.Value.CardID));
                m_deck[NowTurnUnit].Add(newCard);
            }
        }

        foreach (var unit in m_turnManager.Units)
        {
            m_deck.Add(unit, new List<Card>());
            m_hand.Add(unit, new List<Card>());
            m_graveyard.Add(unit, new List<Card>());

            foreach (var uc in DataBase.UseCardDataBase.UseCardTable)
            {
                if(unit.IngameUnitID() == uc.Value.UnitID)
                {
                    Card newCard = new Card();
                    newCard.Initialize(unit,DataBase.CardTable(uc.Value.CardID));
                    m_deck[unit].Add(newCard);
                }
            }
        }

        HandShaker();
    }

    private void HandShaker()
    {
        if (m_turnManager.CurrentTurnUnit == null)
            return;
        Unit NowTurnUnit = m_turnManager.CurrentTurnUnit;

        // 핸드의 남은 카드를 묘지로 이동 
        HandClear(NowTurnUnit);

        foreach (Card card in DrawCard(NowTurnUnit, 5))
        {
            m_hand[NowTurnUnit].Add(card);
        }
    }

    public List<Card> DrawCard(Unit unit, int amount)
    {
        List<Card> cards = new List<Card>();

        if (unit == null || amount <= 0)
            return cards;

        if (!m_deck.ContainsKey(unit) ||
            !m_hand.ContainsKey(unit) ||
            !m_graveyard.ContainsKey(unit))
        {
            Debug.LogError("CardManager: 등록되지 않은 Unit입니다.");
            return cards;
        }

        for (int i = 0; i < amount; i++) 
        {
            // 덱에 카드 없으면 묘지의 카드 모두 이동
            if (m_deck[unit].Count == 0)
            {
                foreach (var g in m_graveyard[unit])
                {
                    m_deck[unit].Add(g);
                }
                m_graveyard[unit].Clear();
            }
            if (m_deck[unit].Count == 0)
            {
                break;
            }

            // 랜덤으로 1장 뽑아 핸드에 넣고 덱에서 제외
            int index = UnityEngine.Random.Range(0, m_deck[unit].Count);
            
            Card Card = m_deck[unit][index];
            
            m_deck[unit].RemoveAt(index);
            cards.Add(Card);
        }

        return cards;
    }


    private void HandClear(Unit unit)
    {
        foreach (var g in m_hand[unit])
        {
            m_graveyard[unit].Add(g);
        }
        m_hand[unit].Clear();
    }

    public override void OnTurnEnd(Flow flow)
    {
        TurnEndFlowInput input = (TurnEndFlowInput)flow.Input;

        Unit turnOwner = m_turnManager.CurrentTurnUnit;

        HandClear(input.CurrentUnit);

        var NewDraw = DrawCard(turnOwner, 5);

        flow.Record(new CardDrawResult()
        {
            Drawer = turnOwner,
            Cards = NewDraw.ToList()
        });

        foreach (Card card in NewDraw)
        {
            m_hand[turnOwner].Add(card);
        }
    }

    public override void OnRoundEnd(Flow flow)
    {
        
    }

    public override void UnitDying(Flow flow)
    {
        // 사망 연출이 완료되기 전까지 손패를 유지한다.
        // 손패 정리는 TurnEnd에서 수행한다.
    }

    public override void UseCard(Card card)
    {
        DiscardCard(card); 
    }



    public override void DiscardCard(Card card)
    {
        Unit key = card.Unit;

        if (m_hand.ContainsKey(key))
        {
            m_hand[key].Remove(card);
        }
        if (m_graveyard.ContainsKey(key))
        {
            m_graveyard[key].Add(card);
        }
    }

    public void ReservedCard(Card card)
    {
        Unit key = card.Unit;

        if (m_hand.ContainsKey(key))
        {
            m_hand[key].Remove(card);
        }
    }
}
