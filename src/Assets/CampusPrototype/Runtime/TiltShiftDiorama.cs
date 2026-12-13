using UnityEngine;

namespace HocKyDauTien.Prototype
{
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class TiltShiftDiorama : MonoBehaviour
    {
        public Shader blurShader;
        public CampusCamera campusCamera;
        public float focusCenterY = 0.48f;
        public float focusBandHalf = 0.20f;
        public float blurFeather = 0.24f;
        public float blurRadius = 2.6f;
        public float overviewBlurScale = 0.15f;
        public float vignetteStrength = 0.14f;

        Material postMaterial;
        float activeBlurRadius;

        void OnEnable()
        {
            activeBlurRadius = blurRadius;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            // Keep flat 32-bit Hi-Bit pixel view 100% razor sharp when diorama perspective is off
            if (campusCamera == null || !campusCamera.dioramaPerspective)
            {
                Graphics.Blit(source, destination);
                return;
            }

            Shader shader = blurShader != null ? blurShader : Shader.Find("Hidden/HocKyDauTien/TiltShiftDiorama");
            if (shader == null || !shader.isSupported)
            {
                Graphics.Blit(source, destination);
                return;
            }

            if (postMaterial == null || postMaterial.shader != shader)
            {
                if (postMaterial != null) DestroyImmediate(postMaterial);
                postMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            float targetRadius = campusCamera != null && campusCamera.overview ? blurRadius * overviewBlurScale : blurRadius;
            activeBlurRadius = Application.isPlaying
                ? Mathf.Lerp(activeBlurRadius, targetRadius, 1f - Mathf.Exp(-7f * Time.deltaTime))
                : targetRadius;

            postMaterial.SetFloat("_FocusCenterY", focusCenterY);
            postMaterial.SetFloat("_FocusBandHalf", focusBandHalf);
            postMaterial.SetFloat("_BlurFeather", blurFeather);
            postMaterial.SetFloat("_BlurRadius", activeBlurRadius);
            postMaterial.SetFloat("_VignetteStrength", vignetteStrength);

            var temp = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
            try
            {
                Graphics.Blit(source, temp, postMaterial, 0);
                Graphics.Blit(temp, destination, postMaterial, 1);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(temp);
            }
        }

        void OnDisable()
        {
            if (postMaterial != null)
            {
                DestroyImmediate(postMaterial);
                postMaterial = null;
            }
        }
    }
}
