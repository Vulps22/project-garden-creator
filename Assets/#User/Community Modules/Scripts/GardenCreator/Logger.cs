using System.Runtime.CompilerServices;
using Fusion;
using UnityEngine;

namespace Vulps.GardenCreator
{
    /// <summary>The world's one way to write to the client log: every line carries the name given to BeginSession, one line per thing that happened once.</summary>
    public static class Logger
    {
        /// <summary>Raised by one after every upload by BuildNumberBump (Editor), so the log says which build is running.</summary>
        public const int BUILD = 10;

        private static string _name = "GardenCreator";
        private static bool _sessionAnnounced;

        /// <summary>Names every line, prints the session banner once per run, and the room on every join; called on every scene load.</summary>
        public static void BeginSession(string name)
        {
            _name = name;
            SceneNetworking.OnLocalPlayerJoined -= AnnounceRoom;
            SceneNetworking.OnLocalPlayerJoined += AnnounceRoom;
            if (_sessionAnnounced) return;
            _sessionAnnounced = true;
            Write("INFO ", $"Logging Session Started {System.DateTime.Now:yyyy-MM-dd HH:mm:ss} build {BUILD}");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Log(string message) => Write("LOG  ", message);

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Info(string message) => Write("INFO ", message);

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Warn(string message) => Write("WARN ", message);

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Error(string message) => Write("ERROR", message);

        private static void AnnounceRoom()
        {
            SessionInfo session = SceneNetworking.NetworkRunnerRef == null ? null : SceneNetworking.NetworkRunnerRef.SessionInfo;
            if (session == null || !session.IsValid)
            {
                Write("INFO ", $"Logging Session room unknown (no valid SessionInfo) build {BUILD}");
                return;
            }
            Write("INFO ", $"Logging Session room '{session.Name}' region {session.Region} visible {session.IsVisible} open {session.IsOpen} players {session.PlayerCount}/{session.MaxPlayers} build {BUILD}");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Write(string level, string message)
        {
            LogOption option = level == "ERROR" ? LogOption.None : LogOption.NoStacktrace;
            Debug.LogFormat(UnityEngine.LogType.Log, option, null, "{0}", $"[{_name}] [{level}] {message}");
        }
    }
}
