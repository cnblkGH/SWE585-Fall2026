using UnityEngine;

// References:
//   LateUpdate: https://docs.unity3d.com/ScriptReference/MonoBehaviour.LateUpdate.html
public class Billboard : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;

    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (cameraTransform != null) transform.rotation = cameraTransform.rotation;
    }
}
