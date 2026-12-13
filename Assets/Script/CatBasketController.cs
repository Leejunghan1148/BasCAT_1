using System.Collections.Generic;
using UnityEngine;

namespace ProjectName.Controllers
{
    public class CatBasketController : MonoBehaviour
    {
        [Header("Basket Settings")]
        [SerializeField] private Transform mouthPosition;
        [SerializeField] private float pickupRange = 2.0f;
        [SerializeField] private string basketTag = "Basket";

        [Header("Position & Collision Tuning")]
        [Tooltip("입 기준 바구니가 위치할 앞/아래 미세 조정값")]
        [SerializeField] private Vector3 holdOffset = new Vector3(0f, -0.15f, 0.35f);
        [Tooltip("들고 있을 때 벽/돌판 관통을 막기 위한 충돌 반경")]
        [SerializeField] private float holdCollisionRadius = 0.25f;
        [Tooltip("내려놓을 때 고양이 앞쪽으로 떨어뜨릴 거리")]
        [SerializeField] private float dropForwardOffset = 1.3f;

        [Header("Stat Penalties (Bascat Mode)")]
        [SerializeField] private float normalSpeed = 6.0f;
        [SerializeField] private float carryingSpeed = 3.0f;
        [SerializeField] private float normalJump = 8.0f;
        [SerializeField] private float carryingJump = 3.0f;

        [HideInInspector] public float currentSpeed;
        [HideInInspector] public float currentJump;

        private GameObject heldBasket = null;
        public bool IsCarryingBasket => heldBasket != null;

        private void Start()
        {
            currentSpeed = normalSpeed;
            currentJump = normalJump;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (IsCarryingBasket) DropBasket();
                else TryPickupBasket();
            }
        }

        private void LateUpdate()
        {
            if (heldBasket == null || mouthPosition == null) return;

            // 1. 목표 위치 및 회전 계산
            Quaternion targetRot;
            Vector3 targetPos;

            Transform bitePoint = heldBasket.transform.Find("BitePoint");
            if (bitePoint != null)
            {
                targetRot = mouthPosition.rotation * Quaternion.Inverse(bitePoint.localRotation);
                Vector3 biteOffset = targetRot * bitePoint.localPosition;
                targetPos = mouthPosition.position - biteOffset;
            }
            else
            {
                targetRot = mouthPosition.rotation;
                targetPos = mouthPosition.TransformPoint(holdOffset);
            }

            // 2. 들고 있을 때 벽이나 바닥 돌판을 뚫고 들어가지 않도록 거리 보정
            Vector3 checkOrigin = mouthPosition.position;
            Vector3 toTarget = targetPos - checkOrigin;
            float dist = toTarget.magnitude;

            if (dist > 0.001f)
            {
                RaycastHit[] hits = Physics.SphereCastAll(
                    checkOrigin,
                    holdCollisionRadius,
                    toTarget.normalized,
                    dist,
                    ~0,
                    QueryTriggerInteraction.Ignore
                );

                float closestDist = dist;
                foreach (RaycastHit hit in hits)
                {
                    if (ShouldIgnoreCollider(hit.collider)) continue;
                    if (hit.distance < closestDist)
                    {
                        closestDist = hit.distance;
                    }
                }

                targetPos = checkOrigin + toTarget.normalized * Mathf.Max(0.05f, closestDist - 0.02f);
            }

            heldBasket.transform.rotation = targetRot;
            heldBasket.transform.position = targetPos;
        }

