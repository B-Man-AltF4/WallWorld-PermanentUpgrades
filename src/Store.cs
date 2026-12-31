// Kept upgrades, one text file per profile in BepInEx/config/PermanentUpgrades/, and a second one for found gadgets.
// The game's own save is never touched.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;

namespace PermanentUpgrades
{
    internal static class Store
    {
        internal static string Dir = Path.Combine(Paths.ConfigPath, "PermanentUpgrades");
        internal static ProfileEntityContainer Profiles;
        private static string loadedPath;
        private static List<string> names = new List<string>();

        internal static string PathFor(ProfileEntity p)
        {
            string safe = string.Concat((p.Name ?? "").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            return Path.Combine(Dir, p.Id + "_" + safe + ".txt");
        }

        // Kept upgrades for the active profile, in purchase order; null when no profile is chosen.
        internal static List<string> Current()
        {
            ProfileEntity p = Profiles == null ? null : Profiles.ChooseEntity;
            if (p == null) return null;
            string path = PathFor(p);
            if (path != loadedPath)
            {
                names = File.Exists(path)
                    ? File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList()
                    : new List<string>();
                loadedPath = path;
            }
            return names;
        }

        internal static void Keep(IEnumerable<string> bought)
        {
            List<string> list = Current();
            if (list == null) return;
            foreach (string name in bought)
                if (!list.Contains(name)) list.Add(name);
            Write(loadedPath, list);
        }

        internal static void Write(string path, IEnumerable<string> lines)
        {
            Directory.CreateDirectory(Dir);
            string tmp = path + ".tmp";
            File.WriteAllLines(tmp, lines.ToArray());
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        internal static void Lose()
        {
            if (Current() != null) Forget(Profiles.ChooseEntity);
        }

        // A deleted profile must not pass anything to a new one in the same slot.
        internal static void ForgetProfile(ProfileEntity p)
        {
            Forget(p);
            SetAside(Gadgets.PathFor(p));
        }

        // Sets the file aside as .bak.
        private static void Forget(ProfileEntity p)
        {
            string path = PathFor(p);
            if (path == loadedPath) loadedPath = null;
            SetAside(path);
        }

        private static void SetAside(string path)
        {
            if (!File.Exists(path)) return;
            string bak = path + ".bak";
            if (File.Exists(bak)) File.Delete(bak);
            File.Move(path, bak);
        }
    }

    [HarmonyPatch(typeof(ProfileEntityContainer), MethodType.Constructor, new[] { typeof(ProfileEntity.Factory), typeof(ISaveRepository) })]
    internal static class ProfilesCreatedPatch
    {
        private static void Postfix(ProfileEntityContainer __instance) { Store.Profiles = __instance; }
    }

    [HarmonyPatch(typeof(ProfileEntityContainer), "RemoveProfile")]
    internal static class ProfileRemovedPatch
    {
        private static void Prefix(ProfileEntity profileEntity)
        {
            try { if (profileEntity != null) Store.ForgetProfile(profileEntity); }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
