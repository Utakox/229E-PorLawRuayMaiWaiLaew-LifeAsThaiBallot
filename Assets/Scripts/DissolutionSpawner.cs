using UnityEngine;
using System.Collections;

public class DissolutionSpawner : MonoBehaviour
{
    public GameObject paperPrefab;
    public GameObject warningUI;
    public float shootInterval = 5f;
    public float yRange = 3f;
    public AudioClip warningSound;
    [SerializeField] private MasterObstacleSpawner chunkSpawner;

    private AudioSource audioSource; // เพิ่ม AudioSource ที่ตัว Spawner เอง
    private Coroutine chunkAttack;

    private void Awake()
    {
        if (warningUI != null) warningUI.SetActive(false);

        // เพิ่ม AudioSource บน GameObject นี้แทน
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.clip = warningSound;

    }

    private void OnEnable()
    {
        if (chunkSpawner != null)
            chunkSpawner.ChunkEntered += HandleChunkEntered;
        else
            StartCoroutine(ShootingRoutine());
    }

    private void OnDisable()
    {
        if (chunkSpawner != null)
            chunkSpawner.ChunkEntered -= HandleChunkEntered;

        StopAllCoroutines();
        chunkAttack = null;
        if (audioSource != null)
            SetWarning(false);
    }

    private void HandleChunkEntered(MapChunk chunk)
    {
        if (chunk.HasDissolutionAttack && chunkAttack == null)
            chunkAttack = StartCoroutine(WarnAndShoot());
    }

    IEnumerator ShootingRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(shootInterval);

            yield return WarnAndShoot();
        }
    }

    private IEnumerator WarnAndShoot()
    {
        SetWarning(true);
        yield return new WaitForSeconds(3f);
        SetWarning(false);
        SpawnPaper();
        chunkAttack = null;
    }

    private void SetWarning(bool show)
    {
        if (warningUI != null)
            warningUI.SetActive(show);

        if (show && warningSound != null)
            audioSource.Play();
        else
            audioSource.Stop();
    }

    void SpawnPaper()
    {
        float randomY = transform.position.y + Random.Range(-yRange, yRange);
        Vector3 spawnPos = new Vector3(transform.position.x, randomY, transform.position.z);
        Instantiate(paperPrefab, spawnPos, paperPrefab.transform.rotation);
    }
}
