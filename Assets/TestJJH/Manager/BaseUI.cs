using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;

public abstract class BaseUI : BaseManager
{
    public virtual void OnBattleStart()
    {
    }

    public virtual void OnTurnEnd()
    {
    }

    public virtual void OnRoundEnd()
    {

    }

    public virtual IEnumerator UnitDying(Unit unit)
    {
        yield return null;
    }
}

public abstract class BaseUI<TSystem> 
    : BaseUI where TSystem : BaseSystem
{
    protected TSystem m_model;
    public void Bind(TSystem targetSystem)
    {
        m_model = targetSystem;
        m_model.OnSynchronization += () => Synchronization();
    }
}
