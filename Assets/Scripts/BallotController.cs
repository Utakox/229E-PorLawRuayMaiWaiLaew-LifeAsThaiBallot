using UnityEngine;
using UnityEngine.SceneManagement;

public class BallotController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float flapForce = 12f;
    public float airDensity = 1.2f;
    public float dragCoefficient = 0.5f;
    [SerializeField, Min(1f)] private float outOfBoundsY = 13f;
    private Rigidbody2D rb;

    [Header("Forward Boost Settings")]
    [SerializeField, Min(0f)] private float maxZoneAdvance = 5f;
    private float startX;
    private float zoneDragCoefficient;
    private float zoneForwardSpeed;
    private Vector2 externalForce;

    [Header("Game Over Settings")]
    public Canvas gameoverCanvas;

    [Header("Shield")]
    [SerializeField] private ShieldController shield;

    private bool isGameOver;

    void Start()
    {
        gameoverCanvas.enabled = false;
        rb = GetComponent<Rigidbody2D>();
        startX = rb.position.x;
    }

    void Update()
    {
        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }

        if (Time.timeScale > 0f && Input.GetKeyDown(KeyCode.Space))
            Flap();
    }

    void FixedUpdate()
    {
        if (isGameOver) return;

        // ตอนโล่แตก Collider จะปิดชั่วคราว อาจทะลุกำแพงขอบฉากออกไปได้
        if (Mathf.Abs(rb.position.y) > outOfBoundsY)
        {
            GameOver();
            return;
        }

        float totalDrag = Mathf.Max(0f, airDensity * dragCoefficient + zoneDragCoefficient);
        rb.AddForce(-rb.linearVelocity * totalDrag);

        if (zoneForwardSpeed > 0f)
        {
            // Taper off before moving too far from the starting position.
            float remainingDistance = Mathf.Max(0f, startX + maxZoneAdvance - rb.position.x);
            float targetSpeed = Mathf.Min(zoneForwardSpeed, remainingDistance * 2f);
            float acceleration = (targetSpeed - rb.linearVelocity.x) * 5f;
            rb.AddForce(Vector2.right * (rb.mass * acceleration));
        }

        rb.AddForce(externalForce);
    }

    public void SetExternalForce(Vector2 force) => externalForce = force;

    void Flap()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        rb.AddForce(Vector2.up * flapForce, ForceMode2D.Impulse);
    }

    // ── เรียกจาก AirResistanceZone ──
    public void EnterZone(float dragAdjustment, float forwardSpeed = 0f)
    {
        zoneDragCoefficient = dragAdjustment;
        zoneForwardSpeed = Mathf.Max(0f, forwardSpeed);
    }

    public void ExitZone()
    {
        zoneDragCoefficient = 0f;
        zoneForwardSpeed = 0f;
    }

    public void ActivateShield(float duration) => shield.Activate(duration);

    private void OnCollisionEnter2D(Collision2D collision)
    {
        bool isObstacle = collision.gameObject.CompareTag("Obstacle");
        if (isObstacle && (shield.IsProtected || shield.TryAbsorb()))
            return;

        if (isObstacle || collision.gameObject.CompareTag("Ground"))
            GameOver();
    }

    public void GameOver()
    {
        if (isGameOver) return; // กันเรียกซ้ำ

        Debug.Log("Game Over: โดนยุบพรรค!");
        isGameOver = true;
        gameoverCanvas.enabled = true;
        GameObject.Find("MusicBG").GetComponent<AudioSource>().Stop();
        Time.timeScale = 0f;
    }
}
