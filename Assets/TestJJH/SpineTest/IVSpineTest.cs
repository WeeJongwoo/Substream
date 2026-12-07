using Spine.Unity;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class IVSpineTest : MonoBehaviour
{
    [SerializeField]
    private SkeletonAnimation skeletonAnimation;
    [SerializeField]
    private Transform target;
    [SerializeField]
    private float battleSpeed;
    [SerializeField]
    private bool m_isRunning = false;
    [SerializeField]
    private bool m_isCharacter = true;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (!m_isRunning)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                StartCoroutine(AttackEvent());
            }
        }
    }

    private IEnumerator MoveUnit(Transform unit, Vector3 end, float Duration)
    {
        Vector3 start = unit.position;

        if (Duration <= 0f)
        {
            unit.position = end;
            yield break;
        }

        float elapsedTime = 0f;

        const float curve = 3f;
        float logMax = Mathf.Log(1f + curve);

        while (elapsedTime < Duration)
        {
            elapsedTime += Time.unscaledDeltaTime * battleSpeed;

            float t = Mathf.Clamp01(elapsedTime / Duration);

            // 로그 기반 Ease-Out
            float logT = Mathf.Log(1f + curve * t) / logMax;

            // 도착 시 속도가 0에 수렴하도록 보정
            float easedT = 1f - Mathf.Pow(1f - logT, 2.5f);

            unit.position = Vector3.Lerp(start, end, easedT);

            yield return null;
        }

        unit.position = end;
    }

    private IEnumerator AttackEvent()
    {
        m_isRunning = true;
        // 공격 시작 위치 보관
        Vector3 originalPosition = this.transform.position;

        // 1. 타겟 앞으로 이동
        yield return StartCoroutine(
            MoveUnit(
                this.transform,
                new Vector3(target.position.x - 15 * (m_isCharacter ? 1 : -1), target.position.y, target.position.z),
                    0.2f
            )
        );

        // 2. 공격 애니메이션 재생 및 완료 대기
        bool attackCompleted = false;

        yield return StartCoroutine(
            SkeletonAnimationController.PlayOnce(
                skeletonAnimation,
                "attack",
                result => attackCompleted = result
            )
        );

        if (!attackCompleted)
            yield break;

        // 3. 피격 애니메이션을 활용한 후퇴
        bool retreatCompleted = false;

        Coroutine retreatAnimation = StartCoroutine(
            SkeletonAnimationController.PlayOnce(
                skeletonAnimation,
                "damaged",
                result => retreatCompleted = result
            )
        );

        yield return StartCoroutine(
            MoveUnit(
                this.transform,
                originalPosition,
                SkeletonAnimationController.GetAnimationDuration(
                    skeletonAnimation,
                    "damaged") * 0.4f));

        // 정상적으로 공격 모션이 끝난 경우
        // 다음 전투 연출을 진행할 수 있음

        // 피격 애니메이션 종료까지 대기
        yield return retreatAnimation;

        if (!retreatCompleted)
            yield break;

        // 4. Idle 복귀
        SkeletonAnimationController.PlayLoop(skeletonAnimation, "idle");
        m_isRunning = false;
    }
}
