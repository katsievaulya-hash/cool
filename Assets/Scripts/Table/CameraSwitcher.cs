using UnityEngine;

// C — переключить камеру: «у автомата» (взгляд игрока, стоящего перед столом)
// и «внутри автомата» (летит за шаром, будто ты сам внутри пинбола).
public class CameraSwitcher : MonoBehaviour
{
    public GameObject machineCamera;   // «у автомата», включена при старте
    public GameObject insideCamera;    // «внутри автомата»
    public Vector3 followOffset = new(0f, 3f, -5f);
    [Tooltip("Насколько быстро камера догоняет шар")]
    public float followSharpness = 5f;

    void Start() => Show(false);

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C)) Show(!insideCamera.activeSelf);
    }

    void Show(bool inside)
    {
        machineCamera.SetActive(!inside);
        insideCamera.SetActive(inside);
    }

    // LateUpdate идёт после всех Update и после физики кадра: камера ставится за шаром,
    // который уже сдвинулся (в Godot так делают, двигая камеру последней в _process)
    void LateUpdate()
    {
        if (!insideCamera.activeSelf || Ball.All.Count == 0) return;
        Vector3 ball = Ball.All[0].transform.position;
        Transform cam = insideCamera.transform;
        cam.position = Vector3.Lerp(cam.position, ball + followOffset, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
        cam.LookAt(ball + Vector3.forward * 2f); // смотрим чуть дальше шара, вверх по столу
    }
}
