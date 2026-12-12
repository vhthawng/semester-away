using UnityEngine;

namespace HocKyDauTien.Prototype
{
    [RequireComponent(typeof(Camera))]
    public sealed class CampusCamera : MonoBehaviour
    {
        public Transform target;
        public Rect worldBounds = new Rect(-25, -17, 50, 35);
        public float followSize = 6.8f;
        public float overviewSize = 18.5f;
        public bool overview = false;
        Camera view;
        Vector3 damping;

        void Awake() { view = GetComponent<Camera>(); Snap(); }
        void Update() { if (Input.GetKeyDown(KeyCode.F)) ToggleOverview(); }

        void LateUpdate()
        {
            if (view == null) return;
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, DesiredSize(), 1 - Mathf.Exp(-7 * Time.deltaTime));
            transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref damping, 0.16f);
        }

        float DesiredSize() => overview ? Mathf.Max(overviewSize, worldBounds.width / (2 * view.aspect) + 1) : followSize;

        Vector3 DesiredPosition()
        {
            Vector2 center = worldBounds.center;
            if (overview || target == null) return new Vector3(center.x, center.y, -10);
            float halfY = view.orthographicSize, halfX = halfY * view.aspect;
            float x = halfX * 2 >= worldBounds.width ? center.x : Mathf.Clamp(target.position.x, worldBounds.xMin + halfX, worldBounds.xMax - halfX);
            float y = halfY * 2 >= worldBounds.height ? center.y : Mathf.Clamp(target.position.y + 1.4f, worldBounds.yMin + halfY, worldBounds.yMax - halfY);
            return new Vector3(x, y, -10);
        }

        public void ToggleOverview() => overview = !overview;
        public void SetOverview(bool value) { overview = value; Snap(); }
        public void Snap()
        {
            if (view == null) view = GetComponent<Camera>();
            view.orthographicSize = DesiredSize();
            transform.position = DesiredPosition();
            damping = Vector3.zero;
        }
    }
}
