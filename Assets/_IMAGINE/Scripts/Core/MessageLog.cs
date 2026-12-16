using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Petit journal de messages affiché en bas à gauche de l'écran ("+3 Bois", "Loup vaincu !"...).
    /// N'importe quel script peut écrire : MessageLog.Add("Bonjour");
    /// </summary>
    public static class MessageLog
    {
        public struct Entry
        {
            public string text;
            public Color color;
            public float time;
        }

        private const int MaxEntries = 8;
        private static readonly List<Entry> entries = new List<Entry>();

        public static IReadOnlyList<Entry> Entries => entries;

        public static void Add(string text) => Add(text, Color.white);

        public static void Add(string text, Color color)
        {
            entries.Add(new Entry { text = text, color = color, time = Time.time });
            if (entries.Count > MaxEntries) entries.RemoveAt(0);
            Debug.Log("[IMAGINE] " + text);
        }

        // Vide le journal à chaque lancement du jeu (même si le "Domain Reload" est désactivé).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => entries.Clear();

        // Couleurs pratiques
        public static readonly Color Good = new Color(0.55f, 1f, 0.55f);
        public static readonly Color Warning = new Color(1f, 0.75f, 0.3f);
        public static readonly Color Bad = new Color(1f, 0.4f, 0.4f);
    }
}
