using UnityEngine;

public class Goomba : MonoBehaviour
{
    public Sprite flatSprite;
    
    private Vector3 initialPosition;
    private Sprite initialSprite;
    private bool hasRecorded = false;

    private void Awake()
    {
        RecordInitialState();
    }

    private void RecordInitialState()
    {
        if (hasRecorded) return;
        initialPosition = transform.position;
        initialSprite = GetComponent<SpriteRenderer>().sprite;
        hasRecorded = true;
    }

    public void ResetEntity()
    {
        if (!hasRecorded) RecordInitialState();

        StopAllCoroutines();
        CancelInvoke();
        
        transform.position = initialPosition;
        SpriteRenderer rend = GetComponent<SpriteRenderer>();
        rend.sprite = initialSprite;
        
        GetComponent<Collider2D>().enabled = true;
        
        // Sửa lỗi đứng im: OnBecameVisible không kích hoạt nếu vật thể ĐÃ ở trên màn hình lúc reset
        GetComponent<EntityMovement>().enabled = rend.isVisible;
        
        GetComponent<AnimatedSprite>().enabled = true;
        
        if (TryGetComponent(out DeathAnimation death)) death.enabled = false;
        
        gameObject.SetActive(true);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && collision.gameObject.TryGetComponent(out Player player))
        {
            if (player.starpower) {
                Hit();
            } else if (collision.transform.DotTest(transform, Vector2.down)) {
                Flatten();
            } else {
                player.Hit();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Shell")) {
            Hit();
        }
    }

    private void Flatten()
    {
        GetComponent<Collider2D>().enabled = false;
        GetComponent<EntityMovement>().enabled = false;
        GetComponent<AnimatedSprite>().enabled = false;
        GetComponent<SpriteRenderer>().sprite = flatSprite;
        
        // Thay vì Destroy, ta ẩn đi sau 0.5s để có thể Reset sau này
        Invoke(nameof(DisableObject), 0.5f);
    }

    private void Hit()
    {
        GetComponent<AnimatedSprite>().enabled = false;
        GetComponent<DeathAnimation>().enabled = true;
        
        // Thay vì Destroy, ta ẩn đi sau 3s
        Invoke(nameof(DisableObject), 3f);
    }

    private void DisableObject()
    {
        gameObject.SetActive(false);
    }

}
