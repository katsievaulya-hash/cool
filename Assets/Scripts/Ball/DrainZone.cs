using UnityEngine;

// Сток под флипперами (коллайдер с Is Trigger). Аналог Area3D + body_entered в Godot
public class DrainZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out Ball ball)) return;
        ball.gameObject.SetActive(false); // сразу убирает шар из Ball.All (Destroy сработает только в конце кадра)
        Destroy(ball.gameObject);
        var audio = AudioManager.Instance;
        audio.PlayOneShot(audio.drain);
        GameManager.Instance.OnBallDrained();
    }
}
