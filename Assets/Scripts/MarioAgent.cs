using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;

public class MarioAgent : Agent
{
    private PlayerMovement movement;
    private Player player;
    private Rigidbody2D rb;
    
    private Vector3 startPosition;
    private float maxDistanceTraveled = 0f;
    private float stuckTimer;
    private float killedEnemySignal = 0f; // Tín hiệu vừa giết quái
    
    private Goomba[] allGoombas;
    private Koopa[] allKoopas;
    
    [Header("References")]
    public SideScrollingCamera agentCamera; // Gán Camera của Agent vào đây

    [Header("Training Settings")]
    [Range(1f, 100f)]
    public float trainingTimeScale = 10.0f;

    // Tự động cấu hình Behavior Parameters trong Unity Editor
    private void OnValidate()
    {
        var bp = GetComponent<BehaviorParameters>();
        if (bp != null)
        {
            // ❌ KHÔNG hardcode VectorObservationSize ở đây nữa để Unity tự tính tổng (Vector + Ray Sensor)
            // bp.BrainParameters.VectorObservationSize = 6; 
            
            // Nhánh 1: Di chuyển (3), Nhánh 2: Nhảy (2: Không, Có)
            bp.BrainParameters.ActionSpec = new ActionSpec(0, new int[] { 3, 2 });
            
            bp.BehaviorName = "MarioLearning";
        }
    }

    public override void Initialize()
    {
        Application.runInBackground = true;
        movement = GetComponent<PlayerMovement>();
        player = GetComponent<Player>();
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
        
        movement.isAI = true;
        
        // Tìm tất cả quái trong scene để reset sau này
        allGoombas = FindObjectsByType<Goomba>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        allKoopas = FindObjectsByType<Koopa>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    private void Update()
    {
        Time.timeScale = trainingTimeScale;
    }

    public override void OnEpisodeBegin()
    {
        // 1. Reset Camera reference
        if (agentCamera == null) {
            agentCamera = GetComponentInParent<SideScrollingCamera>();
            if (agentCamera == null) agentCamera = FindFirstObjectByType<SideScrollingCamera>();
        }

        // 2. Teleport Mario về "đầu khung hình hiện tại" (mép trái camera)
        if (agentCamera != null && agentCamera.TryGetComponent(out Camera cam)) {
            float leftEdgeX = cam.ScreenToWorldPoint(Vector2.zero).x;
            // Đặt Mario ở mép trái (thụt vào 1 unit để không bị kẹt)
            // Nâng Y lên một chút so với startPosition để rơi xuống đất an toàn
            transform.position = new Vector3(leftEdgeX + 1f, startPosition.y + 2f, transform.position.z);
        } else {
            transform.position = startPosition;
        }
        
        // 3. Reset trạng thái vật lý và Player
        if (player == null) player = GetComponent<Player>();
        if (player != null) player.ResetState(); 
        
        if (rb != null) {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (movement != null) {
            movement.velocity = Vector2.zero;
            movement.SetAIInput(0, 0); 
        }

        maxDistanceTraveled = transform.position.x - startPosition.x;
        stuckTimer = 0f;
        
        // 4. Reset tất cả quái về vị trí cũ (Thay thế cho LoadLevel)
        if (allGoombas != null) {
            foreach (var goomba in allGoombas) if (goomba != null) goomba.ResetEntity();
        }
        if (allKoopas != null) {
            foreach (var koopa in allKoopas) if (koopa != null) koopa.ResetEntity();
        }
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // 1. Khoảng cách hiện tại (1) - Đã chuẩn hóa (giả sử màn dài khoảng 200 đơn vị)
        sensor.AddObservation((transform.position.x - startPosition.x) / 200f);

        // 2. Vận tốc X và Y (2)
        sensor.AddObservation(rb.linearVelocity.x / movement.moveSpeed);
        sensor.AddObservation(rb.linearVelocity.y / 10f);

        // 3. Trạng thái đứng trên đất (1)
        sensor.AddObservation(movement.grounded ? 1f : 0f);

        // 4. Trạng thái Mario Lớn/Nhỏ (1)
        sensor.AddObservation(player.big ? 1f : 0f);

        // 5. Tín hiệu vừa giết quái (1) - Giúp AI biết đã xong việc
        sensor.AddObservation(killedEnemySignal);
        // Chú ý: Việc reset killedEnemySignal đã được chuyển sang OnActionReceived
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        int moveAction = actions.DiscreteActions[0];
        float horizontal = 0f;
        if (moveAction == 1) horizontal = 1f;
        else if (moveAction == 2) horizontal = -1f;

        int jumpAction = actions.DiscreteActions[1];

        movement.SetAIInput(horizontal, jumpAction);

        float currentDistance = transform.position.x - startPosition.x;

        // === KIỂM TRA KẸT ===
        // Theo ý bạn, chúng ta giữ nguyên stuckTimer 15s cho mọi trường hợp
        // (Đã loại bỏ logic reset sớm ở mép màn hình)

        // === REWARD TIẾN VỀ PHÍA TRƯỚC ===
        if (currentDistance > maxDistanceTraveled)
        {
            float diff = currentDistance - maxDistanceTraveled;
            AddReward(diff * 1.0f); // Thưởng đơn giản, tỷ lệ thuận với khoảng cách tiến được
            maxDistanceTraveled = currentDistance;
            
            // Đã tiến xa hơn kỉ lục cũ -> Reset bộ đếm thời gian kẹt
            stuckTimer = 0f;
        }
        else
        {
            // Nếu không tiến thêm được kỉ lục mới (đứng im, đi lùi, hoặc nhảy tại chỗ)
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer > 15f) 
            {
                EndAgentEpisode(-1.0f); // Phạt và reset
                return;
            }
        }

        // === PHẠT ĐI LÙI ===
        if (rb.linearVelocity.x < -0.1f)
        {
            AddReward(-0.01f);
        }

        // === PHẠT THỜI GIAN NHẸ ===
        AddReward(-0.001f);
        
        // Reset các tín hiệu tạm thời sau khi xử lý xong 1 action step
        killedEnemySignal = 0f; 
    }

    public void GiveReward(float amount, bool isKill = false)
    {
        if (isKill) killedEnemySignal = 1f;
        AddReward(amount);
    }

    // GỌI HÀM NÀY TỪ SCRIPT KHÁC KHI MARIO CHẠM CỜ
    public void OnReachFlag()
    {
        EndAgentEpisode(10f); // Thưởng cực lớn khi hoàn thành màn chơi
    }

    // GỌI HÀM NÀY TỪ SCRIPT KHÁC KHI MARIO CHẾT (Rơi hố, chạm quái...)
    public void OnDie()
    {
        EndAgentEpisode(-1.0f); // Phạt khi chết
    }

    public void EndAgentEpisode(float finalReward)
    {
        SetReward(finalReward);
        EndEpisode();
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActions = actionsOut.DiscreteActions;
        
        // Điều khiển ngang
        discreteActions[0] = 0;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) discreteActions[0] = 1;
        else if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) discreteActions[0] = 2;

        // Điều khiển nhảy (0: Không, 1: Nhảy)
        discreteActions[1] = (Input.GetKey(KeyCode.Space)) ? 1 : 0;
    }
}
