using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using ProjectName.Interactables;

namespace ProjectName.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class ShopkeeperAI : MonoBehaviour
    {
        [Header("Target References")]
        [Tooltip("고양이(CAT) 오브젝트 (비워두면 활성화된 'Player' 태그로 자동 검색)")]
        [SerializeField] private Transform catTransform;
        [Tooltip("고양이의 입(Mouth / BitePoint) 오브젝트 (비워두면 자동 검색)")]
        [SerializeField] private Transform catMouthTransform;

        [Header("Stolen Item Detection")]
        [Tooltip("체크하면 아래 Fish Tag가 붙은 생선만 반응, 해제하면 바구니를 제외한 모든 훔친 음식에 반응")]
        [SerializeField] private bool onlyTargetFishTag = false;
        [SerializeField] private string fishTag = "Fish";

        [Header("Detection & Chase Settings")]
        [Tooltip("생선을 문 고양이를 감지해 추격을 시작하는 거리")]
        [SerializeField] private float detectRange = 12.0f;
        [Tooltip("고양이가 이 거리보다 멀리 도망치면 추격 포기 후 복귀")]
        [SerializeField] private float giveUpRange = 18.0f;
        [Tooltip("추격할 때의 이동 속도")]
        [SerializeField] private float chaseSpeed = 5.0f;
        [Tooltip("가게 자리로 돌아갈 때의 걷기 속도")]
        [SerializeField] private float returnSpeed = 2.5f;

        [Header("Rotation Settings")]
        [Tooltip("생선을 문 순간 지연 없이 즉시 플레이어 방향으로 몸을 돌릴지 여부")]
        [SerializeField] private bool instantTurnOnDetect = true;
        [Tooltip("다가오는 동안 플레이어를 향해 회전하는 속도")]
        [SerializeField] private float chaseTurnSpeed = 25.0f;

        [Header("Catch Settings")]
        [Tooltip("고양이를 잡으려 손을 뻗는 거리")]
        [SerializeField] private float catchRange = 1.6f;
        [Tooltip("잡기 시도 후 잠시 멈칫하는 시간")]
        [SerializeField] private float catchCooldown = 1.2f;

        private NavMeshAgent agent;
        private Animator animator;

        private Vector3 homePosition;
        private Quaternion homeRotation;

        private bool isChasing = false;
        private bool isCatching = false;
        private bool hasSpeedParam = false;
        private bool hasCatchParam = false;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int CatchHash = Animator.StringToHash("Catch");

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        private void Start()
        {
            homePosition = transform.position;
            homeRotation = transform.rotation;

            CacheAnimatorParameters();
            ResolvePlayerReferences();
        }

        private void ResolvePlayerReferences()
        {
            // 비활성화된 원본 CAT 대신 현재 활성화된 플레이어(CAT (1) 등) 연결
            if (catTransform == null || !catTransform.gameObject.activeInHierarchy)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj == null) playerObj = GameObject.Find("CAT (1)");
                if (playerObj == null) playerObj = GameObject.Find("CAT");

                if (playerObj != null)
                {
                    catTransform = playerObj.transform;
                    catMouthTransform = null;
                }
            }

            // 활성화된 Mouth / BitePoint / mouthPosition 자동 검색
            if (catTransform != null && (catMouthTransform == null || !catMouthTransform.gameObject.activeInHierarchy))
            {
                Transform[] children = catTransform.GetComponentsInChildren<Transform>(false);
                foreach (Transform t in children)
                {
                    string lowerName = t.name.ToLower();
                    if (lowerName.Contains("mouth") || lowerName.Contains("bitepoint"))
                    {
                        catMouthTransform = t;
                        break;
                    }
                }
            }
        }

        private void CacheAnimatorParameters()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.nameHash == SpeedHash && param.type == AnimatorControllerParameterType.Float)
                {
                    hasSpeedParam = true;
                }
                else if (param.nameHash == CatchHash && param.type == AnimatorControllerParameterType.Trigger)
                {
                    hasCatchParam = true;
                }
            }
        }

        private void Update()
        {
            if (catTransform == null || !catTransform.gameObject.activeInHierarchy)
            {
                ResolvePlayerReferences();
                if (catTransform == null) return;
            }

            if (!agent.isOnNavMesh) return;

            if (isCatching)
            {
                LookAtPlayer(false);
                UpdateAnimation();
                return;
            }

            float distanceToCat = Vector3.Distance(transform.position, catTransform.position);
            BiteableObject stolenItem = GetHeldStolenItem();
            bool hasStolenItem = (stolenItem != null);

            // 1. 추격 시작 / 유지 조건 확인
            if (!isChasing)
            {
                if (hasStolenItem && distanceToCat <= detectRange)
                {
                    isChasing = true;
                    agent.isStopped = false;
                    agent.updateRotation = false;

                    if (instantTurnOnDetect)
                    {
                        LookAtPlayer(true); // 발견 즉시 플레이어 방향으로 회전
                    }
                    Debug.Log("생선가게 주인이 플레이어를 발견하고 추격합니다!");
                }
            }
            else
            {
                if (!hasStolenItem || distanceToCat > giveUpRange)
                {
                    isChasing = false;
                    agent.updateRotation = true;
                }
            }

            // 2. 상태별 행동 실행
            if (isChasing)
            {
                ChaseAndCatch(distanceToCat, stolenItem);
            }
            else
            {
                ReturnToShop();
            }

            UpdateAnimation();
        }

        private void ChaseAndCatch(float distanceToCat, BiteableObject stolenItem)
        {
            agent.isStopped = false;
            agent.updateRotation = false;
            agent.speed = chaseSpeed;
            agent.SetDestination(catTransform.position);

            // 다가오는 동안 계속 플레이어 정면을 주시
            LookAtPlayer(false);

            if (distanceToCat <= catchRange)
            {
                StartCoroutine(TryCatchRoutine(stolenItem));
            }
        }

        private void LookAtPlayer(bool instant)
        {
            if (catTransform == null) return;

            Vector3 lookDir = catTransform.position - transform.position;
            lookDir.y = 0f;

            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                transform.rotation = instant
                    ? targetRotation
                    : Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * chaseTurnSpeed);
            }
        }

        private IEnumerator TryCatchRoutine(BiteableObject stolenItem)
        {
            isCatching = true;
            agent.isStopped = true;
            agent.updateRotation = false;

            LookAtPlayer(true);

            if (animator != null && hasCatchParam)
            {
                animator.SetTrigger(CatchHash);
            }

            if (stolenItem != null)
            {
                stolenItem.Drop();
                Rigidbody itemRb = stolenItem.GetComponent<Rigidbody>();
                if (itemRb != null)
                {
                    Vector3 pullDir = (transform.position - catTransform.position).normalized + Vector3.up * 0.5f;
                    itemRb.AddForce(pullDir * 2.5f, ForceMode.Impulse);
                }
            }

            yield return new WaitForSeconds(catchCooldown);

            isCatching = false;
            isChasing = false;
            agent.updateRotation = true;
        }

        private void ReturnToShop()
        {
            float distanceToHome = Vector3.Distance(transform.position, homePosition);

            if (distanceToHome > 0.3f)
            {
                agent.isStopped = false;
                agent.updateRotation = true;
                agent.speed = returnSpeed;
                agent.SetDestination(homePosition);
            }
            else
            {
                agent.isStopped = true;
                transform.rotation = Quaternion.Slerp(transform.rotation, homeRotation, Time.deltaTime * 5f);
            }
        }

        private BiteableObject GetHeldStolenItem()
        {
            // 입(Mouth) 참조가 있으면 그 하위에서, 없으면 고양이 전체 하위에서 물고 있는 음식 탐색
            Transform searchRoot = (catMouthTransform != null && catMouthTransform.gameObject.activeInHierarchy)
                ? catMouthTransform
                : catTransform;

            if (searchRoot == null) return null;

            BiteableObject[] heldItems = searchRoot.GetComponentsInChildren<BiteableObject>();
            foreach (BiteableObject item in heldItems)
            {
                // 바구니 본체는 훔친 음식 판정에서 제외
                if (item.GetComponentInChildren<BasketSensor>() != null || item.gameObject.name.ToLower().Contains("basket"))
                    continue;

                if (onlyTargetFishTag)
                {
                    if (item.CompareTag(fishTag)) return item;
                }
                else
                {
                    return item;
                }
            }
            return null;
        }

        private void UpdateAnimation()
        {
            if (animator == null || !hasSpeedParam) return;

            float currentSpeed = agent.isStopped ? 0f : agent.velocity.magnitude;
            animator.SetFloat(SpeedHash, currentSpeed, 0.1f, Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, catchRange);
        }
    }
}