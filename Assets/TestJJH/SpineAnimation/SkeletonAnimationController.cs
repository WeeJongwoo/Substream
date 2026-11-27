
using System;
using System.Collections;
using Spine;
using Spine.Unity;
using UnityEngine;

public static class SkeletonAnimationController
{
    // 애니메이션 1회 재생 및 종료 대기
    // onFinished: true = 정상 완료, false = 중단
    public static IEnumerator PlayOnce(SkeletonAnimation skeletonAnimation, string animationName, Action<bool> onFinished = null, int trackIndex = 0)
    {
        var state = GetState(skeletonAnimation, animationName);

        TrackEntry entry = state.SetAnimation(trackIndex, animationName, false);

        bool finished = false;
        bool completed = false;
        bool subscribed = false;

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;

            entry.Complete -= OnComplete;
            entry.Interrupt -= OnStopped;
            entry.End -= OnStopped;
            entry.Dispose -= OnStopped;
        }

        void OnComplete(TrackEntry track)
        {
            if (finished) return;

            completed = true;
            finished = true;
            Unsubscribe();
        }

        void OnStopped(TrackEntry track)
        {
            if (finished) return;

            finished = true;
            Unsubscribe();
        }

        entry.Complete += OnComplete;
        entry.Interrupt += OnStopped;
        entry.End += OnStopped;
        entry.Dispose += OnStopped;
        subscribed = true;

        try
        {
            while (!finished)
            {
                // 오브젝트 비활성화 또는
                // AnimationState 재생성 감지
                if (skeletonAnimation == null ||
                    !skeletonAnimation.isActiveAndEnabled ||
                    !ReferenceEquals(state, skeletonAnimation.state))
                {
                    break;
                }

                yield return null;
            }
        }
        finally
        {
            Unsubscribe();
        }

        onFinished?.Invoke(completed);
    }

    // 애니메이션 반복 재생
    public static TrackEntry PlayLoop(
        SkeletonAnimation skeletonAnimation,
        string animationName,
        int trackIndex = 0)
    {
        var state = GetState(skeletonAnimation, animationName);

        return state.SetAnimation(trackIndex, animationName, true);
    }

    // 애니메이션 중단
    public static void Stop(
        SkeletonAnimation skeletonAnimation,
        int trackIndex = 0)
    {
        if (skeletonAnimation == null) return;

        skeletonAnimation.AnimationState?.ClearTrack(trackIndex);
    }

    // 전체 애니메이션 재생 속도 변경
    public static void SetSpeed(
        SkeletonAnimation skeletonAnimation,
        float speed)
    {
        if (skeletonAnimation == null) return;

        skeletonAnimation.timeScale = Mathf.Max(0f, speed);
    }

    // 공통 유효성 검사
    private static Spine.AnimationState GetState(
        SkeletonAnimation skeletonAnimation,
        string animationName)
    {
        if (skeletonAnimation == null)
            throw new ArgumentNullException(nameof(skeletonAnimation));

        if (string.IsNullOrEmpty(animationName))
            throw new ArgumentException(
                "Animation name is empty.",
                nameof(animationName));

        var state = skeletonAnimation.AnimationState;

        if (state == null || skeletonAnimation.Skeleton == null)
            throw new InvalidOperationException(
                "SkeletonAnimation is not initialized.");

        if (skeletonAnimation.Skeleton.Data.FindAnimation(animationName) == null)
            throw new ArgumentException(
                $"Animation not found: {animationName}",
                nameof(animationName));

        return state;
    }

    public static float GetAnimationDuration(
        SkeletonAnimation skeletonAnimation,
        string animationName)
    {
        if (skeletonAnimation == null || string.IsNullOrEmpty(animationName))
            return -1f;

        skeletonAnimation.Initialize(false);

        var animation = skeletonAnimation.Skeleton?
            .Data.FindAnimation(animationName);

        return animation?.Duration ?? -1f;
    }
}
