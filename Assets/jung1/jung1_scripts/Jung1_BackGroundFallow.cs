using UnityEngine;

public class Jung1_BackGroundFallow : MonoBehaviour
{
    public Transform cam;
    [SerializeField]
    public Vector2 parallax = new Vector2(0.5f, 0.1f);

    private Vector3 lastCamPosition;


    void Start()
    {
        lastCamPosition = cam.position;
    }


    void LateUpdate()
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
