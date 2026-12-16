using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Tout ce qui peut recevoir des dégâts (joueur, monstre, plus tard : bâtiments, autres joueurs en PvP...).
    /// Le système de combat ne connaît QUE cette interface : il n'a pas besoin de savoir
    /// s'il frappe un loup ou un joueur. C'est ce qui rend le code facile à étendre.
    /// </summary>
    public interface IDamageable
    {
        bool IsDead { get; }
        void TakeDamage(float amount, GameObject source);
    }
}
