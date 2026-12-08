using System.IO;
using UnityEditor;
using UnityEngine;

public class CreateShovelMaterials : EditorWindow
{
    [MenuItem("Tools/Create LowPoly Shovel Materials")]
    public static void CreateMaterials()
    {
        string folder = "Assets/Materials/Shovels";
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("HDRP/Lit")
                        ?? Shader.Find("Standard");

        CreateMat(folder, shader, "Mat_Wood", new Color(0.45f, 0.28f, 0.15f), false, Color.black);
        CreateMat(folder, shader, "Mat_Kids_Blue", new Color(0.35f, 0.72f, 0.95f), false, Color.black);
        CreateMat(folder, shader, "Mat_Kids_Yellow", new Color(0.98f, 0.84f, 0.15f), false, Color.black);
        CreateMat(folder, shader, "Mat_Garden_Green", new Color(0.42f, 0.56f, 0.42f), false, Color.black);
        CreateMat(folder, shader, "Mat_Steel_Light", new Color(0.68f, 0.71f, 0.74f), false, Color.black);
        CreateMat(folder, shader, "Mat_Steel_Dark", new Color(0.32f, 0.35f, 0.38f), false, Color.black);
        CreateMat(folder, shader, "Mat_Reinforced_Orange", new Color(0.85f, 0.45f, 0.12f), false, Color.black);
        CreateMat(folder, shader, "Mat_Pro_Gold", new Color(0.82f, 0.62f, 0.12f), false, Color.black);
        CreateMat(folder, shader, "Mat_Titanium", new Color(0.72f, 0.78f, 0.84f), false, Color.black);
        CreateMat(folder, shader, "Mat_Carbon_Dark", new Color(0.16f, 0.17f, 0.19f), false, Color.black);
        CreateMat(folder, shader, "Mat_Carbon_Red", new Color(0.82f, 0.18f, 0.18f), false, Color.black);
        CreateMat(folder, shader, "Mat_Diamond_Cyan", new Color(0.28f, 0.88f, 0.92f), true, new Color(0.35f, 1.4f, 1.6f));
        CreateMat(folder, shader, "Mat_Plasma_Glow", new Color(0.15f, 0.85f, 1.0f), true, new Color(0.3f, 2.2f, 3.0f));

        AssetDatabase.Refresh();
        Debug.Log("Материалы для лопат созданы в " + folder);
    }

    private static void CreateMat(string folder, Shader shader, string name, Color color, bool emission, Color emissionColor)
    {
        string path = $"{folder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        if (emission)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emissionColor);
        }

        EditorUtility.SetDirty(mat);
    }
}