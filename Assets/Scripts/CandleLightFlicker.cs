using UnityEngine;

public sealed class CandleLightFlicker : MonoBehaviour
{
    [SerializeField] private float intensityVariation = 0.08f;
    [SerializeField] private float flickerSpeed = 7f;

    private Light[] candleLights;
    private float[] baseIntensities;
    private float[] noiseOffsets;

    private void Awake()
    {
        candleLights = GetComponentsInChildren<Light>();
        baseIntensities = new float[candleLights.Length];
        noiseOffsets = new float[candleLights.Length];

        for (int i = 0; i < candleLights.Length; i++)
        {
            baseIntensities[i] = candleLights[i].intensity;
            noiseOffsets[i] = Random.value * 100f;
        }
    }

    private void Update()
    {
        for (int i = 0; i < candleLights.Length; i++)
        {
            float flicker = (Mathf.PerlinNoise(noiseOffsets[i], Time.time * flickerSpeed) - 0.5f) * 2f;
            candleLights[i].intensity = baseIntensities[i] * (1f + flicker * intensityVariation);
        }
    }
}
