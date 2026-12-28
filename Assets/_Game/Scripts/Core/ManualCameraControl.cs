using UnityEngine;

public class ManualCameraControl : MonoBehaviour
{
    /// <summary>How far the gameplay camera sees (half the view height, in units). Bigger = farther. Used by every stage.</summary>
    public const float ViewSize = 7.5f;

    [Header("Target Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Vector3 offset = new Vector3(0, 0, -10f);

    [Header("Movement Settings")]
    [SerializeField] private float smoothTime = 0.15f; // Càng nhỏ càng bám sát
    private Vector3 currentVelocity = Vector3.zero;

    [Header("Mouse Look-ahead")]
    [SerializeField] private float mouseInfluence = 0.02f; // Độ lệch theo hướng chuột
    [SerializeField] private Camera mainCam;

    private CameraShakeData currentShake;

    [Header("Shake Settings")]
    private float shakeDuration = 0f;
    private float shakeMagnitude = 0.1f;
    private Vector3 currentShakeOffset;

    public static ManualCameraControl Instance;

    private void Awake()
    {
        Instance = this;
        if (mainCam != null) mainCam.orthographicSize = ViewSize;
    }

    void OnEnable() => PlayerEvents.OnPlayerHit += RequestShake;
    void OnDisable()
    {
        PlayerEvents.OnPlayerHit -= RequestShake;
        StopShake();
    }
    private void LateUpdate()
    {
        if (!GameManager.AllowsGameplay || Time.timeScale <= 0f)
        {
            StopShake();
            return;
        }
        if (playerTransform == null) return;

        // Do not feed last frame's shake back into the follow position.
        Vector3 followPosition = transform.position - currentShakeOffset;

        Vector3 targetPos = playerTransform.position + offset;

        // Mouse Look-ahead
        Vector3 mousePos = mainCam.ScreenToWorldPoint(Input.mousePosition);
        Vector3 directionToMouse = (mousePos - playerTransform.position).normalized;
        float distanceToMouse = Vector2.Distance(playerTransform.position, mousePos);

        // Giới hạn tầm nhìn chuột để camera không bay quá xa
        float clampedDistance = Mathf.Clamp(distanceToMouse, 0f, mouseInfluence);
        //Mathf.Clamp(value, min, max) ==> min <=value <=max

        // Simple controls aim automatically, so the camera stays centred on the player.
        if (!PlayerProfile.SimpleControls) targetPos += directionToMouse * clampedDistance;

        // Shake
        HandleShake();

        // SmoothDamp
        Vector3 finalPos = Vector3.SmoothDamp(followPosition, targetPos, ref currentVelocity, smoothTime);
        transform.position = finalPos + currentShakeOffset;
    }
    public void RequestShake(CameraShakeData data)
    {
        if (data == null || !GameManager.AllowsGameplay || Time.timeScale <= 0f) return;
        currentShake = data;
        shakeDuration = data.duration;
        shakeMagnitude = data.magnitude;
    }

    private void StopShake()
    {
        transform.position -= currentShakeOffset;
        currentShakeOffset = Vector3.zero;
        currentVelocity = Vector3.zero;
        shakeDuration = 0f;
    }

    private void HandleShake()
    {
        if (shakeDuration > 0)
        {
            currentShakeOffset = Random.insideUnitSphere * shakeMagnitude;
            currentShakeOffset.z = 0;
            shakeDuration -= Time.deltaTime;
        }
        else
        {
            currentShakeOffset = Vector3.zero;
        }
    }
}
