using UnityEngine;
using UnityEngine.UI;

// Centered text with odd width would land on half a pixel and look misaligned with the art.
[RequireComponent(typeof(Text))]
public class TextPixelSnap : BaseMeshEffect
{
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount == 0) return;
        UIVertex v = default;
        mesh.PopulateUIVertex(ref v, 0);
        var shift = new Vector3(Mathf.Floor(v.position.x + 0.01f) - v.position.x, Mathf.Round(v.position.y) - v.position.y, 0f);
        if (shift.sqrMagnitude < 0.0001f) return;
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref v, i);
            v.position += shift;
            mesh.SetUIVertex(v, i);
        }
    }
}
