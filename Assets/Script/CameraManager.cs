using UnityEngine;
using UnityEngine.Serialization;

public class CameraManager : MonoBehaviour
{
    [Header("Cameras")]
    [Tooltip("기본으로 사용할 1인칭 카메라 (CAT 하위 Camera)")]
    [SerializeField] private Camera firstPersonCamera;

    [Tooltip("Tab 키로 전환할 탑뷰 카메라 (CAT 하위 QuarterViewCamera)")]
    [FormerlySerializedAs("quarterViewCamera")]
    [SerializeField] private Camera topViewCamera;

    [Header("Toggle Key")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    [Header("Optional Top-View Override")]
    [Tooltip("체크하면 아래 지정한 로컬 위치/각도로 탑뷰 카메라를 자동 배치합니다.")]
    [SerializeField] private bool overrideTopViewTransform = false;
    [SerializeField] private Vector3 topViewLocalPosition = new Vector3(0f, 8f, -1.5f);
    [SerializeField] private Vector3 topViewLocalEulerAngles = new Vector3(75f, 0f, 0f);

    private AudioListener firstPersonListener;
    private AudioListener topViewListener;
    private bool isTopView = false;

    public bool IsTopView => isTopView;
    public bool IsFirstPerson => !isTopView;

    private void Awake()
    {
        ResolveCameras();

        if (firstPersonCamera != null)
            firstPersonListener = firstPersonCamera.GetComponent<AudioListener>();

        if (topViewCamera != null)
        {
            topViewListener = topViewCamera.GetComponent<AudioListener>();

            if (overrideTopViewTransform)
            {
                topViewCamera.transform.localPosition = topViewLocalPosition;
                topViewCamera.transform.localEulerAngles = topViewLocalEulerAngles;
            }
        }
    }

    private void Start()
    {
        // 게임 시작 시 기본 카메라를 1인칭 시점으로 설정
        SetFirstPersonView();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleCameraView();
        }
    }

    public void ToggleCameraView()
    {
        if (isTopView)
        {
            SetFirstPersonView();
        }
        else
        {
            SetTopView();
        }
    }

    public void SetFirstPersonView()
    {
        isTopView = false;

        if (firstPersonCamera != null) firstPersonCamera.enabled = true;
        if (topViewCamera != null) topViewCamera.enabled = false;

        if (firstPersonListener != null) firstPersonListener.enabled = true;
        if (topViewListener != null) topViewListener.enabled = false;
    }

    public void SetTopView()
    {
        isTopView = true;

        if (firstPersonCamera != null) firstPersonCamera.enabled = false;
        if (topViewCamera != null) topViewCamera.enabled = true;

        if (firstPersonListener != null) firstPersonListener.enabled = false;
        if (topViewListener != null) topViewListener.enabled = true;
    }

    private void ResolveCameras()
    {
        Camera[] childCameras = GetComponentsInChildren<Camera>(true);
        foreach (Camera cam in childCameras)
        {
            string lowerName = cam.gameObject.name.ToLower();
            if (firstPersonCamera == null && (lowerName.Contains("first") || cam.gameObject.name == "Camera"))
            {
                firstPersonCamera = cam;
            }
            else if (topViewCamera == null && (lowerName.Contains("top") || lowerName.Contains("quarter")))
            {
                topViewCamera = cam;
            }
        }
    }
}