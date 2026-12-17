using UnityEngine;

// Кинематическое тело: само катится поперёк стола, проходит сквозь стены.
// Слегка отталкивает шар и исчезает от удара либо когда укатилось за край экрана.
[RequireComponent(typeof(Rigidbody))]
public class Tumbleweed : MonoBehaviour
{
    public float speed = 3f;
    public int points = 500;
    [Min(0f)] public float kickImpulse = 1.2f;
    [Tooltip("Страховка: если перекати-поле так и не попало в кадр, OnBecameInvisible не придёт")]
    public float maxLifetime = 12f;
    [HideInInspector] public Vector3 direction = Vector3.right;

    Rigidbody rb;
    bool hit;

    void Awake() => rb = GetComponent<Rigidbody>();
    void Start() => Destroy(gameObject, maxLifetime);

    void FixedUpdate()
    {
        rb.MovePosition(rb.position + direction * speed * Time.fixedDeltaTime);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, 0f, -direction.x * speed * 120f * Time.fixedDeltaTime));
    }

    // Рендерер ушёл из кадра всех камер (аналог VisibleOnScreenNotifier3D.screen_exited в Godot).
    // В редакторе считается и окно Scene: пока объект виден там, он не исчезнет.
    void OnBecameInvisible() => Destroy(gameObject);

    void OnCollisionEnter(Collision collision)
    {
        if (hit || !collision.gameObject.TryGetComponent(out Ball ball)) return;

        hit = true;
        // Сфера отталкивает шар от своего центра вдоль стола.
        var rebound = ball.Body.position - rb.position;
        rebound.y = 0f;
        ball.Body.AddForce(rebound.normalized * kickImpulse, ForceMode.Impulse);
        GameManager.Instance.AddScore(points);
        Destroy(gameObject);
    }
}
