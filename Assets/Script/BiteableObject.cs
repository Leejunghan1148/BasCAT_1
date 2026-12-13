using UnityEngine;
using UnityEngine.AI;
using ProjectName.AI;

namespace ProjectName.Interactables
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class BiteableObject : MonoBehaviour
    {
        private Rigidbody rb;
        private Collider col;

        private NavMeshAgent agent;
        private RatAI ratAI;

        // 💡 1. 원래 크기를 기억할 변수 추가
        private Vector3 originalScale;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();

            agent = GetComponent<NavMeshAgent>();
            ratAI = GetComponent<RatAI>();

            // 💡 2. 게임 시작 시 오브젝트의 온전한 크기 저장
            originalScale = transform.localScale;
        }

        public void PickUp(Transform mouthHoldPoint)
        {
            if (agent != null) agent.enabled = false;
            if (ratAI != null) ratAI.enabled = false;

            rb.isKinematic = true;
            rb.useGravity = false;
            col.enabled = false;

            transform.SetParent(mouthHoldPoint);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Drop()
        {
            transform.SetParent(null);

            // 💡 3. 부모 관계가 끊어진 직후, 원래 크기로 강제 복구
            transform.localScale = originalScale;

            rb.isKinematic = false;
            rb.useGravity = true;
            col.enabled = true;
        }

        public void Throw(Vector3 force)
        {
            Drop(); // Drop이 실행되면서 크기가 먼저 복구됩니다.
            rb.AddForce(force, ForceMode.Impulse);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (transform.parent == null && agent != null && !agent.enabled)
            {
                if (collision.contacts.Length > 0 && collision.contacts[0].normal.y > 0.5f)
                {
                    Invoke(nameof(WakeUpAI), 0.1f);
                }
            }
        }

        private void WakeUpAI()
        {
            if (transform.parent == null && agent != null)
            {
                rb.isKinematic = true;
                agent.enabled = true;
                if (ratAI != null) ratAI.enabled = true;
            }
        }
    }
}