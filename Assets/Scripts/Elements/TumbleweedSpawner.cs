using UnityEngine;

// Каждые interval секунд выкатывает перекати-поле с левого или правого края стола
public class TumbleweedSpawner : MonoBehaviour
{
    public Tumbleweed prefab;
    public float interval = 4f;
    public float sideX = 6.5f;
    public float minZ = -3f;
    public float maxZ = 1.5f;

    void Start() => InvokeRepeating(nameof(Spawn), interval, interval);

    void Spawn()
    {
        bool fromLeft = Random.value < 0.5f;
        var pos = new Vector3(fromLeft ? -sideX : sideX, prefab.transform.position.y, Random.Range(minZ, maxZ));
        Tumbleweed tw = Instantiate(prefab, pos, Quaternion.identity);
        tw.direction = fromLeft ? Vector3.right : Vector3.left;
    }
}
