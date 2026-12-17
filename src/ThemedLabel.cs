using System;
using UnityEngine;
using UnityEngine.UI;

namespace HS2StudioTheme
{
    /// <summary>
    /// Shows a TextMeshPro label in the system font. The game's TextMeshPro text stays where it is,
    /// transparent, so translation and game code keep writing to it; this mirrors whatever it says.
    /// State is serialised so copies (dropdown items made from a template) show their own text.
    /// </summary>
    internal class ThemedLabel : MonoBehaviour, ITick
    {
        [SerializeField] private bool _themed;
        [SerializeField] private TMPro.TMP_Text _source;
        [SerializeField] private Color _sourceColor;
        [SerializeField] private Text _label;
        [SerializeField] private bool _sourceRaycast;

        [NonSerialized] private bool _live, _removed;
        [NonSerialized] private string _last;

        public static ThemedLabel Attach(TMPro.TMP_Text source, bool strong)
        {
            return Attach(source, strong, 0, strong ? 0.95f : Palette.TextAlpha);
        }

        /// <param name="size">Font size, or 0 to fit Studio's row height.</param>
        public static ThemedLabel Attach(TMPro.TMP_Text source, bool strong, int size, float alpha)
        {
            if (source == null) return null;
            // Already hidden (by a themed button mirroring it, or by the game): nothing to show.
            if (source.color.a <= 0f) return null;
            foreach (var existing in source.GetComponents<ThemedLabel>())
            {
                if (existing._removed) continue;
                if (!existing._live && existing._themed) existing.Adopt();
                if (existing._live) return null;
            }
            var themed = source.gameObject.AddComponent<ThemedLabel>();
            themed.Init(source, strong, size, alpha);
            return themed;
        }

        private void OnEnable() { Ticker.Add(this); }
        private void OnDisable() { Ticker.Remove(this); }

        private void Awake()
        {
            if (_themed && !_live) Adopt();
        }

        private void Adopt()
        {
            if (_source == null || _label == null) { _themed = false; _removed = true; Destroy(this); return; }
            _live = true;
            _last = null;
            Clones.Track(this, Remove);
        }

        private void Init(TMPro.TMP_Text source, bool strong, int size, float alpha)
        {
            _themed = true;
            _live = true;
            _source = source;
            _sourceColor = source.color;
            // The invisible original mustn't take clicks meant for buttons it overlaps (accessory names).
            _sourceRaycast = source.raycastTarget;
            if (source.GetComponentInParent<Selectable>() == null) source.raycastTarget = false;

            var go = new GameObject(ThemedButton.OwnPrefix + "Label", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            if (size <= 0)
            {
                float h = ((RectTransform)transform).rect.height;
                size = Labels.SizeFor(h > 1f ? h : 20f);
            }
            _label = Labels.Configure(go.AddComponent<Text>(), strong ? Fonts.Semibold : Fonts.Regular,
                Labels.AnchorOf(source), size, Mathf.Min(8, size));
            _label.color = Palette.White(alpha);
            // One-line labels keep their size and scroll (long ones end in "…" until hovered).
            float lh = ((RectTransform)transform).rect.height;
            // (Numbers keep shrinking to fit: they sit in tight boxes and must stay whole.)
            if ((lh <= 1f || lh < size * 2.2f) && !IsNumeric(source.text)) Marquee.Wrap(_label);

            Hide();
            Mirror();
        }

        /// <summary>The theme's own label (or the clip frame around it), the part that's safe to move.</summary>
        private RectTransform Shown()
        {
            if (_label == null) return null;
            var parent = _label.transform.parent;
            return parent != null && parent != transform && parent.GetComponent<Marquee>() != null
                ? (RectTransform)parent : _label.rectTransform;
        }

        /// <summary>
        /// Line the label up with a check box on its row: its middle on the box's middle, and room up to just
        /// before the box (Studio's text boxes stop short, so names were cut early). Only the theme's own label
        /// moves; the game's text object stays where it is.
        /// </summary>
        public void AlignToBox(RectTransform box)
        {
            var rt = Shown();
            if (rt == null || box == null) return;
            var c = new Vector3[4];
            box.GetWorldCorners(c);
            float boxMid = (c[0].y + c[1].y) / 2f, boxLeft = c[0].x;
            rt.GetWorldCorners(c);
            float mid = (c[0].y + c[1].y) / 2f, right = c[2].x;
            float scale = Mathf.Abs(rt.lossyScale.y);
            if (scale <= 0f) return;
            float dy = (boxMid - mid) / scale;
            float dx = (boxLeft - 6f * scale - right) / scale;
            if (Mathf.Abs(dy) < 0.5f && dx < 1f) return;
            if (Mathf.Abs(dy) > 12f) return;   // not the same row after all
            var oMin = rt.offsetMin; var oMax = rt.offsetMax;
            rt.offsetMin = new Vector2(oMin.x, oMin.y + dy);
            rt.offsetMax = new Vector2(oMax.x + Mathf.Max(0f, dx), oMax.y + dy);
        }

        private void Hide()
        {
            var c = _sourceColor;
            c.a = 0f;
            _source.color = c;
        }

        private static int s_stagger;
        private readonly int _phase = (s_stagger++) & 3;
        private int _hotUntil;

        private void Mirror()
        {
            var text = _source.text;
            if (text != _last)
            {
                _last = text;
                _label.text = Labels.Plain(text);
                _hotUntil = Time.frameCount + 60;   // a value being dragged: follow it every frame for a while
            }
        }

        public void Tick()   // was LateUpdate: now called by Ticker
        {
            // A hundred-odd labels with System open: each looks every 4th frame (labels take turns), or every
            // frame for a second after its text changed, so a number that follows a slider stays smooth.
            int f = Time.frameCount;
            if (((f + _phase) & 3) != 0 && f > _hotUntil) return;
            if (_removed || !_live || _source == null) return;
            Mirror();
            if (_source.color.a > 0f)
            {
                _sourceColor = _source.color;
                Hide();
            }
            if (_label.enabled != _source.enabled) _label.enabled = _source.enabled;
        }

        /// <summary>Start the text further from the left (the game's text object stays where it is).</summary>
        private static bool IsNumeric(string s)
        {
            if (string.IsNullOrEmpty(s)) return true;
            foreach (var ch in s)
                if (char.IsLetter(ch)) return false;
            return true;
        }

        /// <summary>Left-aligned, 10 units in from the label's left edge (it was centred).</summary>
        public void AlignLeft()
        {
            if (_label == null) return;
            _label.alignment = (TextAnchor)((int)_label.alignment / 3 * 3);
            var m = Labels.Frame(_label).GetComponent<Marquee>();
            if (m != null) m.SetAlignment(_label.alignment);
        }

        /// <summary>Move where the shown label starts by <paramref name="dx"/> (either way); the game's text stays put.</summary>
        public void ShiftLeft(float dx)
        {
            if (_label == null || Mathf.Abs(dx) < 0.5f) return;
            var rt = Labels.Frame(_label);
            rt.offsetMin = new Vector2(rt.offsetMin.x + dx, rt.offsetMin.y);
        }

        public void Inset(float left)
        {
            if (_label == null || left <= 0f) return;
            var rt = Labels.Frame(_label);
            rt.offsetMin = new Vector2(left, rt.offsetMin.y);
        }

        public void Remove()
        {
            if (_removed) return;
            _removed = true;
            if (_source != null) { _source.color = _sourceColor; _source.raycastTarget = _sourceRaycast; }
            if (_label != null) Destroy(Labels.Frame(_label).gameObject);
            Destroy(this);
        }
    }
}
