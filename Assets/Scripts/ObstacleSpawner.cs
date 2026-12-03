using System.Collections.Generic;
using UnityEngine;

public class MasterObstacleSpawner : MonoBehaviour
{
    [Header("Pool of Obstacles")]
    public List<GameObject> obstaclePrefabs;

    [Header("Single Obstacle Settings")]
    public float spawnRate = 2.5f;
    public float heightOffset = 3f;

    [Header("Map Chunk Settings")]
    [SerializeField] private bool useMapChunks;
    [SerializeField, Min(0.1f)] private float laneSpacing = 6.4f;
    [SerializeField, Min(0.1f)] private float columnSpacing = 6f;
    [SerializeField, Min(0.1f)] private float scrollSpeed = 2.4f;
    [SerializeField, Min(0.1f)] private float distanceToMaxDifficulty = 240f;
    [SerializeField, Min(0.01f)] private float chunkObstacleScale = 0.38f;
    [SerializeField, Min(0.01f)] private float maxDifficultyObstacleScale = 0.43f;
    [SerializeField, Min(0f)] private float cleanupDistance = 55f;
    [SerializeField] private Transform player;
    [SerializeField] private GameObject airResistancePrefab;

    private readonly List<GameObject> availablePrefabs = new();
    private readonly Queue<MapChunk> activeChunks = new();
    private Camera gameplayCamera;
    private float timer;
    private float distance;
    
    [SerializeField] private Sprite shieldSprite;
    [SerializeField, Range(0f, 1f)] private float shieldSpawnChance = 0.45f;
    private float nextChunkDistance;
    private int nextChunkIndex;

    internal event System.Action<MapChunk> ChunkEntered;

    private void Start()
    {
        if (useMapChunks)
        {
            gameplayCamera = Camera.main;
            if (obstaclePrefabs != null)
                availablePrefabs.AddRange(obstaclePrefabs.FindAll(prefab => prefab != null));

            if (availablePrefabs.Count == 0)
                return;

            SpawnChunk(0f);
            nextChunkDistance = ChunkLength;
            return;
        }

        SpawnRandomObstacle();
    }

    private float ColumnSpacing => Mathf.Max(0.1f, columnSpacing);
    private float ChunkLength => ColumnSpacing * MapChunk.ColumnCount;

    private void Update()
    {
        if (useMapChunks)
        {
            if (availablePrefabs.Count > 0)
                UpdateChunks();

            return;
        }

        timer += Time.deltaTime;
        if (timer >= spawnRate)
        {
            SpawnRandomObstacle();
            timer = 0f;
        }
    }

    private void UpdateChunks()
    {
        distance += Mathf.Max(0.1f, scrollSpeed) * Time.deltaTime;
        while (distance >= nextChunkDistance)
        {
            SpawnChunk(nextChunkDistance);
            nextChunkDistance += ChunkLength;
        }

        float lifetimeDistance = Mathf.Max(0f, cleanupDistance) + ChunkLength;
        while (activeChunks.Count > 0 && distance - activeChunks.Peek().StartDistance >= lifetimeDistance)
            Destroy(activeChunks.Dequeue().Root.gameObject);

        float playerX = player != null ? player.position.x : float.NegativeInfinity;
        foreach (var chunk in activeChunks)
        {
            if (chunk.Advance(distance, playerX))
                ChunkEntered?.Invoke(chunk);
        }
    }

