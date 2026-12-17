using UnityEngine;

// Надгробие RIP: от удара «падает» (выключается), TargetBank потом поднимает его обратно
public class DropTarget : MonoBehaviour
{
    public int points = 250;

    TargetBank bank;

    public bool IsDown => !gameObject.activeSelf;

    void Awake() => bank = GetComponentInParent<TargetBank>();

    void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.TryGetComponent(out Ball _)) return;
        gameObject.SetActive(false);
        GameManager.Instance.AddScore(points);
        bank.OnTargetHit();
    }

    public void ResetTarget() => gameObject.SetActive(true);
}
