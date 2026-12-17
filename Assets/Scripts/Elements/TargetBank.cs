using UnityEngine;

// Родитель группы надгробий. Все сбиты → бонус, открыть пасть Черепа, поднять надгробия
public class TargetBank : MonoBehaviour
{
    public int bonus = 2000;
    public float resetDelay = 1f;
    public SkullBoss skull;

    DropTarget[] targets;

    void Awake() => targets = GetComponentsInChildren<DropTarget>();

    public void OnTargetHit()
    {
        if (!AllDown()) return;
        GameManager.Instance.AddScore(bonus);
        skull.OpenMouth();
        Invoke(nameof(ResetTargets), resetDelay);
    }

    bool AllDown()
    {
        foreach (var t in targets)
            if (!t.IsDown) return false;
        return true;
    }

    void ResetTargets()
    {
        foreach (var t in targets) t.ResetTarget();
    }
}
