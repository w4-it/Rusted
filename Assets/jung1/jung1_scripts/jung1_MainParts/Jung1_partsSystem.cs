using UnityEngine;

public class Jung1_partsSystem : MonoBehaviour
{
    public jung1_partGenerator partsStat;
    private Rigidbody2D rb;
    [SerializeField]
    public float forwardSpeed = 2f;
    public float upSpeed = 8f;


    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }


    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player") && other.CompareTag("ground"))
        {
            Debug.Log("detectded");
        }
    }

    void Start()
    {
        float RandomX = Random.Range(-forwardSpeed, forwardSpeed);

        Throw(RandomX, upSpeed);
    }

    public void Throw(float horizontalForce, float upForce)
    {
        Vector3 force = new Vector2(horizontalForce, upForce);
        rb.AddForce(force, ForceMode2D.Impulse);
    }
    

}
