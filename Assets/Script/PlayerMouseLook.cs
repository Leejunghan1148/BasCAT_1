using UnityEngine;
namespace ProjectName.Controllers
{
    public class PlayerMouseLook : MonoBehaviour
    {
        [Header("Look Settings")]
        [Tooltip("마우스 감도")]
        public float mouseSensitivity = 3f;

        [Tooltip("시점이 부드럽게 따라오는 정도 (낮을수록 미끄러짐)")]
        public float smoothTime = 15f;

        [Header("References")]
        [Tooltip("고양이 최상위 부모 객체 (Player)")]
        public Transform playerBody;

        private float targetXRotation = 0f;
        private float targetYRotation = 0f;

        private float currentXRotation = 0f;
        private float currentYRotation = 0f;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (playerBody != null)
            {
                targetYRotation = playerBody.eulerAngles.y;
                currentYRotation = targetYRotation;
            }
        }

        private void LateUpdate()
        {
            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;

            targetXRotation -= mouseY;
            targetYRotation += mouseX;

            targetXRotation = Mathf.Clamp(targetXRotation, -80f, 80f);

            currentXRotation = Mathf.Lerp(currentXRotation, targetXRotation, smoothTime * Time.deltaTime);
            currentYRotation = Mathf.Lerp(currentYRotation, targetYRotation, smoothTime * Time.deltaTime);

            transform.localRotation = Quaternion.Euler(currentXRotation, 0f, 0f);

            if (playerBody != null)
            {
                playerBody.rotation = Quaternion.Euler(0f, currentYRotation, 0f);
            }
        }

        // 💡 튕겨 나갈 때 Y축(좌우) 시점을 회전시켜 주는 함수 (새로 추가됨!)
        public void AddYRotation(float amount)
        {
            targetYRotation += amount;
        }
    }
}