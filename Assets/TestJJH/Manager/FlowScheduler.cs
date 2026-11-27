using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEditor.Timeline.TimelinePlaybackControls;

public class FlowScheduler
{
    private LinkedList<Flow> m_flow;
    public void RegistFlow(Flow flow)
    {
        m_flow.AddLast(flow);
    }

    public Flow GetFlow()
    {
        Flow Flow = m_flow.First.Value;
        m_flow.RemoveFirst();
        return Flow;
    }

    public Flow GetFirstFlow()
    {
        return m_flow.First.Value;
    }

    public bool SkillQueueIsEmpty()
    {
        if (m_flow.Count == 0) return true;
        return false;
    }

    public FlowScheduler()
    {
        m_flow = new LinkedList<Flow>();
    }

    public List<Flow> UnitDying(Unit unit)
    {
        List<Flow> removedFlows = new List<Flow>();

        if (unit == null) return removedFlows;

        var node = m_flow.First;

        while (node != null)
        {
            var next = node.Next;
            Flow flow = node.Value;

            bool shouldRemove = false;

            switch (flow.Input)
            {
                case CardAbilityFlowInput input:
                    shouldRemove = input.CasterUnit == unit;
                    break;

                case UnitDyingFlowInput input:
                    shouldRemove = input.Victim == unit;
                    break;

                case TurnEndFlowInput:
                    break;

                case SystemDrawCardFlowInput input:
                    shouldRemove = input.CasterUnit == unit;
                    break;
            }

            if (shouldRemove)
            {
                removedFlows.Add(flow);
                m_flow.Remove(node);
            }

            node = next;
        }

        return removedFlows;
    }

    public List<Flow> RemoveFlows(
        System.Predicate<Flow> predicate)
    {
        List<Flow> removedFlows = new List<Flow>();

        var node = m_flow.First;

        while (node != null)
        {
            var next = node.Next;

            if (predicate(node.Value))
            {
                removedFlows.Add(node.Value);
                m_flow.Remove(node);
            }

            node = next;
        }

        return removedFlows;
    }
}