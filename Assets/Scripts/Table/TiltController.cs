using UnityEngine;

// Q/E — толкнуть стол. 3 толчка можно, 4-й — TILT (флипперы отключаются до потери шара)
public class TiltController : MonoBehaviour
{
    public float nudgeImpulse = 3f;
    public int allowedNudges = 3;

    int nudges;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm.State != GameState.Playing) return; // в паузе, при TILT и после конца игры толкать нельзя

        if (Input.GetKeyDown(KeyCode.Q)) Nudge(Vector3.left);
        if (Input.GetKeyDown(KeyCode.E)) Nudge(Vector3.right);
    }

    void Nudge(Vector3 side)
    {
        foreach (var ball in Ball.All)
            ball.Body.AddForce((side + Vector3.forward * 0.5f) * nudgeImpulse, ForceMode.Impulse);

        nudges++;
        if (nudges > allowedNudges) GameManager.Instance.SetState(GameState.Tilt);
        else GameManager.Instance.ShowMessage($"Осторожно! Толчок {nudges}/{allowedNudges}");
    }

    public void ResetNudges() => nudges = 0;
}
