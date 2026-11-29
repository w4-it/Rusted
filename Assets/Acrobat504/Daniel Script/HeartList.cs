using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 하트 한 칸을 담당하는 컴포넌트.
// 하트 하나가 꽉참/반칸/빈칸 세 가지 상태를 가지며, 상태에 맞는 스프라이트로 교체한다.
// 여러 개를 나열해서 HeartUI가 전체 체력바를 구성한다.
public class HeartList : MonoBehaviour
{
    // 이 하트 칸이 실제로 그려지는 UI 이미지
    public UnityEngine.UI.Image m_Image;

    // 상태별로 갈아끼울 스프라이트 3종
    public Sprite Full, Half, Empty;

    // 현재 상태. 2 = 꽉참, 1 = 반칸, 0 = 빈칸
    private int State = 2;

    // 하트를 꽉 찬 상태로 바꾼다
    public void setFull()
    {
        m_Image.sprite = Full;
        State = 2;
    }

    // 하트를 반칸 상태로 바꾼다
    public void setHalf()
    {
        m_Image.sprite = Half;
        State = 1;
    }

    // 하트를 빈칸 상태로 바꾼다
    public void setEmpty()
    {
        m_Image.sprite = Empty;
        State = 0;
    }

    // 현재 하트 상태를 알려준다 (2 / 1 / 0)
    public int HeartState()
    {
        return State;
    }

}
