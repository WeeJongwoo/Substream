using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ParticleTest : MonoBehaviour
{
    [SerializeField]
    private UIParticleEffect m_particleEffect;
    [SerializeField]
    private UIDiamondPulseEffect m_diamondPulseEffect;

    [SerializeField]
    private Slider m_slider;
    // Start is called before the first frame update
    void Start()
    {
        m_particleEffect.StartEffect(m_slider);
        m_diamondPulseEffect.StartEffect();
    }

    // Update is called once per frame
    void Update()
    {
        m_slider.value += Time.deltaTime * 0.01f;
    }
}
