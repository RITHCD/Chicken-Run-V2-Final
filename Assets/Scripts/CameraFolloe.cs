using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;                                // drag Player here
    public Vector3 offset = new Vector3(0f, 5f, -8f);       // behind and above the chicken
    public float smooth = 10f;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 wanted = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, wanted, smooth * Time.deltaTime);
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}