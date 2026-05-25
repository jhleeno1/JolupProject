#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

public static class DividerAppearVfxSetupCreator
{
    private const string TargetFolder = "Assets/Temp/Prefabs/VS Info Button/VFX";
    private const string TargetVfxPath = TargetFolder + "/DividerAppear.vfx";
    private const string TargetPrefabPath = TargetFolder + "/DividerAppearVFX.prefab";
    private const string DividerPrefabPath = "Assets/Temp/Prefabs/VS Info Button/[Parent] Divider.prefab";
    private const string SourceTemplatePath = "Packages/com.unity.visualeffectgraph/Editor/Templates/04_Simple_Trail.vfx";

    [MenuItem("Tools/STS/Combat/Create Divider Appear VFX Setup")]
    public static void CreateSetup()
    {
        Directory.CreateDirectory(TargetFolder);

        if (!File.Exists(TargetVfxPath))
        {
            if (!AssetDatabase.CopyAsset(SourceTemplatePath, TargetVfxPath))
            {
                Debug.LogError($"Failed to copy VFX template: {SourceTemplatePath}");
                return;
            }
            AssetDatabase.ImportAsset(TargetVfxPath, ImportAssetOptions.ForceUpdate);
        }

        VisualEffectAsset asset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(TargetVfxPath);
        if (asset == null)
        {
            Debug.LogError($"Failed to load VFX asset: {TargetVfxPath}");
            return;
        }

        GameObject root = new GameObject("DividerAppearVFX");
        VisualEffect visualEffect = root.AddComponent<VisualEffect>();
        visualEffect.visualEffectAsset = asset;

        DividerAppearVfxPlayer player = root.AddComponent<DividerAppearVfxPlayer>();
        SerializedObject serializedPlayer = new SerializedObject(player);
        serializedPlayer.FindProperty("visualEffect").objectReferenceValue = visualEffect;
        serializedPlayer.ApplyModifiedPropertiesWithoutUndo();

        GameObject vfxPrefab = PrefabUtility.SaveAsPrefabAsset(root, TargetPrefabPath);
        Object.DestroyImmediate(root);

        AttachAnchorToDividerPrefab(vfxPrefab != null ? vfxPrefab.GetComponent<DividerAppearVfxPlayer>() : null);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Created divider appear VFX setup:\n{TargetVfxPath}\n{TargetPrefabPath}\n\nOpen DividerAppear.vfx and shape it into Sparkle, Thread/Ribbon, and Reveal Glow systems using the notes in DividerAppearVFX_README.md.");
    }

    private static void AttachAnchorToDividerPrefab(DividerAppearVfxPlayer appearPrefab)
    {
        if (appearPrefab == null)
        {
            Debug.LogWarning("DividerAppearVfxPlayer prefab was not created, so divider prefab was not updated.");
            return;
        }

        GameObject dividerRoot = PrefabUtility.LoadPrefabContents(DividerPrefabPath);
        if (dividerRoot == null)
        {
            Debug.LogWarning($"Divider prefab not found: {DividerPrefabPath}");
            return;
        }

        try
        {
            DividerVfxAnchor anchor = dividerRoot.GetComponent<DividerVfxAnchor>();
            if (anchor == null)
                anchor = dividerRoot.AddComponent<DividerVfxAnchor>();

            SerializedObject serializedAnchor = new SerializedObject(anchor);
            serializedAnchor.FindProperty("appearVfxPrefab").objectReferenceValue = appearPrefab;
            serializedAnchor.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(dividerRoot, DividerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(dividerRoot);
        }
    }
}
#endif
