using UnityEngine;

// Стоит в шахте плунжера: новый шар появляется здесь
public class BallSpawner : MonoBehaviour
{
    public Ball ballPrefab;
    public float multiballSpeed = 10f;

    public void SpawnBall() => Instantiate(ballPrefab, transform.position, Quaternion.identity);

    // Дополнительные шары мультибола вылетают из указанной точки вниз по столу
    public void SpawnMultiball(Vector3 position, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = Vector3.right * (i - (count - 1) / 2f) * 0.8f;
            Ball ball = Instantiate(ballPrefab, position + offset, Quaternion.identity);
            ball.Body.linearVelocity = new Vector3(Random.Range(-0.5f, 0.5f), 0f, -1f).normalized * multiballSpeed;
        }
    }
}
