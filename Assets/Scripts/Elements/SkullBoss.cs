using System.Collections;
using UnityEngine;

// Череп-шериф. Пасть — триггер, закрытый «челюстью». Открытая пасть ловит шар → мультибол и множитель.
public class SkullBoss : MonoBehaviour
{
    public GameObject jaw;           // твёрдая заглушка перед триггером
    public Transform visualJaw;     // шарнир нижней челюсти в модели
    public Transform ejectPoint;
    public BallSpawner spawner;
    public int extraBalls = 2;
    public int multiplier = 2;
    public float multiballTime = 30f;
    public float ejectSpeed = 10f;

    bool open;
    Quaternion closedJawRotation;

    void Awake()
    {
        if (visualJaw != null)
            closedJawRotation = visualJaw.localRotation;
    }

    void LateUpdate()
    {
        if (visualJaw == null) return;
        var target = open ? Quaternion.AngleAxis(-28f, Vector3.right) * closedJawRotation : closedJawRotation;
        visualJaw.localRotation = Quaternion.RotateTowards(visualJaw.localRotation, target, 155f * Time.deltaTime);
    }

    public void OpenMouth()
    {
        open = true;
        jaw.SetActive(false);
        GameManager.Instance.ShowMessage("Пасть Черепа открыта!");
    }

    void OnTriggerEnter(Collider other)
    {
        if (!open || !other.TryGetComponent(out Ball ball)) return;
        open = false;
        jaw.SetActive(true);

        // Выплёвываем пойманный шар и добавляем ещё
        ball.Body.position = ejectPoint.position;
        ball.Body.linearVelocity = Vector3.back * ejectSpeed;
        spawner.SpawnMultiball(ejectPoint.position + Vector3.back, extraBalls);

        StopAllCoroutines();
        StartCoroutine(MultiplierTimer());
    }

    IEnumerator MultiplierTimer()
    {
        GameManager.Instance.Multiplier = multiplier;
        GameManager.Instance.ShowMessage($"МУЛЬТИБОЛ! Очки x{multiplier}", 3f);
        yield return new WaitForSeconds(multiballTime);
        GameManager.Instance.Multiplier = 1;
    }
}
