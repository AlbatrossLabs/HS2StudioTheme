using HarmonyLib;

namespace HS2StudioTheme
{
    /// <summary>
    /// Studio gives a light's workspace row no eye at all, and its show / hide does nothing for a light
    /// (OnVisible is empty and isn't even hooked up, so hiding the folder a light is in left it on too).
    /// With this, a light's row gets the eye like every other object, and a hidden light (or one in a
    /// hidden folder) is off. Its own "Enable" (in the light's panel, saved with the scene) is left as it
    /// is: the light shines only when it's enabled and shown. The eye's state is saved with the scene the
    /// way Studio saves it for items (older Studio and scenes without it: shown).
    /// </summary>
    internal static class LightEye
    {
        public static void Patch(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(Studio.OCILight), "OnVisible"),
                postfix: new HarmonyMethod(typeof(LightEye), nameof(AfterVisible)));
            harmony.Patch(AccessTools.Method(typeof(Studio.OCILight), "SetEnable"),
                postfix: new HarmonyMethod(typeof(LightEye), nameof(AfterEnable)));
            harmony.Patch(AccessTools.Method(typeof(Studio.AddObjectLight), "Load", new[] {
                    typeof(Studio.OILightInfo), typeof(Studio.ObjectCtrlInfo), typeof(Studio.TreeNodeObject), typeof(bool), typeof(int) }),
                postfix: new HarmonyMethod(typeof(LightEye), nameof(AfterLoad)));
            StudioThemePlugin.LightsFollowEye.SettingChanged += (s, e) => SyncAll();
        }

        private static void AfterLoad(Studio.OCILight __result)
        {
            try { Wire(__result, true); } catch { }
        }

        private static void AfterVisible(Studio.OCILight __instance, bool _visible)
        {
            try
            {
                // Studio passes what the light should look like (false inside a hidden folder too); its own
                // eye is the node's flag, which is what's saved.
                var node = __instance.treeNodeObject;
                if (node != null && __instance.lightInfo != null) __instance.lightInfo.visible = node.visible;
                Sync(__instance, _visible);
            }
            catch { }
        }

        private static void AfterEnable(Studio.OCILight __instance)
        {
            try { Sync(__instance, Shown(__instance)); } catch { }
        }

        /// <summary>Give the light's row its eye and hook it up (or take the eye away when the setting is off).</summary>
        private static void Wire(Studio.OCILight l, bool fromScene)
        {
            var node = l != null ? l.treeNodeObject : null;
            if (node == null) return;
            if (StudioThemePlugin.LightsFollowEye.Value)
            {
                if (node.onVisible == null) node.onVisible = l.OnVisible;
                node.enableVisible = true;
                if (fromScene && l.lightInfo != null && !l.lightInfo.visible && node.visible) node.visible = false;
            }
            else
            {
                // No eye to switch it back with, so a light hidden by its eye comes back first.
                if (!node.visible) node.visible = true;
                node.enableVisible = false;
            }
            Sync(l, Shown(l));
        }

        /// <summary>Its own eye and every folder above it open.</summary>
        private static bool Shown(Studio.OCILight l)
        {
            for (var n = l.treeNodeObject; n != null; n = n.parent)
                if (!n.visible) return false;
            return true;
        }

        private static void Sync(Studio.OCILight l, bool shown)
        {
            if (l == null || l.lightInfo == null) return;
            var light = l.light;
            if (light == null) return;
            bool on = l.lightInfo.enable && (shown || !StudioThemePlugin.LightsFollowEye.Value);
            if (light.enabled != on) light.enabled = on;
        }

        private static void SyncAll()
        {
            var studio = Studio.Studio.Instance;
            if (studio == null || studio.dicObjectCtrl == null) return;
            foreach (var oci in studio.dicObjectCtrl.Values)
            {
                var l = oci as Studio.OCILight;
                if (l != null) { try { Wire(l, false); } catch { } }
            }
        }
    }
}
