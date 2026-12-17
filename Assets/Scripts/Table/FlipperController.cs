using UnityEngine;

// Флиппер на HingeJoint (аналог HingeJoint3D в Godot): сустав держит лопатку на оси,
// пружина сустава (spring) тянет её к целевому углу. Клавиша нажата — цель = limits.max (взмах),
// отпущена — limits.min (покой). Углы взмаха настраиваются в инспекторе, в Limits у HingeJoint.
[RequireComponent(typeof(HingeJoint))]
public class FlipperController : MonoBehaviour
{
    public KeyCode[] keys = { KeyCode.A, KeyCode.LeftArrow, KeyCode.LeftShift };
    [Tooltip("Предел угловой скорости, рад/с. По умолчанию Unity режет его до 7, и флиппер бьёт вяло")]
    public float maxAngularSpeed = 24f;

    HingeJoint hinge;

    void Awake()
    {
        hinge = GetComponent<HingeJoint>();
        var rb = GetComponent<Rigidbody>();
        rb.maxAngularVelocity = maxAngularSpeed;
        rb.solverIterations = 30; // жёсткая пружина и удары шара: без лишних итераций сустав пробивает лимит
    }

    void Update()
    {
        bool pressed = IsPressed() && GameManager.Instance.State == GameState.Playing;
        var spring = hinge.spring; // JointSpring — структура: копируем, меняем, записываем обратно
        spring.targetPosition = pressed ? hinge.limits.max : hinge.limits.min;
        hinge.spring = spring;
    }

    bool IsPressed()
    {
        foreach (var key in keys)
            if (Input.GetKey(key)) return true;
        return false;
    }
}
