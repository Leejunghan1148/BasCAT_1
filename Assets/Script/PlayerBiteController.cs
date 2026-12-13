using UnityEngine;
using ProjectName.Interactables;

namespace ProjectName.Controllers
{
    public class PlayerBiteController : MonoBehaviour
    {
        [Header("Bite Settings")]
        [SerializeField] private float biteRange = 2.5f;
        [SerializeField] private Transform mouthHoldPoint;
        [SerializeField] private Camera playerCamera;

        [Header("Throw Settings")]
        [SerializeField] private float throwFlickThreshold = 0.5f;
        [SerializeField] private float throwForceForward = 7f;
        [SerializeField] private float throwForceUpward = 3f;
        [SerializeField] private float throwForceSide = 5f;

        private BiteableObject currentlyHeldObject = null;
        private Vector2 lastMouseDelta = Vector2.zero;

        private void Update()
        {
            Vector2 currentMouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));

            // 💡 오직 좌클릭(생선 줍기) 역할만 수행하도록 깔끔하게 복구!
            if (Input.GetMouseButtonDown(0))
            {
                if (currentlyHeldObject == null)
                {
                    TryBiteObject();
                }
            }

            if (Input.GetMouseButtonUp(0))
            {
                if (currentlyHeldObject != null)
                {
                    Vector2 flick = currentMouseDelta.magnitude > lastMouseDelta.magnitude ? currentMouseDelta : lastMouseDelta;

                    if (flick.magnitude > throwFlickThreshold)
                    {
                        ThrowObject(flick);
                    }
                    else
                    {
                        DropObject();
                    }
                }
            }

            lastMouseDelta = currentMouseDelta;
        }

        private void TryBiteObject()
        {
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            if (Physics.Raycast(ray, out RaycastHit hit, biteRange))
            {
                BiteableObject biteable = hit.collider.GetComponent<BiteableObject>();
                if (biteable != null)
                {
                    biteable.PickUp(mouthHoldPoint);
                    currentlyHeldObject = biteable;
                }
            }
        }

        private void DropObject()
        {
            currentlyHeldObject.Drop();
            currentlyHeldObject = null;
        }

        private void ThrowObject(Vector2 flick)
        {
            Vector3 baseDirection = (playerCamera.transform.forward * throwForceForward) + (Vector3.up * throwForceUpward);
            Vector3 sideDirection = playerCamera.transform.right * (flick.x * throwForceSide);
            Vector3 upDirection = Vector3.up * (flick.y * throwForceUpward * 0.5f);

            Vector3 finalThrowDirection = baseDirection + sideDirection + upDirection;
            float forceMultiplier = 1f + (flick.magnitude * 0.1f);

            currentlyHeldObject.Throw(finalThrowDirection * forceMultiplier);
            currentlyHeldObject = null;
        }
    }
}