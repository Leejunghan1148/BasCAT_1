using System.Collections;
using UnityEngine;

namespace ProjectName.Controllers
{
    public class PlayerPawAttack : MonoBehaviour
    {
        [Header("Attack Settings")]
        [SerializeField] private float attackRange = 2.5f;
        [SerializeField] private float attackRadius = 0.5f;
        [SerializeField] private float knockbackForce = 10f;
        [SerializeField] private float attackCooldown = 0.4f;
        [SerializeField] private LayerMask hitLayer;

        [Header("References")]
        [SerializeField] private Transform pawModel;
        [SerializeField] private Camera playerCamera;

        private Vector3 originalPos;
        private Quaternion originalRot;
        private bool isAttacking = false;

        private void Start()
        {
            if (pawModel != null)
            {
                originalPos = pawModel.localPosition;
                originalRot = pawModel.localRotation;
                pawModel.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogError("⚠️ 주의: 인스펙터에 Paw Model이 연결되지 않았습니다!");
            }
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(1) && !isAttacking)
            {
                if (pawModel != null)
                {
                    Debug.Log("🐾 우클릭 입력 감지됨! 할퀴기 공격 시작");
                    StartCoroutine(PawSwipeRoutine());
                    PerformHitDetection();
                }
                else
                {
                    Debug.LogWarning("🐾 우클릭은 눌렸으나, Paw Model이 할당되지 않아 휘두를 수 없습니다.");
                }
            }
        }

        private IEnumerator PawSwipeRoutine()
        {
            isAttacking = true;
            pawModel.gameObject.SetActive(true);
            Debug.Log("🐾 앞발 모델 활성화 (보여야 함) - 스와이프 진행 중...");

            float duration = 0.1f;
            float elapsed = 0f;

            Vector3 targetPos = originalPos + new Vector3(-0.6f, 0.4f, 0.5f);
            Quaternion targetRot = originalRot * Quaternion.Euler(0, 0, 45f);

            while (elapsed < duration)
            {
                pawModel.localPosition = Vector3.Lerp(originalPos, targetPos, elapsed / duration);
                pawModel.localRotation = Quaternion.Lerp(originalRot, targetRot, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }

            elapsed = 0f;
            duration = 0.2f;
            while (elapsed < duration)
            {
                pawModel.localPosition = Vector3.Lerp(targetPos, originalPos, elapsed / duration);
                pawModel.localRotation = Quaternion.Lerp(targetRot, originalRot, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }

            pawModel.localPosition = originalPos;
            pawModel.localRotation = originalRot;
            pawModel.gameObject.SetActive(false);

            Debug.Log("🐾 스와이프 완료! 앞발 모델 비활성화");

            yield return new WaitForSeconds(attackCooldown);
            isAttacking = false;
        }
        private void PerformHitDetection()
        {
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

            if (Physics.SphereCast(ray, attackRadius, out RaycastHit hit, attackRange, hitLayer))
            {
                Debug.Log($"💥 타격 성공! 맞은 오브젝트: {hit.collider.gameObject.name}");

                // 💡 넉백(튕겨냄) 적용 여부를 결정하는 스위치
                bool applyKnockback = true;

                // 1. 쥐(Rat) 타격
                ProjectName.AI.RatAI rat = hit.collider.GetComponent<ProjectName.AI.RatAI>();
                if (rat != null)
                {
                    rat.TakeHit(playerCamera.transform.position);
                }

                // 2. 참새(Bird) 타격
                ProjectName.AI.BirdFlight bird = hit.collider.GetComponent<ProjectName.AI.BirdFlight>();
                if (bird != null)
                {
                    bird.TakeHit(playerCamera.transform.position);
                    applyKnockback = false; // 💡 참새는 제자리에서 수직으로 떨어져야 하므로 넉백 취소!
                }

                // 3. 물리 넉백 처리 (참새가 아닐 때만 작동)
                if (applyKnockback)
                {
                    Rigidbody hitRb = hit.collider.GetComponent<Rigidbody>();
                    if (hitRb != null && !hitRb.isKinematic)
                    {
                        Vector3 pushDir = ray.direction;
                        pushDir.y = 0.5f;
                        hitRb.AddForce(pushDir.normalized * knockbackForce, ForceMode.Impulse);
                    }
                }
            }
        }
    }
}