using UnityEngine;

// 修正反彈時多出來的能量
// 物理引擎每一步都先加重力、再算反彈，所以碰撞的那一步多算了一次重力：
//   反彈速度多了 e·g·Δt（彈性 1 時每次約 0.196 m/s），會越彈越高
// 這裡在碰到固定物體（地板、斜面）的那一步，把多出來的速度和位移扣掉
[RequireComponent(typeof(Rigidbody2D))]
public class BounceCorrection : MonoBehaviour
{
    private Rigidbody2D rb;

    void Awake() => rb = GetComponent<Rigidbody2D>();

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (rb.bodyType != RigidbodyType2D.Dynamic || collision.contactCount == 0) return;

        // 兩個動態物體互撞時，兩邊受到的重力加速度一樣，會互相抵消，不用修正
        Rigidbody2D other = collision.rigidbody;
        if (other != null && other.bodyType == RigidbodyType2D.Dynamic) return;

        float e = Mathf.Max(Bounciness(collision.collider), Bounciness(collision.otherCollider));
        if (e <= 0f) return;

        // 法線統一成「離開表面」的方向，也就是反彈後的方向
        Vector2 normal = collision.GetContact(0).normal;
        float vn = Vector2.Dot(rb.linearVelocity, normal);
        if (vn < 0f) { normal = -normal; vn = -vn; }

        float g = -Vector2.Dot(Physics2D.gravity * rb.gravityScale, normal);   // 壓向表面的重力分量
        float excess = e * g * Time.fixedDeltaTime;
        if (excess <= 0f || vn <= excess) return;   // 沒有真的彈起來就不處理

        // 物體的旋轉是鎖住的（Freeze Rotation Z），所以只需要修正移動
        rb.linearVelocity -= normal * excess;
        rb.position -= normal * (excess * Time.fixedDeltaTime);
    }

    static float Bounciness(Collider2D col) =>
        col != null && col.sharedMaterial != null ? col.sharedMaterial.bounciness : 0f;
}
