using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Canvas))]
public class DynamicXRCanvasScaler : MonoBehaviour
{
    public enum FollowMode
    {
        FollowExactly,   // position exactly in front of HMD each frame
        SmoothFollow,    // lerp/slerp for smoother motion
        ParentToCamera   // parent to camera (instant lock)
    }

    [Header("References")]
    [Tooltip("Assign the Main Camera from XR Origin -> Camera Offset -> Main Camera")]
    public Transform playerCamera;

    [Header("Behavior")]
    [Tooltip("Distance in meters in front of the HMD")]
    public float distance = 1.5f;

    [Tooltip("How the canvas follows the HMD")]
    public FollowMode followMode = FollowMode.FollowExactly;

    [Tooltip("When true the script will call transform.SetParent(null) at Start to remove any parent that could freeze the canvas.")]
    public bool detachFromParent = true;

    [Tooltip("Smoothing speed used when FollowMode = SmoothFollow")]
    public float smoothSpeed = 20f;

    [Tooltip("Lock canvas to stay upright (only rotate on Y axis). Prevents distortion when looking up/down.")]
    public bool lockToHorizon = true;

    [Header("RectTransform / Scaling")]
    [Tooltip("If your canvas appears huge or tiny, adjust this. Typical VR values: 0.001 - 0.005")]
    public Vector3 vrRectScale = new Vector3(0.002f, 0.002f, 0.002f);

    [Header("Movement Smoothing")]
    [Tooltip("Smooth out jitter when player is moving. Higher = smoother but slightly more lag.")]
    public float positionSmoothing = 10f;

    [Header("Safety & Debug")]
    [Tooltip("If true, prints debugging info and warnings.")]
    public bool debugLogs = false;

    private Canvas _canvas;
    private RectTransform _rt;
    private Camera _camComponent;
    private Vector3 _targetPosition;
    private Quaternion _targetRotation;
    private Vector3 _smoothedCameraPosition;
    private Quaternion _smoothedCameraRotation;

    void Awake()
    {
        _canvas = GetComponent<Canvas>();
        _rt = GetComponent<RectTransform>();

        if (_canvas.renderMode != RenderMode.WorldSpace)
        {
            if (debugLogs) Debug.Log("[DynamicXRCanvasScaler] Forcing Canvas.renderMode = WorldSpace");
            _canvas.renderMode = RenderMode.WorldSpace;
        }

        if (playerCamera == null)
        {
            Camera m = Camera.main;
            if (m != null)
            {
                playerCamera = m.transform;
                _camComponent = m;
                if (debugLogs) Debug.Log("[DynamicXRCanvasScaler] playerCamera auto-assigned to Camera.main");
            }
            else
            {
                Debug.LogError("[DynamicXRCanvasScaler] No playerCamera assigned and Camera.main is null. Assign the Main Camera from XR Origin.");
            }
        }
        else
        {
            _camComponent = playerCamera.GetComponent<Camera>();
        }

        if (_camComponent != null)
            _canvas.worldCamera = _camComponent;

        if (detachFromParent && transform.parent != null)
        {
            if (debugLogs) Debug.Log($"[DynamicXRCanvasScaler] Detaching canvas from parent '{transform.parent.name}'");
            transform.SetParent(null, true);
        }

        if (_rt != null && Mathf.Approximately(_rt.localScale.x, 1f))
        {
            _rt.localScale = vrRectScale;
            if (debugLogs) Debug.Log($"[DynamicXRCanvasScaler] RectTransform scale set to {vrRectScale}");
        }

        if (GetComponent<Rigidbody>() != null || GetComponent<Rigidbody2D>() != null)
            Debug.LogWarning("[DynamicXRCanvasScaler] Rigidbody found on Canvas object — physics may override transform. Remove Rigidbody if present.");

        // Initialize smoothed values
        if (playerCamera != null)
        {
            _smoothedCameraPosition = playerCamera.position;
            _smoothedCameraRotation = playerCamera.rotation;
        }
    }

    void OnEnable()
    {
        Camera.onPreRender += UpdateCanvasPosition;
    }

    void OnDisable()
    {
        Camera.onPreRender -= UpdateCanvasPosition;
    }

    private void UpdateCanvasPosition(Camera cam)
    {
        // Only update when rendering the player camera
        if (cam != _camComponent)
            return;

        if (playerCamera == null)
            return;

        // Smooth camera position to reduce jitter during player movement
        float smoothFactor = Time.deltaTime * positionSmoothing;
        _smoothedCameraPosition = Vector3.Lerp(_smoothedCameraPosition, playerCamera.position, smoothFactor);
        _smoothedCameraRotation = Quaternion.Slerp(_smoothedCameraRotation, playerCamera.rotation, smoothFactor);

        // Use smoothed camera transform
        Vector3 smoothedForward = _smoothedCameraRotation * Vector3.forward;
        _targetPosition = _smoothedCameraPosition + smoothedForward * distance;

            if (lockToHorizon)
            {
                Vector3 toCamera = playerCamera.position - _targetPosition;
                toCamera.y = 0f;
                
            if (toCamera.sqrMagnitude > 0.0001f)
            {
                _targetRotation = Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
            }
            else
            {
                Vector3 flatForward = playerCamera.forward;
                flatForward.y = 0f;
                if (flatForward.sqrMagnitude > 0.0001f)
                {
                    _targetRotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
                }
            }
        }
        else
        {
            Vector3 toCamera = (playerCamera.position - _targetPosition).normalized;
            _targetRotation = Quaternion.LookRotation(-toCamera, Vector3.up);
        }

        switch (followMode)
        {
            case FollowMode.ParentToCamera:
            case FollowMode.FollowExactly:
                transform.position = _targetPosition;
                transform.rotation = _targetRotation;
                break;

            case FollowMode.SmoothFollow:
                float delta = Time.unscaledDeltaTime * smoothSpeed;
                transform.position = Vector3.Lerp(transform.position, _targetPosition, delta);
                transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, delta);
                break;
        }

        if (debugLogs)
            Debug.Log($"[XR Canvas] Camera: {playerCamera.position:F2} Smoothed: {_smoothedCameraPosition:F2} Canvas: {transform.position:F2}");
    }
}