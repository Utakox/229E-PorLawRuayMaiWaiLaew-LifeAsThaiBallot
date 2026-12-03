using UnityEngine;

internal sealed class MapChunk
{
    public const int ColumnCount = 3;
    public const int StableZoneIndex = 2;
    private const int ZoneCount = 3;
    private const int ChunksBetweenAttacks = 3;

    public Transform Root { get; }
    public float StartDistance { get; }
    public int ZoneIndex { get; }
    public int ShieldColumn { get; }
    public bool HasDissolutionAttack { get; }

    private Vector3 origin;
    private float entryX;
    private bool entered;

    public MapChunk(Transform root, float startDistance, int index, float shieldChance)
    {
        Root = root;
        StartDistance = startDistance;
        ZoneIndex = index % ZoneCount;
        ShieldColumn = shieldChance > 0f && Random.value < shieldChance
            ? Random.Range(0, ColumnCount)
            : -1;
        HasDissolutionAttack = (index + 1) % ChunksBetweenAttacks == 0;
    }

    public void SetOrigin(float leftEdge)
    {
        origin = Root.position;
        entryX = leftEdge;
    }

    public bool Advance(float distance, float playerX)
    {
        float traveled = distance - StartDistance;
        Root.position = origin + Vector3.left * traveled;
        if (entered || entryX - traveled > playerX)
            return false;

        entered = true;
        return true;
    }

    public static (bool HasMiddle, float UpperOffset, float LowerOffset, float CenterY,
        float MiddleHalfHeight, float GapHeight) RollColumn(float columnSpacing, float viewHeight, float difficulty)
    {
        bool hasMiddle = Random.value < 0.5f;
        int step = Random.Range(-1, 2);
        float centerY = step * viewHeight * 0.07f;
        float middleHalfHeight = hasMiddle ? viewHeight * Mathf.Lerp(0.105f, 0.12f, difficulty) : 0f;
        float gapHeight = viewHeight * (hasMiddle
            ? Mathf.Lerp(0.21f, 0.17f, difficulty)
            : Mathf.Lerp(0.40f, 0.26f, difficulty));

        float stagger = hasMiddle ? 0f : columnSpacing * 0.18f;
        float upperOffset = !hasMiddle && Random.value < 0.5f ? stagger : 0f;
        return (hasMiddle, upperOffset, stagger - upperOffset, centerY, middleHalfHeight, gapHeight);
    }
}
