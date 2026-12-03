using UnityEngine;

public class ObstacleMover : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool oscillateVertically;
    [SerializeField] private float verticalSpeed = 2f;
    [SerializeField] private float verticalDistance = 2f;

    private float startY;

    private void Start()
    {
        startY = transform.position.y;
    }

    private void Update()
    {
        Vector3 position = transform.position;
        position.x -= moveSpeed * Time.deltaTime;
        if (oscillateVertically)
            position.y = startY + Mathf.Sin(Time.time * verticalSpeed) * verticalDistance;

        transform.position = position;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("EndZone"))
        {
            Destroy(gameObject);
            Debug.Log("Obstacle ถูกกำจัดโดยระบบ (EndZone)");
        }
    }
}
