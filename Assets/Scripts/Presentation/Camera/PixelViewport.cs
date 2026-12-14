using UnityEngine;
using UnityEngine.UI;

namespace TwentyThree.Presentation.Camera
{
    [RequireComponent(typeof(RawImage))]
    public sealed class PixelViewport : MonoBehaviour
    {
        [SerializeField] private UnityEngine.Camera viewCamera;

        private RawImage _display;
        private RenderTexture _source;
        private RenderTexture _resized;

        private void OnEnable()
        {
            _display = GetComponent<RawImage>();
            if (viewCamera == null || viewCamera.targetTexture == null)
            {
                Debug.LogError("PixelViewport requires a camera with a render texture.", this);
                enabled = false;
                return;
            }

            _source = viewCamera.targetTexture;
            Resize();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && _source != null)
            {
                Resize();
            }
        }

        private void OnDisable()
        {
            if (_source == null)
            {
                return;
            }

            if (viewCamera != null)
            {
                viewCamera.targetTexture = _source;
            }

            _display.texture = _source;
            _source = null;
            ReleaseResizedTexture();
        }

        private void Resize()
        {
            Rect rect = _display.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            // Keep the authored vertical resolution and field of view on wider or narrower screens.
            int width = Mathf.Max(1, Mathf.RoundToInt(_source.height * rect.width / rect.height));
            if (width == viewCamera.targetTexture.width)
            {
                return;
            }

            viewCamera.targetTexture = _source;
            ReleaseResizedTexture();
            if (width != _source.width)
            {
                _resized = new RenderTexture(_source.descriptor)
                {
                    width = width,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                viewCamera.targetTexture = _resized;
            }

            _display.texture = viewCamera.targetTexture;
        }

        private void ReleaseResizedTexture()
        {
            if (_resized != null)
            {
                _resized.Release();
                Destroy(_resized);
                _resized = null;
            }
        }
    }
}
