using System.Collections.Generic;
using UnityEngine;

public class HerbivoreSpawner2D : MonoBehaviour
{
    [Header("Herbivore Prefabs (from Assets/Prefabs/Entity)")]
    [SerializeField] private List<GameObject> herbivorePrefabs = new List<GameObject>();

    [Header("Spawn Timing & Limits")]
    [SerializeField] private float spawnInterval = 4f;
    [SerializeField] private int maxAliveCount = 12;
    [SerializeField] private int initialSpawnCount = 5;

    [Header("Spawn Area & Collision Check")]
    [SerializeField] private Vector2 areaHalfSize = new Vector2(18f, 11f);
    [SerializeField] private float minDistanceFromPlayer = 5f;
    [SerializeField] private float obstacleCheckRadius = 0.85f;
    [SerializeField] private LayerMask obstacleLayer = ~0;

    private readonly List<GameObject> activeHerbivores = new List<GameObject>();
    private Transform playerTransform;
    private float nextSpawnTime;

    private void Start()
    {
        FindPlayer();

        for (int i = 0; i < initialSpawnCount; i++)
        {
            TrySpawnHerbivore();
        }

        nextSpawnTime = Time.time + spawnInterval;
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            FindPlayer();
        }

        activeHerbivores.RemoveAll(item => item == null);

        if (Time.time >= nextSpawnTime)
        {
            if (activeHerbivores.Count < maxAliveCount)
            {
                TrySpawnHerbivore();
            }
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    private void TrySpawnHerbivore()
    {
        if (herbivorePrefabs == null || herbivorePrefabs.Count == 0) return;

        GameObject chosenPrefab = herbivorePrefabs[Random.Range(0, herbivorePrefabs.Count)];
        if (chosenPrefab == null) return;

        if (TryGetValidSpawnPosition(out Vector2 spawnPos))
        {
            GameObject spawned = Instantiate(chosenPrefab, spawnPos, Quaternion.identity, transform);
            activeHerbivores.Add(spawned);
        }
    }

    private bool TryGetValidSpawnPosition(out Vector2 result)
    {
        for (int attempt = 0; attempt < 25; attempt++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(-areaHalfSize.x, areaHalfSize.x),
                Random.Range(-areaHalfSize.y, areaHalfSize.y)
            );

            if (playerTransform != null &&
                Vector2.Distance(candidate, playerTransform.position) < minDistanceFromPlayer)
            {
                continue;
            }

            Collider2D hit = Physics2D.OverlapCircle(candidate, obstacleCheckRadius, obstacleLayer);
            if (hit != null && !hit.isTrigger)
            {
                continue;
            }

            result = candidate;
            return true;
        }

        result = Vector2.zero;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(areaHalfSize.x * 2f, areaHalfSize.y * 2f, 0f));
    }
}
