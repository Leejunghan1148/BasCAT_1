using UnityEngine;
using System.Collections;

namespace ProjectName.Controllers
{
    public class SimpleBirdFlight : MonoBehaviour
    {
        // 💡 상태 추가됨: Hesitating (눈치 보기)
        public enum BirdState { Roaming, Hesitating, Swooping, Escaping }
        public BirdState currentState = BirdState.Roaming;

        [Header("Flight Settings")]
        [SerializeField] private float flySpeed = 5.0f;
        [SerializeField] private float swoopSpeed = 3.0f;
        [SerializeField] private float escapeSpeed = 4.0f;
        [SerializeField] private float verticalSpeed = 1.5f;
        [SerializeField] private float rotationSpeed = 1.0f;
        [SerializeField] private float flyRadius = 15.0f;

        [Header("Steal & Fear Settings")]
        [SerializeField] private Transform beakPosition;
        [SerializeField] private float grabDistance = 1.5f;
        [SerializeField] private float destroyItemTime = 30.0f;

        // 💡 고양이를 두려워하는 시스템을 위한 변수들
        [Tooltip("고양이(Player) 오브젝트를 넣어주세요")]
        [SerializeField] private Transform playerTransform;
        [Tooltip("고양이가 생선으로부터 이 거리 안에 있으면 훔치지 못하고 눈치만 봅니다")]
        [SerializeField] private float safeDistance = 6.0f;

        [Header("Animation Settings")]
        [SerializeField] private string flyAnimationName = "fly";

        private Animator animator;
        private Vector3 centerPoint;
        private Vector3 originalCenterPoint; // 원래 날던 하늘 위치를 기억하기 위함
        private Vector3 targetPosition;
        private float targetYAltitude;

        private Transform targetItem;

        private void Start()
        {
            animator = GetComponent<Animator>();
            if (animator != null) animator.Play(flyAnimationName);

            originalCenterPoint = transform.position;
            centerPoint = originalCenterPoint;
            targetYAltitude = transform.position.y;
            SetNewTarget();
        }

        private void Update()
        {
            Vector3 currentPos = transform.position;
            currentPos.y = Mathf.MoveTowards(currentPos.y, targetYAltitude, verticalSpeed * Time.deltaTime);
            transform.position = currentPos;

            float currentFlySpeed = flySpeed;
            if (currentState == BirdState.Swooping) currentFlySpeed = swoopSpeed;
            else if (currentState == BirdState.Escaping) currentFlySpeed = escapeSpeed;

            transform.position += transform.forward * currentFlySpeed * Time.deltaTime;

            Vector3 direction = targetPosition - transform.position;
            direction.y = 0;

            if (direction != Vector3.zero)
            {
                Quaternion toRotation = Quaternion.LookRotation(direction);
                float currentRotSpeed = (currentState == BirdState.Swooping) ? rotationSpeed * 3f : rotationSpeed;
                transform.rotation = Quaternion.Slerp(transform.rotation, toRotation, currentRotSpeed * Time.deltaTime);
            }

            // 배회 중이거나, 눈치 보거나, 도망 중일 때는 둥글게 비행
            if (currentState == BirdState.Roaming || currentState == BirdState.Escaping || currentState == BirdState.Hesitating)
            {
                float distanceToTarget = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(targetPosition.x, targetPosition.z));
                if (distanceToTarget < 3.0f) SetNewTarget();
            }

            // 💡 상태별 정밀 행동 제어
            if (currentState == BirdState.Hesitating)
            {
                if (targetItem != null)
                {
                    // 비행 중심점을 바구니(생선) 위쪽 하늘로 옮겨서 그 주위를 맴돌게 함
                    centerPoint = new Vector3(targetItem.position.x, originalCenterPoint.y, targetItem.position.z);
                    targetYAltitude = originalCenterPoint.y;

                    // 고양이와 생선의 거리를 체크
                    if (playerTransform != null)
                    {
                        float distToPlayer = Vector3.Distance(playerTransform.position, targetItem.position);
                        if (distToPlayer > safeDistance) // 고양이가 바구니에서 멀어졌다!
                        {
                            currentState = BirdState.Swooping; // 하강 시작
                        }
                    }
                    else currentState = BirdState.Swooping;
                }
                else ReturnToRoaming();
            }
            else if (currentState == BirdState.Swooping)
            {
                if (targetItem != null)
                {
                    // 💡 하강하다가도 고양이가 훅 다가오면 다시 위로 도망가서 눈치 봄!
                    if (playerTransform != null && Vector3.Distance(playerTransform.position, targetItem.position) <= safeDistance)
                    {
                        currentState = BirdState.Hesitating;
                    }
                    else
                    {
                        targetPosition = targetItem.position;
                        targetYAltitude = targetItem.position.y;
                        if (Vector3.Distance(transform.position, targetItem.position) < grabDistance) GrabItem();
                    }
                }
                else ReturnToRoaming();
            }
        }

        private void SetNewTarget()
        {
            Vector2 randomCircle = Random.insideUnitCircle * flyRadius;
            targetPosition = new Vector3(centerPoint.x + randomCircle.x, targetYAltitude, centerPoint.z + randomCircle.y);
        }

        public void StealItem(Transform itemToSteal)
        {
            if (currentState != BirdState.Roaming) return;

            targetItem = itemToSteal;
            currentState = BirdState.Hesitating; // 💡 곧바로 훔치지 않고 우선 눈치부터 봄
        }

        private void GrabItem()
        {
            if (targetItem != null)
            {
                targetItem.SetParent(beakPosition != null ? beakPosition : transform);
                targetItem.localPosition = Vector3.zero;

                Rigidbody rb = targetItem.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;

                Collider col = targetItem.GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }

            targetYAltitude = originalCenterPoint.y;
            SetNewTarget();
            currentState = BirdState.Escaping;

            StartCoroutine(DestroyItemRoutine());
        }

        private IEnumerator DestroyItemRoutine()
        {
            yield return new WaitForSeconds(destroyItemTime);

            if (targetItem != null)
            {
                Destroy(targetItem.gameObject);
                targetItem = null;
            }
            ReturnToRoaming();
        }

        // 평소 하늘을 맴도는 상태로 리셋하는 공통 함수
        private void ReturnToRoaming()
        {
            currentState = BirdState.Roaming;
            centerPoint = originalCenterPoint;
            targetYAltitude = originalCenterPoint.y;
        }
    }
}