    private void SpawnChunk(float startDistance)
    {
        float difficulty = Mathf.Clamp01(startDistance / Mathf.Max(0.1f, distanceToMaxDifficulty));
        float obstacleScale = Mathf.Lerp(chunkObstacleScale, maxDifficultyObstacleScale, difficulty);

        Transform root = new GameObject("Map Chunk").transform;
        root.SetParent(transform, false);

        bool alignToScreen = gameplayCamera != null && gameplayCamera.orthographic;
        float halfHeight = Mathf.Max(0.1f, laneSpacing);
        if (alignToScreen)
        {
            float depth = gameplayCamera.WorldToViewportPoint(transform.position).z;
            Vector3 rightEdge = gameplayCamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, depth));
            root.position = new Vector3(rightEdge.x, rightEdge.y, transform.position.z);
            halfHeight = gameplayCamera.orthographicSize;
        }

        var chunk = new MapChunk(root, startDistance, nextChunkIndex++,
            shieldSprite != null ? Mathf.Clamp01(shieldSpawnChance) : 0f);
        Vector3 shieldPosition = Vector3.zero;
        float leftEdge = root.position.x;
        for (int column = 0; column < MapChunk.ColumnCount; column++)
        {
            GameObject prefab = availablePrefabs[Random.Range(0, availablePrefabs.Count)];
            var layout = MapChunk.RollColumn(ColumnSpacing, halfHeight * 2f, difficulty);

            float x = column * ColumnSpacing;
            float middleBottom = layout.CenterY - layout.MiddleHalfHeight;
            float middleTop = layout.CenterY + layout.MiddleHalfHeight;
            float gap = layout.HasMiddle ? layout.GapHeight : layout.GapHeight / 2f;

            float lowerLeft = SpawnPost(prefab, root, x + layout.LowerOffset,
                -halfHeight, middleBottom - gap, obstacleScale);
            float upperLeft = SpawnPost(prefab, root, x + layout.UpperOffset,
                middleTop + gap, halfHeight, obstacleScale);
            leftEdge = Mathf.Min(leftEdge, Mathf.Min(lowerLeft, upperLeft));

            if (layout.HasMiddle)
                leftEdge = Mathf.Min(leftEdge, SpawnPost(prefab, root, x, middleBottom, middleTop, obstacleScale));

            if (column == chunk.ShieldColumn)
            {
                float shieldY = layout.HasMiddle
                    ? (Random.value < 0.5f
                        ? middleBottom - gap * 0.5f
                        : middleTop + gap * 0.5f)
                    : layout.CenterY;
                shieldPosition = new Vector3(x + ColumnSpacing * 0.5f, shieldY, 0f);
            }
        }

        if (alignToScreen)
        {
            float alignment = root.position.x - leftEdge;
            root.position += Vector3.right * alignment;
            leftEdge += alignment;
        }

        if (chunk.ShieldColumn >= 0)
            SpawnShieldPickup(root, shieldPosition);

        if (chunk.ZoneIndex == MapChunk.StableZoneIndex && airResistancePrefab != null)
        {
            GameObject airZone = Instantiate(airResistancePrefab, root);
            airZone.transform.localPosition = Vector3.right * (ColumnSpacing * 1.5f);
            if (airZone.TryGetComponent(out ObstacleMover mover))
                mover.enabled = false;
        }

        chunk.SetOrigin(leftEdge);
        activeChunks.Enqueue(chunk);
    }

    private void SpawnShieldPickup(Transform chunkRoot, Vector3 localPosition)
    {
        GameObject pickup = new GameObject("Shield Pickup");
        pickup.transform.SetParent(chunkRoot, false);
        pickup.transform.localPosition = localPosition;

        CircleCollider2D trigger = pickup.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.5f;

        GameObject visual = new GameObject("SenSai Visual");
        visual.transform.SetParent(pickup.transform, false);
        visual.transform.localScale = Vector3.one * 0.25f;

        SpriteRenderer spriteRenderer = visual.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = shieldSprite;
        spriteRenderer.sortingOrder = 5;
        pickup.AddComponent<ShieldPickup>();
    }


    private float SpawnPost(GameObject prefab, Transform root, float x, float bottom, float top, float scale)
    {
        GameObject post = Instantiate(prefab, root);
        Transform postTransform = post.transform;
        postTransform.position = root.position + new Vector3(x, (bottom + top) / 2f, 0f);
        postTransform.localScale *= scale;

        // Move the whole chunk together.
        if (post.TryGetComponent(out ObstacleMover mover))
            mover.enabled = false;

        if (!post.TryGetComponent(out SpriteRenderer sprite) || sprite.bounds.size.y <= 0f)
            return postTransform.position.x;

        Vector3 postScale = postTransform.localScale;
        postScale.y *= (top - bottom) / sprite.bounds.size.y;
        postTransform.localScale = postScale;
        postTransform.position += Vector3.up * (root.position.y + bottom - sprite.bounds.min.y);
        return sprite.bounds.min.x;
    }

    private void SpawnRandomObstacle()
    {
        if (obstaclePrefabs == null || obstaclePrefabs.Count == 0)
            return;

        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Count)];
        if (prefab == null)
            return;

        Vector3 position = transform.position + Vector3.up * Random.Range(-heightOffset, heightOffset);
        Instantiate(prefab, position, prefab.transform.rotation);
    }
}
