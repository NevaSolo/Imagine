using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// État global de l'interface. Quand un menu est ouvert (inventaire, crafting, boutique),
    /// le joueur ne doit plus bouger, attaquer ni tourner la caméra.
    /// </summary>
    public static class UIState
    {
        public static bool MenuOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => MenuOpen = false;
    }
}
