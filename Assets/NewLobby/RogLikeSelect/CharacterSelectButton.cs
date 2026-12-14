using Spine.Unity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectButton : MonoBehaviour
{
    public int num;

    public int Position = 0;

    public bool IsDecide => Position != 0;
    public bool IsPreview { get; private set; }

    [SerializeField]
    public UnitTableData m_unitTableData;

    [SerializeField]
    public Image m_unitPortrait;

    [SerializeField]
    public Button m_button;

    public SkeletonAnimation Spine { get; private set; }

    [Header("Optional UI")]
    [SerializeField]
    private GameObject m_decidedMark;
    [SerializeField]
    private Text m_positionText;
    [SerializeField]
    private GameObject m_previewMark;


    public void Initialize(int id, UnitTableData unitData, Sprite portrait, SkeletonAnimation spine)
    {
        num = id;

        m_unitTableData = unitData;

        m_unitPortrait.sprite = portrait;

        Spine = spine;

        IsPreview = false;
        SetPosition(0);
    }

    public void SetPosition(int position)
    {
        Position = position;

        RefreshUI();
    }

    public void SetPreview(bool value)
    {
        IsPreview = value;

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (m_decidedMark != null)
            m_decidedMark.SetActive(IsDecide);

        if (m_previewMark != null)
            m_previewMark.SetActive(IsPreview);

        if (m_positionText != null)
        {
            m_positionText.text =
                IsDecide ? $"0x{Position:X2}" : "";
        }
    }
}
