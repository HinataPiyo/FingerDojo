#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>選択したAnimationClipをControllerへ格納するEditor機能を提供する。</summary>
public static class AnimationClipUtility
{
    /// <summary>選択したクリップをControllerへ格納し、参照を更新する。</summary>
    [MenuItem("Assets/Animation/Move Clips To Controller")]
    private static void MoveClipsToController()
    {
        var controller =
            Selection.activeObject as AnimatorController;

        if (controller == null)
        {
            Debug.LogError("AnimatorControllerを選択してください。");
            return;
        }

        var selectedClips = new List<AnimationClip>();

        foreach (var obj in Selection.objects)
        {
            if (obj is AnimationClip clip &&
                !AssetDatabase.IsSubAsset(clip))
            {
                selectedClips.Add(clip);
            }
        }

        if (selectedClips.Count == 0)
        {
            Debug.LogWarning("AnimationClipが選択されていません。");
            return;
        }

        Undo.RegisterCompleteObjectUndo(
            controller,
            "Embed AnimationClips"
        );

        // 元Clipと複製Clipの対応表
        var replacements =
            new Dictionary<AnimationClip, AnimationClip>();

        foreach (var original in selectedClips)
        {
            // AnimationClipを複製
            var copy = Object.Instantiate(original);
            copy.name = original.name;

            // Controllerにサブアセットとして追加
            AssetDatabase.AddObjectToAsset(copy, controller);

            replacements.Add(original, copy);
        }

        // Controller内のStateの参照を差し替える
        foreach (var layer in controller.layers)
        {
            ReplaceStateMachine(
                layer.stateMachine,
                replacements
            );
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"{replacements.Count}個のAnimationClipを格納し、参照を更新しました。"
        );
    }

    private static void ReplaceStateMachine(
        AnimatorStateMachine stateMachine,
        Dictionary<AnimationClip, AnimationClip> replacements)
    {
        // Stateを処理
        foreach (var child in stateMachine.states)
        {
            ReplaceMotion(child.state, replacements);
        }

        // 子StateMachineを再帰的に処理
        foreach (var child in stateMachine.stateMachines)
        {
            ReplaceStateMachine(child.stateMachine, replacements);
        }
    }

    private static void ReplaceMotion(
        AnimatorState state,
        Dictionary<AnimationClip, AnimationClip> replacements)
    {
        state.motion = ReplaceMotionReference(
            state.motion,
            replacements
        );

        EditorUtility.SetDirty(state);
    }

    private static Motion ReplaceMotionReference(
        Motion motion,
        Dictionary<AnimationClip, AnimationClip> replacements)
    {
        if (motion is AnimationClip clip)
        {
            if (replacements.TryGetValue(clip, out var replacement))
            {
                return replacement;
            }

            return clip;
        }

        if (motion is BlendTree blendTree)
        {
            var children = blendTree.children;

            for (int i = 0; i < children.Length; i++)
            {
                children[i].motion = ReplaceMotionReference(
                    children[i].motion,
                    replacements
                );
            }

            blendTree.children = children;
            EditorUtility.SetDirty(blendTree);
        }

        return motion;
    }

    /// <summary>選択したサブアセットを削除して保存する。</summary>
    [MenuItem("Assets/Animation/Delete Selected SubAssets")]
    private static void DeleteSubAssets()
    {
        foreach (var obj in Selection.objects)
        {
            if (!AssetDatabase.IsSubAsset(obj))
                continue;

            Undo.DestroyObjectImmediate(obj);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
#endif
