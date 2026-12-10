using ColliderEventSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class GateOpenAction : ActionBase
{
    [SerializeField] private BoolVariable hasKey;
    [SerializeField] private string nextScene = "Niveau_2";

    private bool loading;

    private void Awake()
    {
        if (hasKey == null || string.IsNullOrWhiteSpace(nextScene))
        {
            Debug.LogError("GateOpenAction requires the key variable and destination scene.", this);
            enabled = false;
        }
    }

    public override void Execute()
    {
        if (loading || hasKey == null || !hasKey.RuntimeValue)
        {
            return;
        }

        loading = true;
        SceneManager.LoadScene(nextScene);
    }
}
