#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Populates Humanoid muscle curves for the custom enemy, cultist, and La Voix animation clips
/// so they animate any Synty Humanoid rig cleanly without replacing existing GUIDs.
/// </summary>
[InitializeOnLoad]
public static class EnemyAnimationBuilder
{
    private const string EnemyAttackPath = "Assets/_/Animations/EnemyAttack.anim";
    private const string LaVoixAttackPath = "Assets/_/Animations/LaVoixAttack.anim";
    private const string ResonantRitualPath = "Assets/_/Animations/ResonantRitual.anim";
    private const string ResonantDeathPath = "Assets/_/Animations/ResonantDeath.anim";

    static EnemyAnimationBuilder()
    {
        EditorApplication.delayCall += EnsureClipsPopulated;
    }

    private static void EnsureClipsPopulated()
    {
        if (NeedsCurves(EnemyAttackPath) ||
            NeedsCurves(LaVoixAttackPath) ||
            NeedsCurves(ResonantRitualPath) ||
            NeedsCurves(ResonantDeathPath))
        {
            BuildAllClips();
        }
    }

    private static bool NeedsCurves(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        return clip != null && AnimationUtility.GetCurveBindings(clip).Length == 0;
    }

    [MenuItem("Tools/Black Hollow/Rebuild Enemy Animations")]
    public static void BuildAllClips()
    {
        BuildEnemyAttackClip();
        BuildLaVoixAttackClip();
        BuildResonantRitualClip();
        BuildResonantDeathClip();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void BuildEnemyAttackClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(EnemyAttackPath);
        if (clip == null) return;

        clip.ClearCurves();
        SetClipLoop(clip, false);

        SetMuscleCurve(clip, "Spine Front-Back", (0f, 0f), (0.2f, -0.35f), (0.45f, 0.5f), (0.75f, 0f));
        SetMuscleCurve(clip, "Chest Front-Back", (0f, 0f), (0.2f, -0.3f), (0.45f, 0.45f), (0.75f, 0f));
        SetMuscleCurve(clip, "Right Shoulder Down-Up", (0f, 0f), (0.2f, 0.4f), (0.45f, -0.2f), (0.75f, 0f));
        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, -0.4f), (0.2f, 0.75f), (0.45f, -0.1f), (0.75f, -0.4f));
        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0f), (0.2f, -0.35f), (0.45f, 0.9f), (0.75f, 0f));
        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, 0.5f), (0.2f, 0.1f), (0.45f, 0.85f), (0.75f, 0.5f));
        SetMuscleCurve(clip, "Left Arm Down-Up", (0f, -0.4f), (0.25f, 0.1f), (0.5f, -0.2f), (0.75f, -0.4f));
        SetMuscleCurve(clip, "Left Arm Front-Back", (0f, 0f), (0.25f, 0.35f), (0.5f, -0.25f), (0.75f, 0f));

        EditorUtility.SetDirty(clip);
    }

    private static void BuildLaVoixAttackClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(LaVoixAttackPath);
        if (clip == null) return;

        clip.ClearCurves();
        SetClipLoop(clip, false);

        SetMuscleCurve(clip, "Spine Front-Back", (0f, 0f), (0.25f, -0.45f), (0.5f, 0.65f), (0.85f, 0f));
        SetMuscleCurve(clip, "Chest Front-Back", (0f, 0f), (0.25f, -0.4f), (0.5f, 0.6f), (0.85f, 0f));
        SetMuscleCurve(clip, "Head Nod Down-Up", (0f, 0f), (0.25f, 0.4f), (0.5f, -0.3f), (0.85f, 0f));

        SetMuscleCurve(clip, "Right Shoulder Down-Up", (0f, 0f), (0.25f, 0.65f), (0.5f, -0.3f), (0.85f, 0f));
        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, -0.3f), (0.25f, 0.9f), (0.5f, 0.25f), (0.85f, -0.3f));
        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.1f), (0.25f, -0.2f), (0.5f, 0.95f), (0.85f, 0.1f));
        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, 0.5f), (0.25f, 0.6f), (0.5f, 0.95f), (0.85f, 0.5f));

        SetMuscleCurve(clip, "Left Shoulder Down-Up", (0f, 0f), (0.25f, 0.65f), (0.5f, -0.3f), (0.85f, 0f));
        SetMuscleCurve(clip, "Left Arm Down-Up", (0f, -0.3f), (0.25f, 0.9f), (0.5f, 0.25f), (0.85f, -0.3f));
        SetMuscleCurve(clip, "Left Arm Front-Back", (0f, 0.1f), (0.25f, -0.2f), (0.5f, 0.95f), (0.85f, 0.1f));
        SetMuscleCurve(clip, "Left Forearm Stretch", (0f, 0.5f), (0.25f, 0.6f), (0.5f, 0.95f), (0.85f, 0.5f));

        EditorUtility.SetDirty(clip);
    }

    private static void BuildResonantRitualClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ResonantRitualPath);
        if (clip == null) return;

        clip.ClearCurves();
        SetClipLoop(clip, true);

        SetMuscleCurve(clip, "Spine Front-Back", (0f, -0.15f), (0.75f, 0.1f), (1.5f, -0.15f));
        SetMuscleCurve(clip, "Head Nod Down-Up", (0f, 0.35f), (0.75f, 0.55f), (1.5f, 0.35f));
        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, 0.65f), (0.75f, 0.85f), (1.5f, 0.65f));
        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.65f), (0.75f, 0.75f), (1.5f, 0.65f));
        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, 0.7f), (0.75f, 0.85f), (1.5f, 0.7f));
        SetMuscleCurve(clip, "Left Arm Down-Up", (0f, 0.65f), (0.75f, 0.85f), (1.5f, 0.65f));
        SetMuscleCurve(clip, "Left Arm Front-Back", (0f, 0.65f), (0.75f, 0.75f), (1.5f, 0.65f));
        SetMuscleCurve(clip, "Left Forearm Stretch", (0f, 0.7f), (0.75f, 0.85f), (1.5f, 0.7f));

        EditorUtility.SetDirty(clip);
    }

    private static void BuildResonantDeathClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ResonantDeathPath);
        if (clip == null) return;

        clip.ClearCurves();
        SetClipLoop(clip, false);

        SetMuscleCurve(clip, "Spine Front-Back", (0f, 0f), (0.35f, 0.5f), (1.0f, 0.9f));
        SetMuscleCurve(clip, "Chest Front-Back", (0f, 0f), (0.35f, 0.4f), (1.0f, 0.8f));
        SetMuscleCurve(clip, "Head Nod Down-Up", (0f, 0.2f), (0.5f, -0.6f), (1.0f, -0.8f));
        SetMuscleCurve(clip, "Left Upper Leg Front-Back", (0f, 0f), (0.4f, 0.8f), (1.0f, 0.9f));
        SetMuscleCurve(clip, "Left Lower Leg Stretch", (0f, 0.8f), (0.4f, -0.8f), (1.0f, -0.9f));
        SetMuscleCurve(clip, "Right Upper Leg Front-Back", (0f, 0f), (0.4f, 0.8f), (1.0f, 0.9f));
        SetMuscleCurve(clip, "Right Lower Leg Stretch", (0f, 0.8f), (0.4f, -0.8f), (1.0f, -0.9f));
        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, 0.5f), (0.5f, -0.6f), (1.0f, -0.8f));
        SetMuscleCurve(clip, "Left Arm Down-Up", (0f, 0.5f), (0.5f, -0.6f), (1.0f, -0.8f));

        EditorUtility.SetDirty(clip);
    }

    private static void SetClipLoop(AnimationClip clip, bool loop)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }

    private static void SetMuscleCurve(AnimationClip clip, string muscleName, params (float time, float value)[] keys)
    {
        if (Array.IndexOf(HumanTrait.MuscleName, muscleName) < 0)
        {
            Debug.LogWarning($"[EnemyAnimationBuilder] Unknown muscle name: {muscleName}");
            return;
        }

        Keyframe[] keyframes = new Keyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            keyframes[i] = new Keyframe(keys[i].time, keys[i].value);
        }

        AnimationCurve curve = new AnimationCurve(keyframes);
        clip.SetCurve(string.Empty, typeof(Animator), muscleName, curve);
    }
}
#endif
