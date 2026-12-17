using System.Collections;
using HarmonyLib;

namespace HS2StudioTheme
{
    /// <summary>
    /// MoarCamz's numbered buttons (and its next / previous camera keys) load and save views with
    /// MoarCamzData.Load / Save, not Studio's StudioScene.OnClickLoadCamera / OnClickSaveCamera, so the theme
    /// didn't hear about them: every view shared the free camera's Graphics preset and culling distance.
    /// The view's number is its place in MoarCamzPlugin.MoarCamz (the same as Studio's slot number). MoarCamz's
    /// scene save and load also call Save / Load, on a copy that isn't in that list, which is ignored here.
    /// </summary>
    internal static class MoarCamzSlotHooks
    {
        public static void Patch(Harmony harmony)
        {
            var type = Reflect.Type("MoarCamz.MoarCamzData");
            if (type == null) return;
            var load = AccessTools.Method(type, "Load", new[] { typeof(bool) });
            var save = AccessTools.Method(type, "Save", new System.Type[0]);
            if (load != null)
                harmony.Patch(load, new HarmonyMethod(typeof(MoarCamzSlotHooks), nameof(Loading)), new HarmonyMethod(typeof(MoarCamzSlotHooks), nameof(Loaded)));
            if (save != null)
                harmony.Patch(save, postfix: new HarmonyMethod(typeof(MoarCamzSlotHooks), nameof(Saved)));
            StudioThemePlugin.Log.LogDebug("MoarCamz views hooked: " + (load != null) + " / " + (save != null));
        }

        private static int IndexOf(object data)
        {
            try
            {
                var plugin = Traverse.CreateWithType("MoarCamz.MoarCamzPlugin").Property("Instance").GetValue();
                var list = plugin != null ? Traverse.Create(plugin).Property("MoarCamz").GetValue() as IList : null;
                return list != null ? list.IndexOf(data) : -1;
            }
            catch { return -1; }
        }

        private static void Loading(object __instance)
        {
            if (IndexOf(__instance) >= 0) CameraPresets.SlotLoading();
        }

        private static void Loaded(object __instance)
        {
            int no = IndexOf(__instance);
            if (no < 0) return;
            try { CameraClip.LoadSlot(no); } catch (System.Exception) { }
            try { CameraPresets.LoadSlot(no); } catch (System.Exception e) { StudioThemePlugin.Log.LogDebug("Camera preset: " + e.Message); }
        }

        private static void Saved(object __instance)
        {
            int no = IndexOf(__instance);
            if (no < 0) return;
            try { CameraClip.SaveSlot(no); } catch (System.Exception) { }
            try { CameraPresets.SaveSlot(no); } catch (System.Exception) { }
        }
    }
}
