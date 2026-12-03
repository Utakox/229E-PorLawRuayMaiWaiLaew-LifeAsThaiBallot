using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class BackgroundManager : MonoBehaviour
{
    [Header("Background Settings")]
    public List<Sprite> backgrounds;
    public float switchInterval = 40f;
    public float fadeDuration = 1.5f;

    [Header("References")]
    public Image bgCurrent;
    public Image bgNext;
    [SerializeField] private MasterObstacleSpawner chunkSpawner;

    public int CurrentIndex { get; private set; } = 0;
    public event System.Action<int> OnBackgroundChanged;

    private readonly List<int> remainingPool = new();
    private Coroutine chunkFade;

    private void OnEnable()
    {
        if (chunkSpawner != null)
            chunkSpawner.ChunkEntered += HandleChunkEntered;

        if (backgrounds == null || backgrounds.Count == 0)
            return;

        ShowCurrentBackground();
        if (chunkSpawner == null && backgrounds.Count > 1)
        {
            RefillPool();
            StartCoroutine(SwitchLoop());
        }
    }

    private void OnDisable()
    {
        if (chunkSpawner != null)
            chunkSpawner.ChunkEntered -= HandleChunkEntered;

        StopAllCoroutines();
        chunkFade = null;
    }

    private void HandleChunkEntered(MapChunk chunk)
    {
        int nextIndex = chunk.ZoneIndex;
        if (nextIndex == CurrentIndex || backgrounds == null || nextIndex >= backgrounds.Count)
            return;

        if (chunkFade != null)
        {
            StopCoroutine(chunkFade);
            ShowCurrentBackground();
        }

        SetCurrentIndex(nextIndex);
        chunkFade = StartCoroutine(FadeToNext(nextIndex));
    }

    private void SetCurrentIndex(int index)
    {
        CurrentIndex = index;
        OnBackgroundChanged?.Invoke(index);
    }

    private void ShowCurrentBackground()
    {
        bgCurrent.sprite = backgrounds[CurrentIndex];
        bgCurrent.color = Color.white;
        bgNext.color = new Color(1, 1, 1, 0);
    }

    void RefillPool()
    {
        remainingPool.Clear();
        for (int i = 0; i < backgrounds.Count; i++)
            remainingPool.Add(i);
        remainingPool.Remove(CurrentIndex);
    }

    IEnumerator SwitchLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(switchInterval);

            if (remainingPool.Count == 0) RefillPool();
            int randomPick = Random.Range(0, remainingPool.Count);
            int nextIndex = remainingPool[randomPick];
            remainingPool.RemoveAt(randomPick);

            yield return FadeToNext(nextIndex);
            SetCurrentIndex(nextIndex);
        }
    }

    IEnumerator FadeToNext(int nextIndex)
    {
        bgNext.sprite = backgrounds[nextIndex];
        bgNext.color = new Color(1, 1, 1, 0);

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Clamp01(t / fadeDuration);
            bgNext.color = new Color(1, 1, 1, alpha);
            yield return null;
        }

        bgCurrent.sprite = backgrounds[nextIndex];
        bgCurrent.color = Color.white;
        bgNext.color = new Color(1, 1, 1, 0);

        chunkFade = null;
    }
}
