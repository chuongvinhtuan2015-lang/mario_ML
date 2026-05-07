using UnityEngine;
using Unity.MLAgents.Sensors;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class MarioTrainHelper : MonoBehaviour
{
    [Header("Settings")]
    public RayPerceptionSensorComponent2D raySensor;
    
    [Tooltip("Dùng để chỉnh tay nếu tia bị lệch so với gốc")]
    public float manualOffset = 0f;

    void Start()
    {
        if (raySensor == null) {
            raySensor = GetComponent<RayPerceptionSensorComponent2D>();
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (raySensor == null) {
            raySensor = GetComponent<RayPerceptionSensorComponent2D>();
        }

        if (raySensor != null && Selection.activeGameObject != gameObject)
        {
            float rayLength = raySensor.RayLength;
            int raysPerDirection = raySensor.RaysPerDirection;
            float maxRayDegrees = raySensor.MaxRayDegrees;
            float radius = raySensor.SphereCastRadius;
            LayerMask mask = raySensor.RayLayerMask;

            // Vẽ tia trung tâm (Baseline là hướng Lên - Up)
            DrawRay(manualOffset, rayLength, radius, mask);

            // Vẽ các tia ở hai bên
            if (raysPerDirection > 0)
            {
                float angleStep = maxRayDegrees / raysPerDirection;
                for (int i = 1; i <= raysPerDirection; i++)
                {
                    float angle = angleStep * i;
                    DrawRay(manualOffset + angle, rayLength, radius, mask);
                    DrawRay(manualOffset - angle, rayLength, radius, mask);
                }
            }
        }
    }

    private void DrawRay(float angle, float length, float radius, LayerMask mask)
    {
        // Đổi hướng gốc từ Vector3.right sang Vector3.up để khớp với ray "hướng lên trời"
        Vector3 localDir = Quaternion.Euler(0, 0, angle) * Vector3.up;
        
        Vector3 worldDir = transform.TransformDirection(localDir);

        RaycastHit2D hit = Physics2D.CircleCast(transform.position, radius, worldDir, length, mask);

        if (hit.collider != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, hit.centroid);
            Gizmos.DrawWireSphere(hit.centroid, radius);
        }
        else
        {
            Gizmos.color = Color.white;
            Vector3 endPoint = transform.position + worldDir * length;
            Gizmos.DrawLine(transform.position, endPoint);
            Gizmos.DrawWireSphere(endPoint, radius);
        }
    }

    void LateUpdate()
    {
        if (!EditorApplication.isPlaying || SceneView.lastActiveSceneView == null) return;

        Vector3 currentPivot = SceneView.lastActiveSceneView.pivot;
        Vector3 targetPivot = new Vector3(transform.position.x, transform.position.y, currentPivot.z);
        
        SceneView.lastActiveSceneView.pivot = targetPivot;
        SceneView.lastActiveSceneView.Repaint();
    }
#endif
}