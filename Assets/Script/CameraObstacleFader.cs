using System.Collections.Generic;
using UnityEngine;
using ProjectName.Interactables;

namespace ProjectName.Controllers
{
    [RequireComponent(typeof(Camera))]
    public class CameraObstacleFader : MonoBehaviour
    {
        [Header("Target Settings")]
        [Tooltip("고양이(CAT) 오브젝트 (비워두면 'Player' 태그 또는 'CAT' 이름으로 자동 검색)")]
        [SerializeField] private Transform catTransform;
        [Tooltip("고양이 몸통 중앙을 조준하기 위한 높이 오프셋")]
        [SerializeField] private float targetHeightOffset = 0.6f;

        [Header("Detection Settings")]
        [Tooltip("가림 판정을 검사할 레이어 (기본값: Everything)")]
        [SerializeField] private LayerMask obstacleLayers = ~0;
        [Tooltip("카메라와 고양이 사이 감지 반경")]
        [SerializeField] private float checkRadius = 0.35f;

        [Header("Transparency Settings")]
        [Tooltip("가려진 오브젝트의 투명도 (0 = 완전 투명, 1 = 불투명)")]
        [Range(0.05f, 0.9f)]
        [SerializeField] private float fadedAlpha = 0.25f;

        private Camera targetCamera;

        private class FadedObjectData
        {
            public Material[] originalSharedMaterials;
            public Material[] fadedMaterialInstances;
        }

