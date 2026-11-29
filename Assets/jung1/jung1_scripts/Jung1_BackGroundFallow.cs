using UnityEngine;

public class Jung1_BackGroundFallow : MonoBehaviour
{
    public Transform cam;
    [SerializeField]
    public Vector2 parallax = new Vector2(0.5f, 0.1f);
    public bool isInvoke;
    private Vector3 lastCamPosition;


    void Start()
    {
        lastCamPosition = cam.position;
        Debug.Log("위치 변경 실행됨!");
    }


    public void SetBasicLocation()
    {
        isInvoke = true;
        transform.position = new Vector3(cam.position.x, cam.position.y, 0f);
        isInvoke = false;
    }


    void LateUpdate()
    {

        if(!isInvoke)
        {
            Vector3 Movement = cam.position - lastCamPosition;

            transform.position += new Vector3(
                Movement.x * parallax.x,
                Movement.y * parallax.y,
                0
            );

            lastCamPosition = cam.position;
            
        }
    }
}
