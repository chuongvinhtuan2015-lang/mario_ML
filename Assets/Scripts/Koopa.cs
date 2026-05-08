using UnityEngine;

public class Koopa : MonoBehaviour
{
    public Sprite shellSprite;
    public float shellSpeed = 12f;

    private bool shelled;
    private bool pushed;
    
    private Vector3 initialPosition;
    private Sprite initialSprite;
    private int initialLayer;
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
        initialLayer = gameObject.layer;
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
        gameObject.layer = initialLayer;
        
        shelled = false;
        pushed = false;
        
        GetComponent<Collider2D>().enabled = true;
        
        // Sửa lỗi đứng im: OnBecameVisible không kích hoạt nếu vật thể ĐÃ ở trên màn hình lúc reset
        GetComponent<EntityMovement>().enabled = rend.isVisible;
        
        GetComponent<AnimatedSprite>().enabled = true;
        GetComponent<Rigidbody2D>().isKinematic = true;
        
        if (TryGetComponent(out DeathAnimation death)) death.enabled = false;
        
        gameObject.SetActive(true);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!shelled && collision.gameObject.CompareTag("Player") && collision.gameObject.TryGetComponent(out Player player))
        {
            if (player.starpower) {
                Hit();
            } else if (collision.transform.DotTest(transform, Vector2.down)) {
                EnterShell();
            }  else {
                player.Hit();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (shelled && other.CompareTag("Player") && other.TryGetComponent(out Player player))
        {
            if (!pushed)
            {
                Vector2 direction = new(transform.position.x - other.transform.position.x, 0f);
                PushShell(direction);
            }
            else
            {
                if (player.starpower) {
                    Hit();
                } else {
                    player.Hit();
                }
            }
        }
        else if (!shelled && other.gameObject.layer == LayerMask.NameToLayer("Shell"))
        {
            Hit();
        }
    }

    private void EnterShell()
    {
        shelled = true;

        GetComponent<SpriteRenderer>().sprite = shellSprite;
        GetComponent<AnimatedSprite>().enabled = false;
        GetComponent<EntityMovement>().enabled = false;
    }

    private void PushShell(Vector2 direction)
    {
        pushed = true;

        GetComponent<Rigidbody2D>().isKinematic = false;

        EntityMovement movement = GetComponent<EntityMovement>();
        movement.direction = direction.normalized;
        movement.speed = shellSpeed;
        movement.enabled = true;

        gameObject.layer = LayerMask.NameToLayer("Shell");
    }

    private void Hit()
    {
        GetComponent<AnimatedSprite>().enabled = false;
        GetComponent<DeathAnimation>().enabled = true;
        Invoke(nameof(DisableObject), 3f);
    }

    private void DisableObject()
    {
        gameObject.SetActive(false);
    }

    private void OnBecameInvisible()
    {
        if (pushed) {
            Invoke(nameof(DisableObject), 0.1f);
        }
    }

}
