
using UnityEngine;
using UnityEngine.InputSystem;

public class Glow : MonoBehaviour
{
    public Color outlineColor = Color.yellow;

    [Range(0.001f, 0.1f)]
    public float outlineWidth = 0.02f;

    public bool isHighlighted = false;

    private Material outlineMaterial;
    private MeshFilter[] meshFilters;
    private SkinnedMeshRenderer[] skinnedMeshes;
    private Mesh bakedMesh;

    void Start()
    {
        meshFilters = GetComponentsInChildren<MeshFilter>();
        skinnedMeshes = GetComponentsInChildren<SkinnedMeshRenderer>();

        Shader shader = Shader.Find("Custom/Outline");

        if (shader == null)
        {
            Debug.LogError("Nie znaleziono shaderu Outline!");
            enabled = false;
            return;
        }

        outlineMaterial = new Material(shader);
        outlineMaterial.SetColor("_OutlineColor", outlineColor);
        outlineMaterial.SetFloat("_OutlineWidth", outlineWidth);

        bakedMesh = new Mesh();
    }

    void OnRenderObject()
    {
        if (!isHighlighted || outlineMaterial == null)
            return;

        outlineMaterial.SetPass(0);

        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null)
                continue;

            Graphics.DrawMeshNow(
                mf.sharedMesh,
                mf.transform.localToWorldMatrix
            );
        }

        foreach (SkinnedMeshRenderer smr in skinnedMeshes)
        {
            if (smr.sharedMesh == null)
                continue;

            bakedMesh.Clear();
            smr.BakeMesh(bakedMesh);

            Graphics.DrawMeshNow(
                bakedMesh,
                smr.transform.localToWorldMatrix
            );
        }
    }

    void Update()
    {
        if (Keyboard.current != null &&
    Keyboard.current.lKey.wasPressedThisFrame)
        {
            isHighlighted = !isHighlighted;
        }
    }

    void OnDestroy()
    {
        if (outlineMaterial != null)
            Destroy(outlineMaterial);

        if (bakedMesh != null)
            Destroy(bakedMesh);
    }
}
