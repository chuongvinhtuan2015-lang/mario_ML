using UnityEngine;

public static class Extensions
{
    // Checks if the rigidbody is colliding with an object in a given direction.
    public static bool Raycast(this Rigidbody2D rigidbody, Vector2 direction)
    {
        if (rigidbody.isKinematic) {
            return false;
        }

        Vector2 edge = rigidbody.ClosestPoint(rigidbody.position + direction);
        float radius = (edge - rigidbody.position).magnitude / 2f;
        float distance = radius + 0.125f;

        Vector2 point = rigidbody.position + (direction.normalized * distance);
        
        // Quét tất cả các Collider trong vùng chân Mario
        Collider2D[] colliders = Physics2D.OverlapCircleAll(point, radius);
        
        foreach (var collider in colliders)
        {
            // Bỏ qua chính bản thân Mario
            if (collider.attachedRigidbody == rigidbody) continue;
            // Bỏ qua các Trigger (như vùng kích hoạt sự kiện)
            if (collider.isTrigger) continue;

            // KIỂM TRA KẾT HỢP: Theo Tag HOẶC theo Layer
            bool isObstacle = collider.CompareTag("Ground") || collider.CompareTag("Pipe") || 
                             collider.CompareTag("Enemy") ||
                             collider.gameObject.layer == LayerMask.NameToLayer("Ground") ||
                             collider.gameObject.layer == LayerMask.NameToLayer("Pipe");

            if (isObstacle) return true;
        }
        
        return false;
    }

    // Checks if the transform is facing another transform in a given direction.
    public static bool DotTest(this Transform transform, Transform other, Vector2 testDirection)
    {
        Vector2 direction = other.position - transform.position;
        return Vector2.Dot(direction.normalized, testDirection) > 0.25f;
    }

}
