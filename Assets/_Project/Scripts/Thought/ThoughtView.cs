using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// 위 화면이 지켜야 하는 약속. FlowRunner는 이것만 본다.
/// 구현: ThoughtField(입자 미디어아트, 설계 THOUGHT_SCREEN_DESIGN.md) / ThoughtScreen(글자만 있는 간단한 버전).
public abstract class ThoughtView : MonoBehaviour
{
    public enum ChooseMode
    {
        Paper,   // 챕터 처음: 종이색 화면에서 먹물이 번지며 시작. 고르면 흩어짐
        Tail,    // 꼬리 생각: 앞의 파편이 풀려 맺힘. 고르면 아래 화면으로 떨어짐
    }

    public abstract void SetHint(string s);
    /// 자동 진행(시연 · 테스트)용: 응시 없이 options의 i번째를 고른 것으로 처리
    public abstract void ForcePick(int optionIndex);
    public abstract IEnumerator Choose(IList<string> options, Action<int> onChosen, ChooseMode mode);

    /// 초기 생각을 고른 뒤 아래 화면이 다가가는 컷을 재생하는 동안 연상의 파편을 띄운다. 띄웠으면 true
    public virtual bool BeginFragments(string initialThought, float seconds) => false;
    /// 지금 어느 초기 생각 아래에 있는지 알려 준다 (같은 꼬리 생각을 초기 생각에 따라 다른 문구로 보여 줄 때 씀). 없으면 null
    public virtual void SetContext(string initialThought) { }
    /// 화면에 실제로 띄우는 문구 (원문 → 화면용). 줄바꿈은 " / "
    public virtual string Display(string original) => original;
    /// 흐르는 생각: 결과 영상 도중 잠깐 맺혔다 흩어지는 문구 (고르지 않음). 줄바꿈은 " / "
    public virtual void Flow(string text, float seconds) { }
    /// 장면 분위기: "mart"(빠르고 촘촘) / "camp"(느리게 위로, 불티 색)
    public virtual void SetMood(string scene) { }
    /// 처음으로 돌아갈 때 화면을 비움
    public virtual void ResetView() { }
}