        private void TryPickupBasket()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, pickupRange);
            foreach (var hit in hits)
            {
                if (hit.CompareTag(basketTag))
                {
                    BasketSensor sensor = hit.GetComponentInParent<BasketSensor>();
                    GameObject targetBasket = sensor != null ? sensor.gameObject : hit.gameObject;
                    PickupBasket(targetBasket);
                    break;
                }
            }
        }

        private void PickupBasket(GameObject basket)
        {
            heldBasket = basket;

            Rigidbody rb = heldBasket.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            // 1. 바구니 물리 콜라이더 비활성화 (고양이와 충돌 방지)
            Collider[] allCols = heldBasket.GetComponentsInChildren<Collider>(true);
            foreach (Collider c in allCols)
            {
                if (!c.isTrigger) c.enabled = false;
            }

            // 2. 바구니 안 내용물 고정 (트리거 목록 + 바구니 내부 반경 스캔으로 누락 원천 방지)
            BasketSensor sensor = heldBasket.GetComponent<BasketSensor>();
            if (sensor != null)
            {
                Collider[] innerHits = Physics.OverlapSphere(heldBasket.transform.position + Vector3.up * 0.2f, 0.35f);
                foreach (Collider hit in innerHits)
                {
                    if (hit.gameObject == gameObject || hit.transform.IsChildOf(transform)) continue;
                    if (sensor.IsFoodTag(hit.gameObject) && hit.transform.parent == null)
                    {
                        if (!sensor.fishesInBasket.Contains(hit.gameObject))
                        {
                            sensor.fishesInBasket.Add(hit.gameObject);
                        }
                    }
                }

                sensor.fishesInBasket.RemoveAll(item =>
                    item == null || item == gameObject || item.transform.IsChildOf(transform));

                foreach (GameObject item in sensor.fishesInBasket)
                {
                    item.transform.SetParent(heldBasket.transform, true);

                    // 바구니 바닥 콜라이더보다 아래로 처져 있었다면 안쪽으로 살짝 끌어올림
                    Vector3 localPos = item.transform.localPosition;
                    if (localPos.y < 0.12f)
                    {
                        localPos.y = 0.12f;
                        item.transform.localPosition = localPos;
                    }

                    Rigidbody itemRb = item.GetComponent<Rigidbody>();
                    if (itemRb != null) itemRb.isKinematic = true;
                    Collider itemCol = item.GetComponent<Collider>();
                    if (itemCol != null) itemCol.enabled = false;
                }
            }

            currentSpeed = carryingSpeed;
            currentJump = carryingJump;
        }

        private void DropBasket()
        {
            if (heldBasket == null) return;

            // 1. 바구니를 수평으로 세우기
            Vector3 uprightRotation = heldBasket.transform.eulerAngles;
            uprightRotation.x = 0f;
            uprightRotation.z = 0f;
            heldBasket.transform.eulerAngles = uprightRotation;

            // 2. 내려놓을 앞쪽 좌표에서 돌판/바닥의 정확한 윗면 높이 탐색
            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Vector3 dropXZ = transform.position + flatForward * dropForwardOffset;
            float groundY = FindTopSurfaceY(dropXZ, transform.position.y);

            heldBasket.transform.position = new Vector3(dropXZ.x, groundY + 0.02f, dropXZ.z);

            // 3. 바구니 콜라이더 및 물리 복구
            Collider[] allCols = heldBasket.GetComponentsInChildren<Collider>(true);
            foreach (Collider c in allCols)
            {
                c.enabled = true;
            }

            Rigidbody rb = heldBasket.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // 4. 바구니 바닥 콜라이더 위쪽 안전 높이를 보장한 뒤 부모 해제
            BasketSensor sensor = heldBasket.GetComponent<BasketSensor>();
            if (sensor != null)
            {
                sensor.fishesInBasket.RemoveAll(item =>
                    item == null || item == gameObject || item.transform.IsChildOf(transform));

                foreach (GameObject item in sensor.fishesInBasket)
                {
                    if (item == null) continue;

                    Vector3 localPos = item.transform.localPosition;
                    if (localPos.y < 0.12f)
                    {
                        localPos.y = 0.12f;
                        item.transform.localPosition = localPos;
                    }

                    item.transform.SetParent(null, true);

                    Collider itemCol = item.GetComponent<Collider>();
                    if (itemCol != null) itemCol.enabled = true;

                    Rigidbody itemRb = item.GetComponent<Rigidbody>();
                    if (itemRb != null)
                    {
                        itemRb.isKinematic = false;
                        itemRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                        itemRb.linearVelocity = Vector3.zero;
                        itemRb.angularVelocity = Vector3.zero;
                    }
                }
            }

            heldBasket = null;
            currentSpeed = normalSpeed;
            currentJump = normalJump;
        }

        private float FindTopSurfaceY(Vector3 targetXZ, float fallbackY)
        {
            Vector3 rayOrigin = new Vector3(targetXZ.x, fallbackY + 1.5f, targetXZ.z);
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 3.0f, ~0, QueryTriggerInteraction.Ignore);

            float highestY = fallbackY;
            bool foundSurface = false;

            foreach (RaycastHit hit in hits)
            {
                if (ShouldIgnoreCollider(hit.collider)) continue;

                if (!foundSurface || hit.point.y > highestY)
                {
                    highestY = hit.point.y;
                    foundSurface = true;
                }
            }

            return highestY;
        }

        private bool ShouldIgnoreCollider(Collider col)
        {
            if (col == null) return true;
            if (col.transform == transform || col.transform.IsChildOf(transform)) return true;
            if (heldBasket != null && (col.transform == heldBasket.transform || col.transform.IsChildOf(heldBasket.transform))) return true;

            if (heldBasket != null)
            {
                BasketSensor sensor = heldBasket.GetComponent<BasketSensor>();
                if (sensor != null)
                {
                    foreach (GameObject item in sensor.fishesInBasket)
                    {
                        if (item != null && (col.transform == item.transform || col.transform.IsChildOf(item.transform)))
                            return true;
                    }
                }
            }

            return false;
        }
    }
}