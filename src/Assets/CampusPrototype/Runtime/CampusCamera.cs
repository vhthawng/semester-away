using UnityEngine;

namespace HocKyDauTien.Prototype
{
    [RequireComponent(typeof(Camera))]
    public sealed class CampusCamera : MonoBehaviour
    {
        public Transform target;
        public Rect worldBounds = new Rect(-50, -24, 102, 54);
        public bool dioramaPerspective = false;
        public float tiltAngle = 36f;
        public float fieldOfView = 30f;
        public float followHalfHeight = 6.25f;
        public float overviewHalfHeight = 29f;
        public bool overview = false;

        Camera view;
        Vector3 damping;
        float currentHalfHeight;

        public bool IsOverviewZoomedOut => overview && (view != null && view.orthographic ? view.orthographicSize >= 18f : currentHalfHeight >= 18f);

        void Awake()
        {
            view = GetComponent<Camera>();
            Snap();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F)) ToggleOverview();
            if (Input.GetKeyDown(KeyCode.V)) TogglePerspective();
        }

        void LateUpdate()
        {
            if (view == null) return;
            currentHalfHeight = Mathf.Lerp(currentHalfHeight, DesiredHalfHeight(), 1 - Mathf.Exp(-7 * Time.deltaTime));
            ApplyProjection();
            transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref damping, 0.16f);
        }

        float DesiredHalfHeight() => overview ? Mathf.Max(overviewHalfHeight, worldBounds.width / (2 * view.aspect) + 1) : followHalfHeight;

        void ApplyProjection()
        {
            if (view == null) return;
            if (dioramaPerspective)
            {
                view.orthographic = false;
                view.fieldOfView = fieldOfView;
                view.farClipPlane = Mathf.Max(view.farClipPlane, 200f);
                transform.rotation = Quaternion.Euler(-tiltAngle, 0f, 0f);
            }
            else
            {
                view.orthographic = true;
                view.orthographicSize = currentHalfHeight;
                transform.rotation = Quaternion.identity;
            }
        }

        Vector3 DesiredPosition()
        {
            Vector2 center = worldBounds.center;
            float fx, fy;
            if (overview || target == null)
            {
                fx = center.x;
                fy = center.y;
            }
            else
            {
                float halfY = currentHalfHeight;
                float halfX = halfY * view.aspect;
                fx = halfX * 2 >= worldBounds.width ? center.x : Mathf.Clamp(target.position.x, worldBounds.xMin + halfX, worldBounds.xMax - halfX);
                fy = halfY * 2 >= worldBounds.height ? center.y : Mathf.Clamp(target.position.y + 1.4f, worldBounds.yMin + halfY, worldBounds.yMax - halfY);
            }

            if (dioramaPerspective)
            {
                float dist = currentHalfHeight / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
                Vector3 forward = Quaternion.Euler(-tiltAngle, 0f, 0f) * Vector3.forward;
                return new Vector3(fx, fy, 0f) - forward * dist;
            }

            return new Vector3(fx, fy, -10f);
        }

        public void ToggleOverview() => overview = !overview;
        public void SetOverview(bool value) { overview = value; Snap(); }
        public void TogglePerspective() { dioramaPerspective = !dioramaPerspective; Snap(); }

        public void Snap()
        {
            if (view == null) view = GetComponent<Camera>();
            currentHalfHeight = DesiredHalfHeight();
            ApplyProjection();
            transform.position = DesiredPosition();
            damping = Vector3.zero;
        }
    }
}
