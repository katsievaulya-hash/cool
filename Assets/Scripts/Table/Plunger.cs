using System.Collections.Generic;
using UnityEngine;

// Висит на триггер-зоне над упором плунжера. Держим пробел — копим заряд, отпускаем — удар по шару.
public class Plunger : MonoBehaviour
{
    public float maxImpulse = 29f;
    public float chargeTime = 0.8f;
    public Transform rod;            // визуальный шток, отъезжает назад при заряде
    public float rodPullDistance = 0.8f;

    readonly List<Ball> balls = new();
    float charge;
    Vector3 rodStart;

    void Start() => rodStart = rod.localPosition;

    void Update()
    {
        if (Input.GetKey(KeyCode.Space))
            charge = Mathf.Clamp(charge + Time.deltaTime / chargeTime, 0f, 1f);
        else if (charge > 0f)
        {
            Launch();
            charge = 0f;
        }
        rod.localPosition = rodStart + Vector3.back * charge * rodPullDistance;
    }

    void Launch()
    {
        var audio = AudioManager.Instance;
        audio.PlayOneShot(audio.launch);
        foreach (var ball in balls)
            if (ball) ball.Body.AddForce(Vector3.forward * maxImpulse * charge, ForceMode.Impulse);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out Ball ball)) return;
        balls.Add(ball);
        ball.onPlunger = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.TryGetComponent(out Ball ball)) return;
        balls.Remove(ball);
        ball.onPlunger = false;
    }
}
