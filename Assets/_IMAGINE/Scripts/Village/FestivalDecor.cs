using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Les tables, bancs et guirlandes de la fête : on les installe la veille au soir, on les range le lendemain.
    /// </summary>
    public class FestivalDecor : MonoBehaviour
    {
        public List<GameObject> pieces = new List<GameObject>();

        private bool shown = true;
        private float nextCheck;

        private void Start() => Refresh(true);

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 2f;
            Refresh(false);
        }

        private void Refresh(bool force)
        {
            // La veille à partir de 17h (on prépare), et toute la journée de la fête.
            bool show = VillageFestival.Today || (VillageFestival.Tomorrow && NPCAgent.Hour >= 17f);
            if (!force && show == shown) return;
            shown = show;
            foreach (var piece in pieces)
                if (piece != null) piece.SetActive(show);
        }
    }
}
