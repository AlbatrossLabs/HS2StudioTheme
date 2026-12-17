using UnityEngine;
using UnityEngine.UI;

namespace HS2StudioTheme
{
    /// <summary>
    /// The fold button on a Screen Effect / Option section header. Studio swaps the button's sprite
    /// between two triangles; the theme leaves that alone (transparent) and draws a chevron that points
    /// down while the section below is open and right while it's folded.
    /// </summary>
    internal class DisclosureChevron : MonoBehaviour
    {
        private Image _image;
        private Color _imageColor;
        private GameObject _section;
        private RectTransform _chevron;
        private Image _chevronImage;
        private bool _removed, _lastOpen;

        public static DisclosureChevron Attach(Button button, GameObject section, bool toHeaderEnd = false)
        {
            if (button == null || button.image == null || button.GetComponent<DisclosureChevron>() != null) return null;
            var c = button.gameObject.AddComponent<DisclosureChevron>();
            c._placed = !toHeaderEnd;   // only section headers move their fold button to the right end
            c.Init(button.image, section);
            return c;
        }

        private void Init(Image image, GameObject section)
        {
            _image = image;
            _section = section;
            _imageColor = image.color;
            image.color = Palette.White(0f);   // still the click target

            var go = new GameObject(ThemedButton.OwnPrefix + "Chevron", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            _chevron = (RectTransform)go.transform;
            _chevron.anchorMin = _chevron.anchorMax = new Vector2(0.5f, 0.5f);
            _chevron.sizeDelta = new Vector2(12f, 12f);
            // A fold button that spans the header (Screen Effect): the chevron at its right end.
            var r = ((RectTransform)transform).rect;
            if (r.width > r.height * 3f)
            {
                _chevron.anchorMin = _chevron.anchorMax = new Vector2(1f, 0.5f);
                _chevron.anchoredPosition = new Vector2(-14f, 0f);
            }
            _chevronImage = go.AddComponent<Image>();
            _chevronImage.sprite = Sprites.Icon("chevron");
            _chevronImage.preserveAspect = true;
            _chevronImage.raycastTarget = false;
            _chevronImage.color = Palette.White(0.7f);

            _lastOpen = !Open();
            LateUpdate();
        }

        private bool _placed;
        private Vector3 _origLocal;
        private bool _moved;

        /// <summary>
        /// A small fold button in the middle of a wide header (Screen Effect): move the button itself to the
        /// header's right end, so the chevron and what you click are together where the eye expects them.
        /// Waits until the header has its laid-out width.
        /// </summary>
        private void Place()
        {
            var rt = (RectTransform)transform;
            var header = rt.parent as RectTransform;
            if (header == null) { _placed = true; return; }
            var hr = header.rect;
            if (hr.width <= 1f) return;   // not laid out yet
            _placed = true;
            var r = rt.rect;
            if (r.width > r.height * 3f) return;            // spans the header: chevron already at its right end
            if (r.width > hr.width * 0.5f) return;
            var corners = new Vector3[4];
            header.GetWorldCorners(corners);
            float headerRight = corners[2].x;
            rt.GetWorldCorners(corners);
            float right = corners[2].x;
            float inset = 6f * Mathf.Abs(rt.lossyScale.x);
            float dx = headerRight - inset - right;
            if (Mathf.Abs(dx) < 0.5f * Mathf.Abs(rt.lossyScale.x)) return;
            _origLocal = rt.localPosition;
            _moved = true;
            rt.position += new Vector3(dx, 0f, 0f);
        }

        private bool Open() { return _section == null || _section.activeSelf; }

        private void LateUpdate()
        {
            if (_removed) return;
            if (!_placed) Place();
            bool open = Open();
            if (open == _lastOpen) return;
            _lastOpen = open;
            _chevron.localEulerAngles = new Vector3(0f, 0f, open ? 0f : 90f);
        }

        public void Remove()
        {
            if (_removed) return;
            _removed = true;
            if (_image != null) _image.color = _imageColor;
            if (_moved) transform.localPosition = _origLocal;
            if (_chevron != null) Destroy(_chevron.gameObject);
            Destroy(this);
        }
    }
}
