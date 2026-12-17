using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Bulles de dialogue au-dessus d'un PNJ (dessinées par GameHUD).
    /// Les répliques viennent de modèles de phrases (NPCLines) : pas besoin d'IA.
    /// </summary>
    public class NPCSpeech : MonoBehaviour
    {
        public static readonly List<NPCSpeech> All = new List<NPCSpeech>();

        [Tooltip("Hauteur de la bulle au-dessus des pieds du PNJ.")]
        public float bubbleHeight = 2.15f;

        public string Text { get; private set; }
        public bool IsTalking => !string.IsNullOrEmpty(Text) && Time.time < until;

        // Cherché au premier besoin : ce composant peut être ajouté AVANT le cerveau du PNJ.
        public NPCAgent Agent => agent != null ? agent : (agent = GetComponent<NPCAgent>());

        private NPCAgent agent;
        private float until;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        /// <summary>Affiche une réplique. La durée s'adapte à la longueur du texte si elle n'est pas donnée.</summary>
        public void Say(string text, float seconds = -1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            Text = text;
            until = Time.time + (seconds > 0f ? seconds : Mathf.Clamp(1.5f + text.Length * 0.06f, 2.5f, 7f));
        }

        public void Stop() => until = 0f;
    }
}
