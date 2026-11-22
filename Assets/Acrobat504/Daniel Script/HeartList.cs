using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HeartList : MonoBehaviour
{
    public UnityEngine.UI.Image m_Image;

    public Sprite Full, Half, Empty;
    private int State = 2;

    public void setFull()
    {
        m_Image.sprite = Full;
        State = 2;
    }

    public void setHalf()
    {
        m_Image.sprite = Half;
        State = 1;
    }

    public void setEmpty()
    {
        m_Image.sprite = Empty;
        State = 0;
    }

    public int HeartState()
    {
        return State;
    }

}
