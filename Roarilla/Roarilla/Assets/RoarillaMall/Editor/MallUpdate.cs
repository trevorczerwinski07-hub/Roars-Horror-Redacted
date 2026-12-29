using System.IO;
using UnityEditor;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>When new Roarilla files have finished loading, offers to rebuild the mall with them. After a build, says in the Console whether anything is missing.</summary>
    [InitializeOnLoad]
    public static class MallUpdate
    {
        const string Asked = "Roarilla.AskedFor";
        static MallUpdate() { EditorApplication.update += Wait; }
        static bool Old() { return !File.Exists(MallBuilder.Stamp) || File.ReadAllText(MallBuilder.Stamp).Trim() != MallBuilder.Version; }

        static void Wait()
        {
            if (Application.isBatchMode) { EditorApplication.update -= Wait; return; } if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= Wait; if (!Old() || SessionState.GetString(Asked, "") == MallBuilder.Version) return; SessionState.SetString(Asked, MallBuilder.Version);
            if (EditorUtility.DisplayDialog("Roarilla update is ready", "The new files have loaded. Build the mall now to put them in your game? It takes a minute or so.", "Build now", "Later")) EditorApplication.delayCall += MallBuilder.Build;
        }

        /// <summary>Goes through the scene and lists every sound and monster, so a missing one is easy to spot.</summary>
        public static void Check()
        {
            var tall = Object.FindAnyObjectByType<TallManMonster>(); var crawler = Object.FindAnyObjectByType<CrawlerMonster>(); var worker = Object.FindAnyObjectByType<WorkerMonster>(); var tunes = Object.FindAnyObjectByType<CinemaMusic>(); string s = "", bad = "";
            void Line(string what, AudioClip c) { if (c == null) bad += "\n   MISSING: " + what; else s += "\n   " + what + ": " + c.name; }
            if (tall == null) bad += "\n   MISSING: the tall man"; else Line("Tall man chase", tall.music); if (crawler == null) bad += "\n   MISSING: the crawler"; else Line("Crawler chase", crawler.music); if (worker == null) bad += "\n   MISSING: the counter worker"; else Line("Counter worker chase", worker.music);
            if (tunes == null) bad += "\n   MISSING: the cinema music"; else { Line("Cinema, lights on", tunes.lightsOn); Line("Cinema, lights off", tunes.lightsOff); Line("Underground", tunes.fromBelow); }
            if (bad == "") Debug.Log("All three monsters and all the music are in place:" + s); else Debug.LogError("Something did not make it into the scene:" + bad);
        }
    }
}
