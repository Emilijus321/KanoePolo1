using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;                 
    public float smoothTime = 0.25f;         

    [Header("Ribos (vandens kraðtai)")]
    public Vector2 minBounds = new Vector2(-20.5f, -14.5f);
    public Vector2 maxBounds = new Vector2(20.5f, 14.5f);

    Camera cam;
    Vector3 velocity;                       

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        goal.x = ClampAxis(goal.x, minBounds.x, maxBounds.x, halfW);
        goal.y = ClampAxis(goal.y, minBounds.y, maxBounds.y, halfH);

        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }

    float ClampAxis(float value, float min, float max, float halfView)
    {
        if (max - min <= halfView * 2f)
            return (min + max) / 2f;
        return Mathf.Clamp(value, min + halfView, max - halfView);
    }
}