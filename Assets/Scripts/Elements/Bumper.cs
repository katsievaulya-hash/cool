using System.Collections;
using UnityEngine;

// Бампер-кактус и слингшот: отталкивает шар, даёт очки, вспыхивает
public class Bumper : MonoBehaviour
{
    public int points = 100;
    public float kickImpulse = 4.6f;
    public Color flashColor = Color.white;
    public float flashTime = 0.1f;

    Renderer rend;
    Color baseColor;

    void Awake()
    {
        rend = GetComponentInChildren<Renderer>();
        baseColor = rend.material.color;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.TryGetComponent(out Ball ball)) return;

        // От точки касания к центру шара = «наружу» от поверхности бампера (работает и для круга, и для бруска)
        Vector3 dir = ball.Body.position - collision.GetContact(0).point;
        dir.y = 0f;
        ball.Body.AddForce(dir.normalized * kickImpulse, ForceMode.Impulse);

        GameManager.Instance.AddScore(points);
        var audio = AudioManager.Instance;
        audio.PlayOneShot(audio.bumper);
        StopAllCoroutines();
        StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        rend.material.color = flashColor;
        yield return new WaitForSeconds(flashTime);
        rend.material.color = baseColor;
    }
}
