using UnityEngine;

namespace HocKyDauTien.Game.Library
{
    /// <summary>
    /// Subtle living idle animation for seated students studying on laptops inside the Library.
    /// </summary>
    public sealed class LibrarySeatedStudentIdle : MonoBehaviour
    {
        [SerializeField] float phase;
        Vector3 basePos;

        public void Configure(float phaseOffset) => phase = phaseOffset;

        void Start() => basePos = transform.localPosition;

        void Update()
        {
            float breathe = Mathf.Sin(Time.time * 2.4f + phase) * 0.025f;
            transform.localPosition = basePos + new Vector3(0f, breathe, 0f);
        }
    }
}
