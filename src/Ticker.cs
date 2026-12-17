using System.Collections.Generic;
using UnityEngine;

namespace HS2StudioTheme
{
    /// <summary>A themed piece that checks something once a frame (in LateUpdate time).</summary>
    internal interface ITick { void Tick(); }

    /// <summary>
    /// One LateUpdate for every themed button, label, slider, workspace row, text fitter and glass panel,
    /// in place of one per piece. Unity's call into each script every frame has a fixed cost of its own
    /// (and frame-time monitors such as FPS Counter wrap each call in their own timer), so a scene with
    /// 150 themed pieces paid that 150 times a frame. Pieces join in OnEnable and leave in OnDisable,
    /// exactly when Unity would have started and stopped calling their LateUpdate.
    /// </summary>
    internal sealed class Ticker : MonoBehaviour
    {
        private static Ticker _host;
        private static readonly List<ITick> Items = new List<ITick>(256);
        private static readonly Dictionary<ITick, int> Index = new Dictionary<ITick, int>(256);
        private static int _holes;
        private static readonly HashSet<System.Type> Failed = new HashSet<System.Type>();

        public static void Add(ITick item)
        {
            if (item == null || Index.ContainsKey(item)) return;
            Index[item] = Items.Count;
            Items.Add(item);
            if (_host == null)
            {
                var go = new GameObject("Studio Theme Ticker");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                _host = go.AddComponent<Ticker>();
            }
        }

        public static void Remove(ITick item)
        {
            int i;
            if (item == null || !Index.TryGetValue(item, out i)) return;
            Index.Remove(item);
            Items[i] = null;   // a hole, closed after this frame's pass (removing mid-pass is safe)
            _holes++;
        }

        private void LateUpdate()
        {
            // Pieces added during the pass are ticked from next frame, as Unity does for a new LateUpdate.
            int n = Items.Count;
            for (int i = 0; i < n; i++)
            {
                var item = Items[i];
                if (item == null) continue;
                try { item.Tick(); }
                catch (System.Exception e)
                {
                    // One bad piece mustn't stop the others (each had its own LateUpdate before).
                    if (Failed.Add(item.GetType()))
                        StudioThemePlugin.Log.LogWarning(item.GetType().Name + " failed in its frame check: " + e);
                }
            }
            if (_holes > 0) Compact();
        }

        private static void Compact()
        {
            int w = 0;
            for (int r = 0; r < Items.Count; r++)
            {
                var item = Items[r];
                if (item == null) continue;
                Items[w] = item;
                Index[item] = w;
                w++;
            }
            Items.RemoveRange(w, Items.Count - w);
            _holes = 0;
        }
    }
}
