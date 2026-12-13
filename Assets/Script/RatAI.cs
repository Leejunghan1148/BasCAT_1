using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectName.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class RatAI : MonoBehaviour
    {
        [Header("Health & Hit Settings")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float stunDuration = 0.5f;
        [SerializeField] private float jumpForceOnHit = 6.0f;

        [Header("Flee Settings")]
        [SerializeField] private float fleeSpeed = 8.0f;
        [SerializeField] private float fleeDistance = 12.0f;
        [SerializeField] private float fleeTime = 2.5f;

        [Header("Wander Settings")]
        [SerializeField] private float wanderRadius = 8.0f;
        [SerializeField] private float minIdleTime = 1.0f;
        [SerializeField] private float maxIdleTime = 3.0f;
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float turnSpeed = 15.0f;

        [Header("Animation Settings")]
        [Tooltip("비워두면 자식(ratarmature)의 Animator를 자동으로 연결합니다.")]
        [SerializeField] private Animator ratAnimator;
        [Tooltip("이동 후 대기하는 동안 땅을 킁킁거리는(Eat) 모션을 섞을지 여부")]
        [SerializeField] private bool eatWhileWaiting = true;
        [Tooltip("도망칠 때 달리기 애니메이션 재생 배속")]
        [SerializeField] private float fleeAnimSpeedMultiplier = 1.5f;

        private NavMeshAgent agent;
        private Rigidbody rb;
        private bool isWaiting = false;
        private bool isEating = false;

        private int currentHealth;
        public bool isDead { get; private set; } = false;
        private bool isStunned = false;
        private bool isFleeing = false;

        private string originalBiteTag;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsEatingHash = Animator.StringToHash("IsEating");

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            rb = GetComponent<Rigidbody>();
            agent.speed = moveSpeed;
            agent.updateRotation = false; // 직접 이동 방향에 맞춰 즉각 회전하도록 제어
            currentHealth = maxHealth;

            if (ratAnimator == null)
            {
                ratAnimator = GetComponentInChildren<Animator>(false);
            }

            originalBiteTag = gameObject.tag;
            gameObject.tag = "Untagged";
        }

        private void Start()
        {
            SetNewRandomDestination();
        }

        private void Update()
        {
            if (isDead)
            {
                if (agent.enabled) agent.enabled = false;
                return;
            }

            UpdateRotationToVelocity();
            UpdateAnimation();

            if (isStunned || isFleeing) return;

            if (!isWaiting && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                StartCoroutine(WaitAndMoveRoutine());
            }
        }

        private void UpdateRotationToVelocity()
        {
            if (isStunned || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

            Vector3 moveDir = agent.velocity;
            moveDir.y = 0f;

            if (moveDir.sqrMagnitude > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
            }
        }

        private void UpdateAnimation()
        {
            if (ratAnimator == null || !ratAnimator.enabled) return;

            if (isStunned)
            {
                ratAnimator.speed = 1f;
                ratAnimator.SetFloat(SpeedHash, 0f);
                ratAnimator.SetBool(IsEatingHash, false);
                return;
            }

            float currentSpeed = (agent.isActiveAndEnabled && agent.isOnNavMesh) ? agent.velocity.magnitude : 0f;

            ratAnimator.speed = (isFleeing && currentSpeed > 0.1f) ? fleeAnimSpeedMultiplier : 1f;
            ratAnimator.SetFloat(SpeedHash, currentSpeed);
            ratAnimator.SetBool(IsEatingHash, isEating && currentSpeed <= 0.1f);
        }

        public void TakeHit(Vector3 attackerPosition)
        {
            if (isDead) return;

            currentHealth--;
            StopAllCoroutines();
            isWaiting = false;
            isEating = false;

            if (currentHealth <= 0)
            {
                Die();
            }
            else
            {
                StartCoroutine(HitResponseRoutine(attackerPosition));
            }
        }

        private IEnumerator HitResponseRoutine(Vector3 attackerPosition)
        {
            isStunned = true;
            isFleeing = true;

            if (agent.isActiveAndEnabled) agent.enabled = false;
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.linearVelocity = Vector3.zero;
                rb.AddForce(Vector3.up * jumpForceOnHit, ForceMode.Impulse);
            }

            yield return new WaitForSeconds(stunDuration);

            isStunned = false;

            if (!isDead)
            {
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }

                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hitBase, 4.0f, NavMesh.AllAreas))
                {
                    transform.position = hitBase.position;
                }

                agent.enabled = true;
                agent.updateRotation = false;
                yield return null;

                if (agent.isActiveAndEnabled && agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.speed = fleeSpeed;

                    Vector3 awayDir = (transform.position - attackerPosition).normalized;
                    awayDir.y = 0;
                    Vector3 targetFleePos = transform.position + (awayDir * fleeDistance);

                    if (NavMesh.SamplePosition(targetFleePos, out NavMeshHit hitTarget, fleeDistance, NavMesh.AllAreas))
                    {
                        agent.SetDestination(hitTarget.position);
                    }
                }

                yield return new WaitForSeconds(fleeTime);

                isFleeing = false;
                if (agent.isActiveAndEnabled)
                {
                    agent.speed = moveSpeed;
                }
                SetNewRandomDestination();
            }
        }

        private void Die()
        {
            isDead = true;
            isStunned = false;
            isFleeing = false;
            isEating = false;

            if (agent.isActiveAndEnabled)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }

            if (ratAnimator != null)
            {
                ratAnimator.SetFloat(SpeedHash, 0f);
                ratAnimator.SetBool(IsEatingHash, false);
                ratAnimator.enabled = false;
            }

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }

            gameObject.tag = originalBiteTag;
            Debug.Log("쥐가 기절했습니다! 이제 물 수 있습니다.");
        }

        private IEnumerator WaitAndMoveRoutine()
        {
            isWaiting = true;
            float waitTime = Random.Range(minIdleTime, maxIdleTime);

            if (eatWhileWaiting && waitTime > 1.2f)
            {
                yield return new WaitForSeconds(0.5f);
                isEating = true;
                yield return new WaitForSeconds(waitTime - 0.5f);
                isEating = false;
            }
            else
            {
                yield return new WaitForSeconds(waitTime);
            }

            SetNewRandomDestination();
            isWaiting = false;
        }

        private void SetNewRandomDestination()
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

            Vector3 randomDirection = Random.insideUnitSphere * wanderRadius;
            randomDirection += transform.position;

            if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }
    }
}