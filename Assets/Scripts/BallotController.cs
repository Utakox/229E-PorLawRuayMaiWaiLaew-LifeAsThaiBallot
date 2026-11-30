using UnityEngine.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BallotController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float flapForce = 12f;
    public float airDensity = 1.2f;
    public float dragCoefficient = 0.5f;
    private Rigidbody2D rb;

    [Header("Forward Boost Settings")]
    [SerializeField, Min(0f)] private float maxZoneAdvance = 5f;
    private float startX;
    private float zoneDragCoefficient = 0f;
    private float zoneForwardSpeed;
    private Vector2 externalForce = Vector2.zero;

    [Header("Game Over Settings")]
    public Canvas gameoverCanvas;

    
    
    [SerializeField, Min(0.1f)] private float hitInvulnerabilityDuration = 1.25f;
    [SerializeField, Min(0.01f)] private float flickerInterval = 0.1f;
    private float invulnerableUntilTime;
    private bool isInvulnerable;
    private Collider2D[] playerColliders;
    private bool[] colliderEnabledBeforeInvulnerability;
    private SpriteRenderer[] playerSpriteRenderers;
    private bool[] rendererEnabledBeforeInvulnerability;
    private TextMeshProUGUI shieldStatusText;
    
    
    private Material shieldAuraMaterial;
private LineRenderer shieldAura;
private GameObject shieldIndicatorRoot;
private float shieldUntilTime;
private bool isGameOver = false;

