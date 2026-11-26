using System;
using System.Collections;
using System.Collections.Generic;
using ColliderEventSystem;
using UnityEngine;

/// <summary>
/// Keeps all assigned enemies disabled on scene entry and activates them wave by wave,
/// one by one, as books (BoolVariables) or progression zones are triggered.
/// </summary>
public sealed class ProgressiveEnemySpawner : MonoBehaviour
{
    [Serializable]
    public sealed class EnemyWave
    {
        public GameObject[] enemies = Array.Empty<GameObject>();
    }

    [SerializeField] private EnemyWave[] waves = Array.Empty<EnemyWave>();
    [SerializeField] private BoolVariable[] watchedVariables = Array.Empty<BoolVariable>();
    [SerializeField] private bool resetWatchedVariablesOnAwake = true;
    [SerializeField, Min(0f)] private float spawnDelayBetweenEnemies = 0.6f;

    private readonly Queue<GameObject> pendingEnemies = new Queue<GameObject>();
    private bool[] triggeredVariables;
    private int nextWaveIndex;
    private Coroutine spawnCoroutine;

    private void Awake()
    {
        DeactivateAllEnemies();

        if (watchedVariables != null && watchedVariables.Length > 0)
        {
            triggeredVariables = new bool[watchedVariables.Length];
            for (int i = 0; i < watchedVariables.Length; i++)
            {
                if (watchedVariables[i] != null && resetWatchedVariablesOnAwake)
                {
                    watchedVariables[i].ResetRuntimeValue();
                }

                triggeredVariables[i] = watchedVariables[i] != null && watchedVariables[i].RuntimeValue;
            }
        }
    }

    private void Update()
    {
        if (watchedVariables == null || triggeredVariables == null)
        {
            return;
        }

        for (int i = 0; i < watchedVariables.Length; i++)
        {
            BoolVariable variable = watchedVariables[i];
            if (variable == null || triggeredVariables[i] || !variable.RuntimeValue)
            {
                continue;
            }

            triggeredVariables[i] = true;
            AdvanceWave();
        }
    }

    private void OnDisable()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    /// <summary>
    /// Enqueues the next wave of enemies so they appear one by one.
    /// </summary>
    public void AdvanceWave()
    {
        if (waves == null || nextWaveIndex >= waves.Length)
        {
            return;
        }

        EnemyWave wave = waves[nextWaveIndex];
        nextWaveIndex++;

        if (wave == null || wave.enemies == null)
        {
            return;
        }

        for (int i = 0; i < wave.enemies.Length; i++)
        {
            if (wave.enemies[i] != null)
            {
                pendingEnemies.Enqueue(wave.enemies[i]);
            }
        }

        if (spawnCoroutine == null && pendingEnemies.Count > 0)
        {
            spawnCoroutine = StartCoroutine(SpawnPendingEnemiesOneByOne());
        }
    }

    private void DeactivateAllEnemies()
    {
        if (waves == null)
        {
            return;
        }

        for (int w = 0; w < waves.Length; w++)
        {
            EnemyWave wave = waves[w];
            if (wave == null || wave.enemies == null)
            {
                continue;
            }

            for (int e = 0; e < wave.enemies.Length; e++)
            {
                if (wave.enemies[e] != null)
                {
                    wave.enemies[e].SetActive(false);
                }
            }
        }
    }

    private IEnumerator SpawnPendingEnemiesOneByOne()
    {
        while (pendingEnemies.Count > 0)
        {
            GameObject enemy = pendingEnemies.Dequeue();
            if (enemy != null)
            {
                enemy.SetActive(true);
            }

            if (pendingEnemies.Count > 0 && spawnDelayBetweenEnemies > 0f)
            {
                yield return new WaitForSeconds(spawnDelayBetweenEnemies);
            }
            else
            {
                yield return null;
            }
        }

        spawnCoroutine = null;
    }
}
