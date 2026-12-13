using SomniumSpace.Bridge;
using System;

namespace Vulps22.Test.GardenCreator.Persistence
{
    /// <summary>Somnium's per-player local storage, copied from Grow a Garden: the only file that names SomniumBridge.LocalStorage. Nothing here throws; a failure is logged once and the caller carries on.</summary>
    public static class StorageBridge
    {
        /// <summary>Whether storage has thrown yet this session. Latched, never reset.</summary>
        public static bool HasFailed { get; private set; }

        /// <summary>Whether anything is stored under this key. False if storage has already failed.</summary>
        public static bool Exists(string key, string context)
        {
            if (HasFailed) return false;

            try
            {
                return SomniumBridge.LocalStorage.JsonExists(key);
            }
            catch (Exception e)
            {
                Fail("Exists", key, context, e);
                return false;
            }
        }

        /// <summary>What is stored under this key, or null: nothing there, or storage failed.</summary>
        public static T Read<T>(string key, string context) where T : class, new()
        {
            if (HasFailed) return null;

            try
            {
                return SomniumBridge.LocalStorage.ReadJson<T>(key);
            }
            catch (Exception e)
            {
                Fail("Read", key, context, e);
                return null;
            }
        }

        /// <summary>Stores a value under this key. Returns false if it did not persist.</summary>
        public static bool Write<T>(string key, T value, string context)
        {
            if (HasFailed) return false;

            try
            {
                SomniumBridge.LocalStorage.WriteJson(key, value);
                return true;
            }
            catch (Exception e)
            {
                Fail("Write", key, context, e);
                return false;
            }
        }

        private static void Fail(string op, string key, string context, Exception e)
        {
            HasFailed = true;
            Logger.Error($"{op}() '{context}' — LocalStorage '{key}' failed; nothing will persist this " +
                         $"session: {e.GetType().Name}: {e.Message}");
        }
    }
}