        private readonly Dictionary<MeshRenderer, FadedObjectData> fadedRenderers = new Dictionary<MeshRenderer, FadedObjectData>();
        private readonly HashSet<MeshRenderer> currentlyBlocking = new HashSet<MeshRenderer>();
        private readonly List<MeshRenderer> renderersToRestore = new List<MeshRenderer>();

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (catTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj == null) playerObj = GameObject.Find("CAT");
                if (playerObj != null) catTransform = playerObj.transform;
            }
        }

        private void LateUpdate()
        {
            if (catTransform == null || targetCamera == null || !targetCamera.enabled)
            {
                RestoreAll();
                return;
            }

            currentlyBlocking.Clear();

            Vector3 camPos = transform.position;
            Vector3 targetPos = catTransform.position + Vector3.up * targetHeightOffset;
            Vector3 direction = targetPos - camPos;
            float distance = direction.magnitude;

            if (distance > 0.1f)
            {
                float castDistance = Mathf.Max(0.05f, distance - 0.2f);
                RaycastHit[] hits = Physics.SphereCastAll(
                    camPos,
                    checkRadius,
                    direction.normalized,
                    castDistance,
                    obstacleLayers,
                    QueryTriggerInteraction.Ignore
                );

                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null) continue;

                    // 고양이 본인 및 바닥 지형 제외
                    if (col.transform == catTransform || col.transform.IsChildOf(catTransform)) continue;
                    if (IsGroundObject(col.gameObject)) continue;

                    // 움직이는 물리 오브젝트(생선, 바구니, 상점 주인 등) 제외
                    Rigidbody rb = col.attachedRigidbody;
                    if (rb != null && !rb.isKinematic) continue;

                    // 생선 매대처럼 파츠가 나뉜 프리팹의 루트를 찾아 하위 메쉬 전체를 반투명화
                    Transform propRoot = FindPropRoot(col.transform);
                    if (IsGroundObject(propRoot.gameObject)) continue;

                    MeshRenderer[] childRenderers = propRoot.GetComponentsInChildren<MeshRenderer>(true);
                    for (int j = 0; j < childRenderers.Length; j++)
                    {
                        MeshRenderer mr = childRenderers[j];
                        if (mr == null) continue;

                        // 매대 위에 놓인 상호작용 음식(BiteableObject)이나 바구니는 가리지 않고 선명하게 유지
                        if (mr.GetComponentInParent<BiteableObject>() != null) continue;
                        if (mr.GetComponentInParent<BasketSensor>() != null) continue;

                        currentlyBlocking.Add(mr);
                        ApplyFade(mr);
                    }
                }
            }

            renderersToRestore.Clear();
            foreach (var kvp in fadedRenderers)
            {
                if (!currentlyBlocking.Contains(kvp.Key))
                {
                    renderersToRestore.Add(kvp.Key);
                }
            }

            for (int i = 0; i < renderersToRestore.Count; i++)
            {
                RestoreRenderer(renderersToRestore[i]);
            }
        }

        // 폴더용 빈 오브젝트(Markets, Environment, Props 등) 직전까지 올라가 실제 프리팹 루트를 찾음
        private Transform FindPropRoot(Transform start)
        {
            Transform current = start;
            while (current.parent != null)
            {
                Transform parent = current.parent;
                string pName = parent.name.ToLower();

                if (pName.Contains("environment") || pName.Contains("market") ||
                    pName.Contains("props") || pName.Contains("ground") ||
                    pName.Contains("island") || pName.Contains("fences") ||
                    pName.Contains("trees"))
                {
                    break;
                }

                bool parentHasComponents = parent.GetComponent<MeshRenderer>() != null || parent.GetComponent<Collider>() != null;
                if (!parentHasComponents)
                {
                    Bounds b = CalculateHierarchyBounds(parent);
                    if (b.size.x > 12f || b.size.z > 12f)
                    {
                        break;
                    }
                }

                current = parent;
            }

            return current;
        }

        private Bounds CalculateHierarchyBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(root.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        private bool IsGroundObject(GameObject obj)
        {
            string objName = obj.name.ToLower();
            if (objName.Contains("ground") || objName.Contains("island") || objName.Contains("terrain"))
                return true;

            if (obj.CompareTag("Ground"))
                return true;

            return false;
        }

        private void ApplyFade(MeshRenderer mr)
        {
            if (fadedRenderers.ContainsKey(mr)) return;

            Material[] origMaterials = mr.sharedMaterials;
            Material[] fadedInstances = new Material[origMaterials.Length];

            for (int i = 0; i < origMaterials.Length; i++)
            {
                if (origMaterials[i] == null) continue;

                Material matInstance = new Material(origMaterials[i]);
                ConvertMaterialToTransparent(matInstance, fadedAlpha);
                fadedInstances[i] = matInstance;
            }

            mr.sharedMaterials = fadedInstances;

            fadedRenderers.Add(mr, new FadedObjectData
            {
                originalSharedMaterials = origMaterials,
                fadedMaterialInstances = fadedInstances
            });
        }

        private void ConvertMaterialToTransparent(Material mat, float alpha)
        {
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // URP Transparent
            }
            if (mat.HasProperty("_Blend"))
            {
                mat.SetFloat("_Blend", 0f); // Alpha Blend
            }
            if (mat.HasProperty("_Mode"))
            {
                mat.SetFloat("_Mode", 2f); // Standard Fade
            }

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);

            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            if (mat.HasProperty("_BaseColor"))
            {
                Color c = mat.GetColor("_BaseColor");
                c.a = alpha;
                mat.SetColor("_BaseColor", c);
            }
            else if (mat.HasProperty("_Color"))
            {
                Color c = mat.GetColor("_Color");
                c.a = alpha;
                mat.SetColor("_Color", c);
            }
        }

        private void RestoreRenderer(MeshRenderer mr)
        {
            if (!fadedRenderers.TryGetValue(mr, out FadedObjectData data)) return;

            if (mr != null)
            {
                mr.sharedMaterials = data.originalSharedMaterials;
            }

            if (data.fadedMaterialInstances != null)
            {
                for (int i = 0; i < data.fadedMaterialInstances.Length; i++)
                {
                    if (data.fadedMaterialInstances[i] != null)
                    {
                        Destroy(data.fadedMaterialInstances[i]);
                    }
                }
            }

            fadedRenderers.Remove(mr);
        }

        private void RestoreAll()
        {
            if (fadedRenderers.Count == 0) return;

            renderersToRestore.Clear();
            foreach (var kvp in fadedRenderers)
            {
                renderersToRestore.Add(kvp.Key);
            }

            for (int i = 0; i < renderersToRestore.Count; i++)
            {
                RestoreRenderer(renderersToRestore[i]);
            }
        }

        private void OnDisable()
        {
            RestoreAll();
        }
    }
}