void Start()
    {
        gameoverCanvas.enabled = false;
        rb = GetComponent<Rigidbody2D>();
        startX = rb.position.x;
        playerColliders = GetComponentsInChildren<Collider2D>();
        playerSpriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        CreateShieldAura();
        CreateShieldIndicator();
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

        UpdateShieldState();
        if (Input.GetKeyDown(KeyCode.Space))
            Flap();
    }

    void FixedUpdate()
    {
        if (isGameOver) return;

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

    public void SetExternalForce(Vector2 force)
    {
        externalForce = force;
    }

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

private void OnCollisionEnter2D(Collision2D collision)
    {
        bool isObstacle = collision.gameObject.CompareTag("Obstacle");
        if (isObstacle && isInvulnerable)
            return;

        if (isObstacle && Time.time < shieldUntilTime)
        {
            shieldUntilTime = 0f;
            BeginShieldHitProtection();
            return;
        }

        if (collision.gameObject.CompareTag("Ground") || isObstacle)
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


public void ActivateShield(float duration)
    {
        shieldUntilTime = Mathf.Max(shieldUntilTime, Time.time + Mathf.Max(0f, duration));
    }


private void EndShieldHitProtection()
    {
        isInvulnerable = false;
        for (int i = 0; i < playerColliders.Length; i++)
            if (playerColliders[i] != null)
                playerColliders[i].enabled = colliderEnabledBeforeInvulnerability[i];
        for (int i = 0; i < playerSpriteRenderers.Length; i++)
            if (playerSpriteRenderers[i] != null)
                playerSpriteRenderers[i].enabled = rendererEnabledBeforeInvulnerability[i];
    }


private void BeginShieldHitProtection()
    {
        isInvulnerable = true;
        invulnerableUntilTime = Time.time + hitInvulnerabilityDuration;
        colliderEnabledBeforeInvulnerability = new bool[playerColliders.Length];
        for (int i = 0; i < playerColliders.Length; i++)
        {
            colliderEnabledBeforeInvulnerability[i] = playerColliders[i] != null && playerColliders[i].enabled;
            if (playerColliders[i] != null)
                playerColliders[i].enabled = false;
        }

        rendererEnabledBeforeInvulnerability = new bool[playerSpriteRenderers.Length];
        for (int i = 0; i < playerSpriteRenderers.Length; i++)
            rendererEnabledBeforeInvulnerability[i] = playerSpriteRenderers[i] != null && playerSpriteRenderers[i].enabled;
    }


private void UpdateShieldState()
    {
        bool visible = true;
        if (isInvulnerable)
        {
            if (Time.time >= invulnerableUntilTime)
                EndShieldHitProtection();
            else
            {
                visible = Mathf.FloorToInt((Time.time - (invulnerableUntilTime - hitInvulnerabilityDuration)) / flickerInterval) % 2 == 0;
                for (int i = 0; i < playerSpriteRenderers.Length; i++)
                    if (playerSpriteRenderers[i] != null)
                        playerSpriteRenderers[i].enabled = rendererEnabledBeforeInvulnerability[i] && visible;
            }
        }

        float shieldRemaining = Mathf.Max(0f, shieldUntilTime - Time.time);
        float safeRemaining = Mathf.Max(0f, invulnerableUntilTime - Time.time);
        bool showIndicator = shieldRemaining > 0f || (isInvulnerable && safeRemaining > 0f);
        shieldIndicatorRoot.SetActive(showIndicator);
        if (shieldAura != null)
            shieldAura.enabled = shieldRemaining > 0f || (isInvulnerable && visible);
        if (showIndicator)
            shieldStatusText.text = shieldRemaining > 0f ? $"SHIELD {shieldRemaining:F1}s" : $"SAFE {safeRemaining:F1}s";
    }


private void CreateShieldIndicator()
    {
        shieldIndicatorRoot = new GameObject("ShieldIndicator", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
        shieldIndicatorRoot.transform.SetParent(transform, false);

        Vector3 parentScale = transform.lossyScale;
        float scaleX = Mathf.Max(0.001f, Mathf.Abs(parentScale.x));
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(parentScale.y));
        float scaleZ = Mathf.Max(0.001f, Mathf.Abs(parentScale.z));
        SpriteRenderer playerSprite = GetComponentInChildren<SpriteRenderer>();
        float worldOffset = (playerSprite != null ? playerSprite.bounds.extents.y : 0.5f) + 0.16f;
        shieldIndicatorRoot.transform.localPosition = new Vector3(0f, worldOffset / scaleY, 0f);

        RectTransform rootRect = shieldIndicatorRoot.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(170f, 36f);
        rootRect.localScale = new Vector3(0.01f / scaleX, 0.01f / scaleY, 0.01f / scaleZ);

        Canvas canvas = shieldIndicatorRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 20;
        shieldIndicatorRoot.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;

        Image background = shieldIndicatorRoot.GetComponent<Image>();
        background.color = new Color(0.02f, 0.12f, 0.2f, 0.88f);
        background.raycastTarget = false;

        GameObject label = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(shieldIndicatorRoot.transform, false);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(4f, 0f);
        labelRect.offsetMax = new Vector2(-4f, 0f);

        shieldStatusText = label.GetComponent<TextMeshProUGUI>();
        shieldStatusText.alignment = TextAlignmentOptions.Center;
        shieldStatusText.fontSize = 20f;
        shieldStatusText.enableAutoSizing = true;
        shieldStatusText.fontSizeMin = 14f;
        shieldStatusText.fontSizeMax = 20f;
        shieldStatusText.color = new Color(0.55f, 0.95f, 1f, 1f);
        shieldStatusText.raycastTarget = false;
        shieldIndicatorRoot.SetActive(false);
    }


private void CreateShieldAura()
    {
        SpriteRenderer playerSprite = GetComponentInChildren<SpriteRenderer>();
        if (playerSprite == null)
            return;

        GameObject aura = new GameObject("ShieldAura");
        aura.transform.SetParent(transform, false);
        LineRenderer ring = aura.AddComponent<LineRenderer>();
        shieldAura = ring;
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 64;
        ring.numCornerVertices = 4;
        ring.numCapVertices = 4;
        ring.widthMultiplier = 0.35f;
        ring.sortingLayerID = playerSprite.sortingLayerID;
        ring.sortingOrder = playerSprite.sortingOrder + 1;
        ring.startColor = new Color(0.2f, 0.85f, 1f, 0.9f);
        ring.endColor = ring.startColor;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
            shieldAuraMaterial = new Material(shader);
            ring.material = shieldAuraMaterial;

        Vector3 parentScale = transform.lossyScale;
        float scaleX = Mathf.Max(0.001f, Mathf.Abs(parentScale.x));
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(parentScale.y));
        float radiusX = playerSprite.bounds.extents.x / scaleX * 1.25f;
        float radiusY = playerSprite.bounds.extents.y / scaleY * 1.25f;
        Vector3 center = playerSprite.transform.localPosition;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY, 0f));
        }
        ring.enabled = false;
    }


private void OnDestroy()
    {
        if (shieldAuraMaterial != null)
            Destroy(shieldAuraMaterial);
    }
}
