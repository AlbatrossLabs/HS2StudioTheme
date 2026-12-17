using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace HS2StudioTheme
{
    /// <summary>Which objects show their FK / IK orbs (Studio shows them on every object with FK / IK on).</summary>
    public enum OrbMode
    {
        [Description("Every object (Studio)")] All,
        [Description("Selected objects only")] SelectedOnly,
        [Description("No item orbs")] NoItemFK,   // (name kept: it's what config files hold)
    }

    /// <summary>Handles ObjectMap puts on every piece of the map (the white dots over floors and furniture).</summary>
    public enum MapHandleMode
    {
        [Description("Shown (ObjectMap)")] Shown,
        [Description("Selected only")] SelectedOnly,
        [Description("Hidden")] Hidden,
    }

    /// <summary>
    /// Hides the FK / IK orbs of objects that aren't selected, or every item's FK orbs. Only the orbs'
    /// "visible" flag is used, which Studio leaves alone for these (it hides a hidden object's orbs with
    /// a separate flag), so nothing about the pose or the scene changes and nothing is saved.
    /// Items' centre spheres (the white ball Studio draws on every item while the axis centre is shown)
    /// go with them: the centre object is switched off, which Studio only sets when the item is made;
    /// Studio's own axis-centre button works on the sphere's renderer, so the two don't fight.
    /// Runs when the selection or the objects change, plus a slow pass for a replaced character.
    /// </summary>
    internal static class GuideOrbs
    {
        private static int _sig = int.MinValue;
        private static readonly HashSet<Studio.ObjectCtrlInfo> Selected = new HashSet<Studio.ObjectCtrlInfo>();

        public static void Update()
        {
            int frame = Time.frameCount;
            if (frame % 6 != 0) return;
            var studio = Studio.Studio.Instance;
            if (studio == null || studio.dicObjectCtrl == null || studio.treeNodeCtrl == null) return;

            var mode = StudioThemePlugin.Enabled.Value ? StudioThemePlugin.FkOrbs.Value : OrbMode.All;
            var mapMode = StudioThemePlugin.Enabled.Value ? StudioThemePlugin.MapHandles.Value : MapHandleMode.Shown;
            var map = MapObjects();
            int mapCount = map != null ? map.Count : 0;
            int sig = ((int)mode * 7919 + (int)mapMode * 104729 + studio.dicObjectCtrl.Count) * 31 + mapCount;
            Selected.Clear();
            if (mode == OrbMode.SelectedOnly || mapMode == MapHandleMode.SelectedOnly)
            {
                var sel = studio.treeNodeCtrl.selectObjectCtrl;
                if (sel != null)
                    foreach (var o in sel)
                        if (o != null && Selected.Add(o)) sig = sig * 31 + o.GetHashCode();
            }
            bool slow = frame % 120 == 0;   // a character replaced in place has new orbs, all showing
            if (sig == _sig && !slow) return;
            if (sig == _sig && mode == OrbMode.All && mapMode == MapHandleMode.Shown) return;   // nothing hidden
            _sig = sig;

            if (mapCount != _mapCount || !ReferenceEquals(map, _mapSeen)) RefreshMapSet(map);

            foreach (var oci in studio.dicObjectCtrl.Values)
            {
                if (MapSet.Contains(oci))
                {
                    // ObjectMap's map pieces: their own setting, whatever the orbs setting says.
                    bool showMap = mapMode == MapHandleMode.Shown || mapMode == MapHandleMode.SelectedOnly && Selected.Contains(oci);
                    // The dot is the handle's select sphere (shown on every handle that isn't selected),
                    // so the whole handle is hidden; a hidden handle can't be clicked either.
                    Set(oci.guideObject, showMap);
                    SetMapCentre(oci.guideObject, true);   // puts back centres 0.18.5 switched off
                    var mapItem = oci as Studio.OCIItem;
                    if (mapItem != null && mapItem.listBones != null) foreach (var b in mapItem.listBones) if (b != null) Set(b.guideObject, showMap);
                    continue;
                }
                var chara = oci as Studio.OCIChar;
                if (chara != null)
                {
                    bool show = mode != OrbMode.SelectedOnly || Selected.Contains(oci);
                    if (chara.listBones != null) foreach (var b in chara.listBones) if (b != null) Set(b.guideObject, show);
                    if (chara.listIKTarget != null) foreach (var ik in chara.listIKTarget) if (ik != null) Set(ik.guideObject, show);
                    continue;
                }
                var item = oci as Studio.OCIItem;
                if (item != null)
                {
                    bool show = mode == OrbMode.All || mode == OrbMode.SelectedOnly && Selected.Contains(oci);
                    if (item.listBones != null) foreach (var b in item.listBones) if (b != null) Set(b.guideObject, show);
                    SetCentre(item.guideObject, show);
                }
            }
        }

        private static void Set(Studio.GuideObject g, bool show)
        {
            if (g != null && g.visible != show) g.visible = show;
        }

        // ---- ObjectMap ----------------------------------------------------------------------------

        private static readonly HashSet<Studio.ObjectCtrlInfo> MapSet = new HashSet<Studio.ObjectCtrlInfo>();
        private static readonly HashSet<GameObject> HiddenMapCentres = new HashSet<GameObject>();
        private static System.Reflection.FieldInfo _mapField;
        private static bool _mapLooked;
        private static int _mapCount = -1;
        private static object _mapSeen;

        /// <summary>ObjectMap's own list of the Studio objects it made for the map (null without ObjectMap).</summary>
        private static System.Collections.IDictionary MapObjects()
        {
            if (!_mapLooked)
            {
                _mapLooked = true;
                var t = Reflect.Type("Core.ObjectMap.ObjectMap");
                if (t != null) _mapField = HarmonyLib.AccessTools.Field(t, "MapObjects");
            }
            if (_mapField == null) return null;
            try { return _mapField.GetValue(null) as System.Collections.IDictionary; }
            catch { return null; }
        }

        private static void RefreshMapSet(System.Collections.IDictionary map)
        {
            MapSet.Clear();
            _mapCount = map != null ? map.Count : 0;
            _mapSeen = map;
            if (map == null) return;
            foreach (var v in map.Values)
            {
                var oci = v as Studio.ObjectCtrlInfo;
                if (oci != null) MapSet.Add(oci);
            }
            HiddenMapCentres.RemoveWhere(go => go == null);
        }

        /// <summary>Shows again only the centre spheres an earlier build hid.</summary>
        private static void SetMapCentre(Studio.GuideObject g, bool show)
        {
            if (g == null) return;
            var c = g.objCenter;
            if (c == null) return;
            if (!show)
            {
                if (c.activeSelf) { c.SetActive(false); HiddenMapCentres.Add(c); }
            }
            else if (HiddenMapCentres.Remove(c) && !c.activeSelf) c.SetActive(true);
        }

        private static void SetCentre(Studio.GuideObject g, bool show)
        {
            if (g == null) return;
            var c = g.objCenter;
            if (c != null && c.activeSelf != show) c.SetActive(show);
        }
    }
}
