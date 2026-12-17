using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace HS2StudioTheme
{
    /// <summary>
    /// Near clip ("culling") distance per camera: the free camera and each camera object in the scene keep
    /// their own, set from the camera menu. Anything closer to the camera than this isn't drawn, so a camera
    /// can look through a wall or past a prop in front of it. Saved with the scene (<see cref="ClipSceneData"/>).
    /// </summary>
    internal static class CameraClip
    {
        public const float Min = 0.01f, Max = 500f;
        private static readonly Dictionary<int, float> ByCamera = new Dictionary<int, float>();
        private static float _free = -1f, _default = -1f;

        /// <summary>The culling distance saved with each camera slot (view), by slot index; -1 = Studio's default.</summary>
        private static readonly Dictionary<int, float> BySlot = new Dictionary<int, float>();

        /// <summary>A view is being saved to slot <paramref name="no"/>: remember the distance in use with it.</summary>
        public static void SaveSlot(int no)
        {
            BySlot[no] = IsCustom ? Current : -1f;
        }

        /// <summary>Slot <paramref name="no"/>'s view was loaded (into the free camera): its distance comes back too.</summary>
        public static void LoadSlot(int no)
        {
            float v;
            if (!BySlot.TryGetValue(no, out v)) return;   // saved before slots kept one: leave the distance alone
            _free = v > 0f ? Mathf.Clamp(v, Min, Max) : -1f;
            _lastWant = -1f;
        }

        /// <summary>Slot <paramref name="no"/> was emptied, or removed (later slots move down one).</summary>
        public static void SlotCleared(int no) { BySlot.Remove(no); }

        public static void SlotRemoved(int no)
        {
            var moved = BySlot.Where(kv => kv.Key > no).OrderBy(kv => kv.Key).ToList();
            BySlot.Remove(no);
            foreach (var kv in moved) { BySlot.Remove(kv.Key); BySlot[kv.Key - 1] = kv.Value; }
        }
        private static Camera _camera;

        /// <summary>Studio's own near clip (0.1), read from the camera before the theme changes it.</summary>
        public static float Default { get { return _default > 0f ? _default : 0.1f; } }

        /// <summary>The scene camera being looked through, or -1 for the free camera.</summary>
        private static int ActiveKey()
        {
            try
            {
                var s = Studio.Studio.Instance;
                var c = s != null ? s.ociCamera : null;
                return c != null && c.objectInfo != null ? c.objectInfo.dicKey : -1;
            }
            catch { return -1; }
        }

        public static float Current
        {
            get
            {
                float v;
                int key = ActiveKey();
                if (key < 0) return _free > 0f ? _free : Default;
                return ByCamera.TryGetValue(key, out v) ? v : Default;
            }
        }

        public static bool IsCustom
        {
            get { int key = ActiveKey(); return key < 0 ? _free > 0f : ByCamera.ContainsKey(key); }
        }

        public static void Set(float value)
        {
            value = Mathf.Clamp(value, Min, Max);
            int key = ActiveKey();
            if (key < 0) _free = value; else ByCamera[key] = value;
            Apply();
        }

        public static void Reset()
        {
            int key = ActiveKey();
            if (key < 0) _free = -1f; else ByCamera.Remove(key);
            Apply();
        }

        /// <summary>Slider position (0..1, logarithmic) for a distance, and back.</summary>
        public static float ToSlider(float v) { return Mathf.InverseLerp(Mathf.Log(Min), Mathf.Log(Max), Mathf.Log(Mathf.Clamp(v, Min, Max))); }
        public static float FromSlider(float t) { return Mathf.Exp(Mathf.Lerp(Mathf.Log(Min), Mathf.Log(Max), t)); }

        public static string Format(float v) { return v < 1f ? v.ToString("0.00", CultureInfo.InvariantCulture) : v.ToString("0.0", CultureInfo.InvariantCulture); }

        /// <summary>
        /// Every frame: the camera in use gets its distance. Studio's camera is driven by Cinemachine, which
        /// copies its lens (Studio's CameraControl.lensSettings) onto the camera each frame, so the distance
        /// goes into that lens; the camera itself is set too, so it shows straight away.
        /// </summary>
        private static float _lastWant = -1f;
        private static int _lastKey = -2, _nextCheck;
        private static System.Reflection.PropertyInfo _ctrlProp;

        /// <summary>
        /// Graphics 3.x has its own Near Clip (camera module). When it's on, Graphics checks the camera's near
        /// plane every frame, and if it differs from its own it writes its own back into the camera and into
        /// Studio's lens (which Cinemachine copies onto the camera before drawing). Two hooks keep a camera's own
        /// Clip: Graphics' writes carry ours instead (its far plane stays), and its every-frame check sees the
        /// value it expects, so it doesn't redo its camera work each frame. A camera left at the default keeps
        /// Graphics' Near Clip. Hooked from the plugin's Start, once Graphics is loaded.
        /// </summary>
        public static void PatchGraphics(HarmonyLib.Harmony harmony)
        {
            var type = Reflect.Type("HS2PostProcessing.Modules.CameraRendering");
            if (type == null) { StudioThemePlugin.Log.LogDebug("Culling distance: Graphics 3.x not found"); return; }
            var setClip = HarmonyLib.AccessTools.Method(type, "SetClip", new[] { typeof(Camera), typeof(float), typeof(float) });
            var update = HarmonyLib.AccessTools.GetDeclaredMethods(type).FirstOrDefault(m => m.Name == "Update" && m.GetParameters().Length == 1);
            _graphicsNear = HarmonyLib.AccessTools.Field(type, "_near");
            _paramValue = _graphicsNear != null ? HarmonyLib.AccessTools.Property(_graphicsNear.FieldType, "Value") : null;
            if (setClip == null) { StudioThemePlugin.Log.LogWarning("Culling distance: Graphics' SetClip not found; its Near Clip will win"); return; }
            harmony.Patch(setClip, prefix: new HarmonyLib.HarmonyMethod(typeof(CameraClip), nameof(BeforeGraphicsSetClip)));
            if (update != null && _paramValue != null)
                harmony.Patch(update, prefix: new HarmonyLib.HarmonyMethod(typeof(CameraClip), nameof(BeforeGraphicsUpdate)),
                    postfix: new HarmonyLib.HarmonyMethod(typeof(CameraClip), nameof(AfterGraphicsUpdate)));
            StudioThemePlugin.Log.LogInfo("Culling distance: kept over Graphics' Near Clip");
        }

        private static System.Reflection.FieldInfo _graphicsNear;
        private static System.Reflection.PropertyInfo _paramValue;

        /// <summary>Studio's camera, if it's this one, with a Clip of its own: that distance; otherwise -1.</summary>
        private static float OwnClipFor(Camera cam)
        {
            if (cam == null) return -1f;
            var main = _camera != null ? _camera : Camera.main;
            if (main != null && cam != main) return -1f;   // Studio's camera only, not reflection or effect cameras
            float want = Current;
            return Mathf.Abs(want - Default) < 1e-4f ? -1f : want;
        }

        private static void BeforeGraphicsSetClip(Camera __0, ref float __1)
        {
            try { float want = OwnClipFor(__0); if (want > 0f) __1 = want; } catch { }
        }

        private static Camera _swapped;

        /// <summary>Graphics' every-frame check compares the camera with its own Near Clip: show it that for the check.</summary>
        private static void BeforeGraphicsUpdate(object __instance, out float __state)
        {
            __state = -1f;
            try
            {
                var cam = _camera != null ? _camera : Camera.main;
                if (OwnClipFor(cam) <= 0f) return;
                float theirs = (float)_paramValue.GetValue(_graphicsNear.GetValue(__instance), null);
                if (theirs <= 0f) return;
                __state = cam.nearClipPlane;
                _swapped = cam;
                cam.nearClipPlane = theirs;
            }
            catch { __state = -1f; }
        }

        private static void AfterGraphicsUpdate(float __state)
        {
            if (__state <= 0f || _swapped == null) return;
            try { _swapped.nearClipPlane = __state; } catch { }
            _swapped = null;
        }

        public static void Apply()
        {
            // Every frame from the camera bar: the full check (reflection) only when the distance or the camera
            // changed, or every 10 frames in case Studio put its own back.
            float wantNow = Current;
            int keyNow = ActiveKey();
            if (wantNow == _lastWant && keyNow == _lastKey && Time.frameCount < _nextCheck) return;
            _lastWant = wantNow; _lastKey = keyNow; _nextCheck = Time.frameCount + 10;

            object ctrl = null;
            try
            {
                if (_ctrlProp == null) _ctrlProp = HarmonyLib.AccessTools.Property(typeof(Studio.Studio), "cameraCtrl");
                ctrl = _ctrlProp != null ? _ctrlProp.GetValue(Studio.Studio.Instance, null) : null;
            }
            catch { ctrl = null; }
            if (ctrl == null) return;

            if (_lensField == null || _lensField.DeclaringType == null || !_lensField.DeclaringType.IsInstanceOfType(ctrl))
            {
                _lensField = HarmonyLib.AccessTools.Field(ctrl.GetType(), "lensSettings");
                _nearField = _lensField != null ? HarmonyLib.AccessTools.Field(_lensField.FieldType, "NearClipPlane") : null;
                _camera = null;
            }
            if (_camera == null)
            {
                try { _camera = HarmonyLib.Traverse.Create(ctrl).Property("mainCmaera").GetValue<Camera>(); } catch { }
                if (_camera == null) { var c = ctrl as Component; if (c != null) _camera = c.GetComponent<Camera>(); }
                if (_camera == null) _camera = Camera.main;
            }

            object lens = _lensField != null && _nearField != null ? _lensField.GetValue(ctrl) : null;
            if (_default < 0f)
            {
                if (lens != null) _default = (float)_nearField.GetValue(lens);
                else if (_camera != null) _default = _camera.nearClipPlane;
                if (_default <= 0f) _default = 0.1f;
            }
            float want = Current;
            if (lens != null && Mathf.Abs((float)_nearField.GetValue(lens) - want) > 1e-5f)
            {
                _nearField.SetValue(lens, want);   // the boxed copy...
                _lensField.SetValue(ctrl, lens);   // ...back into Studio's camera control
                // Studio copies its lens into the state Cinemachine reads only when the field of view is set:
                // set it to what it is.
                try
                {
                    var fov = HarmonyLib.Traverse.Create(ctrl).Property("fieldOfView");
                    fov.SetValue(fov.GetValue<float>());
                }
                catch (System.Exception e) { if (!_fovWarned) { _fovWarned = true; StudioThemePlugin.Log.LogWarning("Culling distance: " + e.Message); } }
            }
            if (_camera != null && Mathf.Abs(_camera.nearClipPlane - want) > 1e-5f) _camera.nearClipPlane = want;
            // Studio's second camera (drawn with the main one) gets the same distance.
            if (_sub == null) { try { _sub = HarmonyLib.Traverse.Create(ctrl).Property("subCamera").GetValue<Camera>(); } catch { } }
            if (_sub != null && _sub != _camera && Mathf.Abs(_sub.nearClipPlane - want) > 1e-5f)
            {
                if (_subDefault < 0f) _subDefault = _sub.nearClipPlane;
                _sub.nearClipPlane = want;
            }
        }

        private static Camera _sub;
        private static float _subDefault = -1f;

        private static System.Reflection.FieldInfo _lensField, _nearField;
        private static bool _fovWarned;

        /// <summary>Theme off: Studio's own distance back.</summary>
        public static void Restore()
        {
            _lastWant = -1f;
            if (_default <= 0f) return;
            try
            {
                var ctrl = HarmonyLib.Traverse.Create(Studio.Studio.Instance).Property("cameraCtrl").GetValue();
                if (ctrl != null && _lensField != null && _nearField != null)
                {
                    var lens = _lensField.GetValue(ctrl);
                    _nearField.SetValue(lens, _default);
                    _lensField.SetValue(ctrl, lens);
                    var fov = HarmonyLib.Traverse.Create(ctrl).Property("fieldOfView");
                    fov.SetValue(fov.GetValue<float>());
                }
            }
            catch { }
            if (_camera != null) _camera.nearClipPlane = _default;
            if (_sub != null && _subDefault > 0f) _sub.nearClipPlane = _subDefault;
        }

        // ---------------------------------------------------------------- scene data

        public static void Clear()
        {
            ByCamera.Clear();
            BySlot.Clear();
            _free = -1f;
        }

        /// <summary>"free=0.5;12=1.2;30=0.05": camera object keys as saved in the scene.</summary>
        public static string Serialize()
        {
            if (_free <= 0f && ByCamera.Count == 0 && BySlot.Count == 0) return null;
            var parts = new List<string>();
            if (_free > 0f) parts.Add("free=" + _free.ToString("R", CultureInfo.InvariantCulture));
            parts.AddRange(ByCamera.Select(kv => kv.Key + "=" + kv.Value.ToString("R", CultureInfo.InvariantCulture)));
            parts.AddRange(BySlot.Select(kv => "s" + kv.Key + "=" + kv.Value.ToString("R", CultureInfo.InvariantCulture)));
            return string.Join(";", parts.ToArray());
        }

        /// <param name="remap">Saved camera key to the key it has now (imports renumber objects), or null if gone.</param>
        public static void Deserialize(string text, bool withFree, System.Func<int, int?> remap)
        {
            _lastWant = -1f;
            if (string.IsNullOrEmpty(text)) return;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                float v;
                if (eq <= 0 || !float.TryParse(part.Substring(eq + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue;
                var k = part.Substring(0, eq);
                int key;
                if (k == "free") { if (withFree) _free = Mathf.Clamp(v, Min, Max); }
                else if (k.Length > 1 && k[0] == 's' && int.TryParse(k.Substring(1), out key)) { if (withFree) BySlot[key] = v; }   // a slot's view (scene load only)
                else if (int.TryParse(k, out key))
                {
                    var now = remap(key);
                    if (now.HasValue) ByCamera[now.Value] = Mathf.Clamp(v, Min, Max);
                }
            }
        }
    }
}
