using System.Collections;

namespace Imagine
{
    /// <summary>
    /// Une activité qu'un PNJ peut choisir : dormir, tenir l'étal, manger, voyager, fuir...
    ///
    /// Le PNJ ne suit pas un script : toutes les secondes environ, il donne une NOTE (Score) à chaque
    /// activité selon ses besoins, l'heure, sa personnalité et ce qui se passe autour de lui,
    /// puis il fait celle qui a la meilleure note (c'est le principe de « l'IA utilitaire »).
    ///
    ///   Score ≤ 0       : impossible en ce moment
    ///   0,05 à 1        : vie normale (le plus pressant gagne)
    ///   1,5 et plus     : urgence (fuir, se soigner) — interrompt même une activité non interruptible
    ///
    /// Run() est une coroutine : on l'écrit comme une suite d'étapes (« aller à l'étal, ouvrir, attendre... »).
    /// </summary>
    public abstract class NPCActivity
    {
        /// <summary>Score à partir duquel une activité est une urgence.</summary>
        public const float Urgent = 1.5f;

        /// <summary>Nom affiché dans le debug [F3] (« Tient l'étal », « Voyage vers la carrière »...).</summary>
        public abstract string Label { get; }

        public abstract float Score();

        public abstract IEnumerator Run();

        /// <summary>Une activité moins importante mais mieux notée peut-elle l'interrompre ? (Les urgences le peuvent toujours.)</summary>
        public virtual bool CanInterrupt => true;

        /// <summary>Appelé quand une autre activité prend la place de celle-ci avant la fin.</summary>
        public virtual void OnInterrupted() { }
    }
}
