using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectName.Controllers;

public class BasketSensor : MonoBehaviour
{
    public SimpleBirdFlight crowScript;

    [Header("Food Settings")]
    [Tooltip("음식으로 인정할 태그 목록 (쥐/참새도 기절 후 Fish 태그를 쓰면 자동 인식됨)")]
    [SerializeField] private string[] foodTags = { "Fish" };

    [Header("Shrink Settings")]
    [Tooltip("바구니 안에 들어갔을 때 줄어들 크기 비율 (0.55 = 원래 크기의 55%)")]
    [Range(0.2f, 1.0f)]
    [SerializeField] private float shrinkMultiplier = 0.55f;
    [Tooltip("크기가 부드럽게 줄어드는 속도")]
    [SerializeField] private float scaleSmoothSpeed = 10f;

    public List<GameObject> fishesInBasket = new List<GameObject>();
    private Dictionary<GameObject, Vector3> originalWorldScales = new Dictionary<GameObject, Vector3>();

    public int CurrentFoodCount => fishesInBasket.Count;
    public event Action<int> OnBasketCountChanged;

    private int lastReportedCount = -1;
    private Transform basketRoot;

    private void Awake()
    {
        Rigidbody rb = GetComponentInParent<Rigidbody>();
        basketRoot = rb != null ? rb.transform : transform;
    }

    private void Update()
    {
        for (int i = fishesInBasket.Count - 1; i >= 0; i--)
        {
            GameObject item = fishesInBasket[i];
            if (item == null)
            {
                fishesInBasket.RemoveAt(i);
                continue;
            }

            // 바구니 루트 및 그 하위 자식이 아닌 외부(고양이 입, 까마귀 부리 등)로 옮겨진 경우만 제거
            if (item.transform.parent != null && !item.transform.IsChildOf(basketRoot))
            {
                RestoreOriginalScale(item);
                fishesInBasket.RemoveAt(i);
                continue;
            }

            if (originalWorldScales.TryGetValue(item, out Vector3 origWorldScale))
            {
                Vector3 targetWorldScale = origWorldScale * shrinkMultiplier;
                Vector3 targetLocalScale = WorldToLocalScale(item.transform, targetWorldScale);
                item.transform.localScale = Vector3.Lerp(item.transform.localScale, targetLocalScale, Time.deltaTime * scaleSmoothSpeed);
            }
        }

        CleanUpNullKeys();

        if (fishesInBasket.Count != lastReportedCount)
        {
            NotifyCountChanged();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        RegisterFood(other.gameObject);
    }

    private void OnTriggerStay(Collider other)
    {
        // 고양이 입에서 놓자마자 트리거 안에 머물러 있는 경우 누락 방지
        RegisterFood(other.gameObject);
    }

    private void OnTriggerExit(Collider other)
    {
        // 바구니를 들고 이동 중일 때는 트리거 이탈로 지우지 않음
        Rigidbody rb = basketRoot.GetComponent<Rigidbody>();
        if (rb != null && rb.isKinematic) return;

        if (IsFoodTag(other.gameObject))
        {
            if (fishesInBasket.Remove(other.gameObject))
            {
                RestoreOriginalScale(other.gameObject);
                NotifyCountChanged();
            }
        }
    }

    private void RegisterFood(GameObject obj)
    {
        if (!IsFoodTag(obj)) return;

        if (obj.transform.parent == null || obj.transform.IsChildOf(basketRoot))
        {
            if (!fishesInBasket.Contains(obj))
            {
                if (!originalWorldScales.ContainsKey(obj))
                {
                    originalWorldScales[obj] = obj.transform.lossyScale;
                }

                fishesInBasket.Add(obj);
                NotifyCountChanged();

                if (crowScript != null) crowScript.StealItem(obj.transform);
            }
        }
    }

    private void RestoreOriginalScale(GameObject item)
    {
        if (item == null) return;

        if (originalWorldScales.TryGetValue(item, out Vector3 origWorldScale))
        {
            item.transform.localScale = WorldToLocalScale(item.transform, origWorldScale);
            originalWorldScales.Remove(item);
        }
    }

    private Vector3 WorldToLocalScale(Transform target, Vector3 desiredWorldScale)
    {
        if (target.parent == null) return desiredWorldScale;

        Vector3 pScale = target.parent.lossyScale;
        return new Vector3(
            pScale.x != 0f ? desiredWorldScale.x / pScale.x : desiredWorldScale.x,
            pScale.y != 0f ? desiredWorldScale.y / pScale.y : desiredWorldScale.y,
            pScale.z != 0f ? desiredWorldScale.z / pScale.z : desiredWorldScale.z
        );
    }

    private void CleanUpNullKeys()
    {
        List<GameObject> nullKeys = null;
        foreach (var key in originalWorldScales.Keys)
        {
            if (key == null)
            {
                if (nullKeys == null) nullKeys = new List<GameObject>();
                nullKeys.Add(key);
            }
        }

        if (nullKeys != null)
        {
            foreach (var key in nullKeys)
            {
                originalWorldScales.Remove(key);
            }
        }
    }

    public bool IsFoodTag(GameObject obj)
    {
        for (int i = 0; i < foodTags.Length; i++)
        {
            if (obj.CompareTag(foodTags[i])) return true;
        }
        return false;
    }

    private void NotifyCountChanged()
    {
        lastReportedCount = fishesInBasket.Count;
        OnBasketCountChanged?.Invoke(lastReportedCount);
    }
}