using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Ball : MonoBehaviour
{
    // Все шары на столе. Аналог группы в Godot (get_nodes_in_group("balls"))
    public static readonly List<Ball> All = new();

    public float maxSpeed = 30f;
    [Header("Застрявший шар")]
    public float stuckSpeed = 0.2f;
    public float stuckTime = 4f;
    public float unstuckImpulse = 2f;

    [HideInInspector] public bool onPlunger; // выставляет Plunger, на плунжере шар стоит законно

    public Rigidbody Body { get; private set; }
    float stillTimer;

    void Awake() => Body = GetComponent<Rigidbody>();
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void FixedUpdate()
    {
        Vector3 v = Body.linearVelocity;
        if (v.magnitude > maxSpeed) Body.linearVelocity = v.normalized * maxSpeed;

        stillTimer = v.magnitude < stuckSpeed && !onPlunger ? stillTimer + Time.fixedDeltaTime : 0f;
        if (stillTimer > stuckTime)
        {
            stillTimer = 0f;
            Body.AddForce(new Vector3(Random.Range(-1f, 1f), 0f, 1f) * unstuckImpulse, ForceMode.Impulse);
        }
    }
}
