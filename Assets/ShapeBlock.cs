using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(PolygonCollider2D))]
public class ShapeBlock : MonoBehaviour
{
    public float Width { get; private set; }    // 目前的寬
    public float Height { get; private set; }   // 目前的高

    public void SetShape(Vector2[] pts)
    {
        // 碰撞外形
        GetComponent<PolygonCollider2D>().SetPath(0, pts);

        // 畫面上看得到的形狀
        var verts = new Vector3[pts.Length];
        for (int i = 0; i < pts.Length; i++) verts[i] = pts[i];

        // 把多邊形切成三角形（凸多邊形用扇形切法就夠）
        var tris = new int[(pts.Length - 2) * 3];
        for (int i = 0; i < pts.Length - 2; i++)
        {
            tris[i * 3] = 0; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = i + 2;
        }

        var mesh = new Mesh { vertices = verts, triangles = tris };
        var colors = new Color[pts.Length];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;   // 讓材質顏色正常顯示
        mesh.colors = colors;
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().mesh = mesh;
    }

    // 以中心為原點：輸入的座標 = 方塊中心，旋轉也繞著中心轉
    public void MakeBox(float w, float h)
    {
        Width = w; Height = h;
        float hw = w / 2f, hh = h / 2f;
        SetShape(new Vector2[] { new(-hw, -hh), new(-hw, hh), new(hw, hh), new(hw, -hh) });
    }

    // 直角在左下，斜面往右下；以底邊中點為原點
    public void MakeRamp(float w, float angle)
    {
        float h = w * Mathf.Tan(angle * Mathf.Deg2Rad);
        Width = w; Height = h;
        float hw = w / 2f;
        SetShape(new Vector2[] { new(-hw, 0), new(-hw, h), new(hw, 0) });
    }
}