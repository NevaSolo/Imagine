using System.Globalization;
using System.Text;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Règles du pseudo :
    ///   - 3 à 16 caractères : lettres (accents permis), chiffres, « _ » et « - » ; pas d'espace ;
    ///   - au moins une lettre ;
    ///   - ni nom réservé (Admin, noms des PNJ et des légendes...), ni grossièreté.
    ///
    /// 🌐 En multijoueur, le SERVEUR vérifiera en plus que le pseudo n'est pas déjà pris
    /// (et refera ces vérifications : on ne fait jamais confiance au client).
    /// </summary>
    public static class NameRules
    {
        public const int MinLength = 3;
        public const int MaxLength = 16;

        // Comparés sans accents ni majuscules.
        private static readonly string[] Reserved =
        {
            "admin", "administrateur", "moderateur", "modo", "mj", "gm", "staff", "support",
            "serveur", "server", "systeme", "system", "imagine", "aventurier", "inconnu",
            "elva", "marchande", "fenrir", "gardien", "golem", "loup",
        };

        // Interdits s'ils apparaissent N'IMPORTE OÙ dans le pseudo.
        private static readonly string[] BannedParts = { "connard", "salope", "encule", "putain", "hitler", "nazi" };
        // Interdits seulement comme pseudo entier (trop courts pour être cherchés partout).
        private static readonly string[] BannedWords = { "merde", "pute", "con", "bite" };

        /// <summary>Un texte libre (nom de clan, devise) contient-il un mot interdit ?</summary>
        public static bool IsOffensive(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string simple = Simplify(text);
            foreach (var p in BannedParts) if (simple.Contains(p)) return true;
            foreach (var word in text.Split(' ', '\'', '-', ',', '.', '!', '?'))
            {
                string w = Simplify(word);
                foreach (var b in BannedWords) if (w == b) return true;
            }
            return false;
        }

        /// <summary>Retourne null si le pseudo est valide, sinon le message d'erreur à afficher.</summary>
        public static string Validate(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Choisissez un pseudo.";
            if (name.Length < MinLength) return $"Le pseudo doit faire au moins {MinLength} caractères.";
            if (name.Length > MaxLength) return $"Le pseudo doit faire au plus {MaxLength} caractères.";

            bool hasLetter = false;
            foreach (char c in name)
            {
                if (char.IsLetter(c)) { hasLetter = true; continue; }
                if (char.IsDigit(c) || c == '_' || c == '-') continue;
                return c == ' ' ? "Les espaces ne sont pas autorisés." : $"Caractère interdit : « {c} ».";
            }
            if (!hasLetter) return "Le pseudo doit contenir au moins une lettre.";

            string simple = Simplify(name);
            foreach (var r in Reserved) if (simple == r) return "Ce nom est réservé.";
            foreach (var w in BannedWords) if (simple == w) return "Ce pseudo n'est pas autorisé.";
            foreach (var p in BannedParts) if (simple.Contains(p)) return "Ce pseudo n'est pas autorisé.";
            return null;
        }

        /// <summary>Un pseudo au hasard, dans le style de la race (ex : « Durgrim », « Syllith »).</summary>
        public static string RandomName(RaceData race)
        {
            string[] pre = race != null && race.namePrefixes != null && race.namePrefixes.Length > 0 ? race.namePrefixes : new[] { "Al", "Ber" };
            string[] suf = race != null && race.nameSuffixes != null && race.nameSuffixes.Length > 0 ? race.nameSuffixes : new[] { "ric", "an" };

            for (int attempt = 0; attempt < 20; attempt++)
            {
                string name = pre[Random.Range(0, pre.Length)] + suf[Random.Range(0, suf.Length)];
                if (Random.value < 0.25f) name += suf[Random.Range(0, suf.Length)];
                if (Validate(name) == null) return name;
            }
            return "Voyageur" + Random.Range(10, 99);
        }

        /// <summary>Minuscules, sans accents, sans « _ » ni « - » (« Fén_rir » → « fenrir »).</summary>
        private static string Simplify(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (c == '_' || c == '-') continue;
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }
    }
}
