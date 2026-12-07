using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public abstract class BaseManager : AccessableDataBase
{
    protected MasterManager m_masterManager;

    public abstract void Initialize();

    public virtual void InitializeReference(MasterManager masterManager)
    {
        m_masterManager = masterManager;
    }

    public virtual void DataInitialize()
    {
    }

    public virtual void Synchronization()
    {
    }

    public virtual void UseCard(Card card)
    {
    }

    public virtual void DiscardCard(Card card)
    { }

    public bool ConnectsDataBase()
    {
        if (!ConnectDataBase(
            m_masterManager.DataBaseManager, 
            m_masterManager.ResourceManager))
        {
            return false;
        }
        return true;
    }

}

interface IUpdatableManager
{
    void Execute();
}