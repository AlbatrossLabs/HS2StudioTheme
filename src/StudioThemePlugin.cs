using System.Collections;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HS2StudioTheme
{
    /// <summary>
    /// Restyles Studio's main menu (add / anim / sound / system) and the list each one opens, in an
    /// Apple-style look: tinted glass panels, rounded rows, line icons and the system font.
    /// Nothing is moved or replaced: the game's own buttons, panels and click handlers are restyled in
    /// place, and turning the theme off puts every original sprite, colour and transition back.
    /// </summary>
    [BepInPlugin(GUID, PluginName, Version)]
    [BepInDependency("marco.kkapi", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInProcess("StudioNEOV2")]
    public class StudioThemePlugin : BaseUnityPlugin
    {
        public const string GUID = "com.albatrosslabs.hs2.studiotheme";
        public const string PluginName = "Studio Theme";
        public const string Version = "1.0.0";

        internal static StudioThemePlugin Instance;
        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<Color> Accent;
        internal static ConfigEntry<float> GlassOpacity;
        internal static ConfigEntry<bool> MenuLabels;
        internal static ConfigEntry<string> FontName;
        internal static ConfigEntry<Vector2> WorkspaceSize;
        internal static ConfigEntry<string> ToolbarLayout;
        internal static ConfigEntry<OrbMode> FkOrbs;
        internal static ConfigEntry<MapHandleMode> MapHandles;
        internal static ConfigEntry<bool> LightsFollowEye;
        internal static ConfigEntry<bool> FkPresetOnStart, FkPresetNow, CharacterMenu, ThemePlugins, FreezeOnPose, ToolbarGrid, LogPerformance;

        private Studio.RootButtonCtrl _root;
        private readonly MainMenuTheme _theme = new MainMenuTheme();

        private Harmony _harmony;

        /// <summary>After every plugin has loaded: Graphics loads after this one, so it's hooked here.</summary>
        private void Start()
        {
            if (_harmony == null) return;
            try { CameraClip.PatchGraphics(_harmony); }
            catch (System.Exception e) { Log.LogWarning("Couldn't keep the culling distance over Graphics' Near Clip: " + e.Message); }
        }

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            Enabled = Config.Bind("General", "Enabled", true,
                "Use the theme. Off puts Studio's original look back straight away.");
            Accent = Config.Bind("Look", "Accent colour", Palette.AppleBlue,
                "Colour of the selected button and row. Apple blue is 0A84FF; Albatross mint is 6EE7B7.");
            GlassOpacity = Config.Bind("Look", "Glass opacity", 0.86f,
                new ConfigDescription("How solid the panels are. Lower lets more of the scene show through; higher reads better over bright scenes.",
                    new AcceptableValueRange<float>(0.5f, 1f)));
            MenuLabels = Config.Bind("Look", "Labels under menu icons", true,
                "Show Add / Anim / Sound / System under the main menu icons.");
            FontName = Config.Bind("Look", "Font", "Segoe UI",
                "A font installed in Windows. Nothing is bundled: Japanese text falls back to Yu Gothic UI or Meiryo.");

            WorkspaceSize = Config.Bind("Layout", "Workspace custom size", Vector2.zero,
                "Size of the workspace list, set by dragging its corner grip. 0, 0 = as wide as the show/hide switches, Studio's height.");

            ToolbarLayout = Config.Bind("Layout", "Toolbar folders", "",
                "Order and folders of the tool buttons at the bottom left, set by dragging them (drop one on another to make a folder). Empty = Studio's layout.");
            ToolbarGrid = Config.Bind("Layout", "Toolbar grid at the left", false,
                "Off: the tool buttons keep the places they already have (KKAPI's, including any you set) and can be dragged anywhere on screen. On: they stay in a tidy grid at the left that stops one row above the gizmo panel.");
            FkPresetOnStart = Config.Bind("Studio", "Colour-coded FK nodes", true,
                "While Studio's character FK colours are still its factory white, give each part its own colour: " +
                "left hand blue, right hand red, body yellow, head and neck orange, hair purple, chest pink, skirt cyan.");
            FkPresetNow = Config.Bind("Studio", "Apply FK colours now", false,
                "Tick to set the colour-coded FK colours now, even if you changed them in System > Config (it unticks itself).");
            FkPresetNow.SettingChanged += (s, e) =>
            {
                if (!FkPresetNow.Value) return;
                FkColours.Apply();
                FkPresetNow.Value = false;
            };
            CharacterMenu = Config.Bind("Studio", "Right-click character menu", true,
                "Right-click a character in the scene (without dragging) for a menu: select, focus, show / hide, open their panels, FK / IK, clothing, duplicate, delete.");

            FreezeOnPose = Config.Bind("Studio", "Freeze the animation when a pose is loaded", true,
                "A pose puts the character on its saved animation at the saved moment, and the animation would play on from there (moving whatever the pose doesn't hold with FK / IK). On: the animation is paused at that moment (speed 0). Works for Studio's Pose list, Studio Browser and Pose Tools.");
            FkOrbs = Config.Bind("Studio", "FK and IK orbs", OrbMode.All,
                "Which objects show their FK / IK orbs. Every object (Studio): all of them. Selected objects only: just what's selected in the workspace (select a character or item to pose it). No item orbs: characters as Studio has them, items' FK orbs and centre spheres hidden. Selected objects only also hides the centre spheres of items that aren't selected. Only the orbs are hidden: poses and the scene are unchanged.");
            MapHandles = Config.Bind("Studio", "Map object handles", MapHandleMode.Shown,
                "The white dots ObjectMap puts on every piece of the map (floor tiles, furniture, lamps), which make the map's parts selectable. Shown: as ObjectMap has them. Selected only: a piece's dot shows while it's selected (pick it in the workspace). Hidden: none. Needs ObjectMap; nothing else changes.");
            LightsFollowEye = Config.Bind("Studio", "Hidden lights are off", true,
                "Hiding a light in the workspace (its eye switch) turns it off; showing it turns it back on. Studio's switch does nothing for lights. The light's own Enable setting is kept as it is.");
            ThemePlugins = Config.Bind("Look", "Theme other plugin panels", true,
                "Give controls other plugins add to Studio's panels later (FK & IK, extra Joint rows...) the same look. Takes effect on the next start or theme toggle.");

            Enabled.SettingChanged += (s, e) => Reapply();
            ToolbarGrid.SettingChanged += (s, e) => Reapply();
            LogPerformance = Config.Bind("Debug", "Log performance", false,
                "Times the theme's per-frame work and writes the heaviest parts to the log (BepInEx console / output_log.txt) every 5 seconds. For bug reports; leave off otherwise.");
            LogPerformance.SettingChanged += (s, e) => Perf.Set(LogPerformance.Value);
            GlassOpacity.SettingChanged += (s, e) => { Sprites.Clear(); Reapply(); };
            MenuLabels.SettingChanged += (s, e) => Reapply();
            FontName.SettingChanged += (s, e) => { Fonts.Clear(); Reapply(); };
            Accent.SettingChanged += (s, e) => { Sprites.Clear(); Reapply(); };   // check boxes bake the accent in

            var harmony = Harmony.CreateAndPatchAll(typeof(Hooks), GUID);
            if (LogPerformance.Value) Perf.Set(true);
            try { KkapiMenu.Patch(harmony); }
            catch (System.Exception e) { Log.LogDebug("KKAPI's workspace menu not merged: " + e.Message); }
            _harmony = harmony;
            try { LightEye.Patch(harmony); }
            catch (System.Exception e) { Log.LogWarning("Hidden lights won't turn off: " + e.Message); }
            try { MoarCamzSlotHooks.Patch(harmony); }
            catch (System.Exception e) { Log.LogWarning("Couldn't hook MoarCamz's camera views: " + e.Message); }

            // Cameras' clip distances are saved in the scene through KKAPI (when it's there).
            try { RegisterSceneData(); }
            catch (System.Exception e) { Log.LogWarning("Clip distances won't be saved with scenes (KKAPI not found): " + e.Message); }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void RegisterSceneData()
        {
            ClipSceneData.Register();
        }

        /// <summary>Called once Studio's main menu has started.</summary>
        internal void OnRootStarted(Studio.RootButtonCtrl root)
        {
            _root = root;
            StartCoroutine(ApplyLater());
        }

        private IEnumerator ApplyLater()
        {
            // Let the game's own layout pass (AutoLayoutCtrl runs at the end of the first frame) and
            // other plugins' extra rows settle before restyling.
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return null;
            Reapply();
            if (FkPresetOnStart.Value)
            {
                try { FkColours.ApplyIfFactory(); }
                catch (System.Exception e) { Log.LogWarning("Couldn't set FK colours: " + e.Message); }
            }
        }

        private float _nextHealthCheck;
        private bool _orbsReported;
        private int _heals;

        /// <summary>
        /// Some set-ups destroy the theme's generated pictures after Studio starts (a texture clean-up in
        /// another plugin, it seems), which leaves the glass flat white until the theme is turned off and on.
        /// Every two seconds: if any of them is gone, make them again and re-apply, as the toggle does.
        /// </summary>
        private void Update()
        {
            try { GuideOrbs.Update(); }
            catch (System.Exception e) { if (!_orbsReported) { _orbsReported = true; Log.LogWarning("FK / IK orbs: " + e); } }
            if (_root == null || !Enabled.Value || Time.unscaledTime < _nextHealthCheck) return;
            _nextHealthCheck = Time.unscaledTime + 2f;
            if (!Sprites.AnyDestroyed()) return;
            if (_heals >= 10) return;   // something keeps destroying them: don't loop forever
            _heals++;
            Log.LogWarning("Something destroyed the theme's pictures (" + _heals + "): making them again and re-applying");
            Sprites.DropDestroyed();
            Reapply();
        }

        /// <summary>
        /// Off and on again (a layout setting changed, or the pictures were repaired). The theme's parts are
        /// destroyed at the end of the frame, so putting it back in the same frame found them still there and
        /// skipped those controls, which then came back plain: it goes back on a frame later.
        /// </summary>
        private void Reapply()
        {
            _theme.Remove();
            if (_reapplying != null) StopCoroutine(_reapplying);
            _reapplying = StartCoroutine(ApplyNextFrame());
        }

        private Coroutine _reapplying;

        private System.Collections.IEnumerator ApplyNextFrame()
        {
            yield return null;
            _reapplying = null;
            if (!Enabled.Value || _root == null) yield break;
            try { _theme.Apply(_root); }
            catch (System.Exception e)
            {
                Log.LogError("Couldn't apply the theme, putting the original look back: " + e);
                _theme.Remove();
            }
        }

        private bool _quitting;

        private void OnApplicationQuit() { _quitting = true; }

        private void OnDestroy()
        {
            // Quitting: Studio's objects are already being destroyed, so putting the old look back only fills
            // the log with ~300 "Restore step failed" lines. Nothing needs restoring on the way out.
            if (_quitting) return;
            _theme.Remove();
        }
    }
}
