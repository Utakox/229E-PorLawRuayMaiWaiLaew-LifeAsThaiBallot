using UnityEngine;

internal static class MapChunk
{
    public const int ColumnCount = 3;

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
