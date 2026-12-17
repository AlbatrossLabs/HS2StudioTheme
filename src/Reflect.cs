using System;
using System.Collections.Generic;

namespace HS2StudioTheme
{
    /// <summary>Types of other plugins looked up by name, once (AccessTools.TypeByName scans every loaded type).</summary>
    internal static class Reflect
    {
        private static readonly Dictionary<string, Type> Cache = new Dictionary<string, Type>();

        public static Type Type(string name)
        {
            Type t;
            // A miss isn't kept: another plugin's assembly may not be loaded yet (Graphics loads after this one).
            if (!Cache.TryGetValue(name, out t)) { t = HarmonyLib.AccessTools.TypeByName(name); if (t != null) Cache[name] = t; }
            return t;
        }
    }
}
