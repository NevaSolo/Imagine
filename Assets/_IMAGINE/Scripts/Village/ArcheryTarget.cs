using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// La cible de paille de la place : le concours de tir de la fête (voir VillageFestival).
    /// Elle ne casse jamais. Hors concours, elle sert juste à s'entraîner (aucun point).
    /// </summary>
    public class ArcheryTarget : MonoBehaviour, IDamageable, IInteractable
    {
        public ItemData currency;

        public bool IsDead => false;

        private void Awake()
        {
            if (currency != null) VillageFestival.PrizeCurrency = currency;
        }

        private void Update()
        {
            if (Time.frameCount % 30 == 0) VillageFestival.Tick();
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (source == null || !source.CompareTag("Player")) return;
            if (VillageFestival.AttemptOf(source.transform) != null)
            {
                VillageFestival.Hit(source, transform.position);
                return;
            }
            if (Random.value < 0.3f)
                MessageLog.Add(VillageFestival.Today
                                   ? "Joli tir ! Inscrivez-vous au concours auprès de l'Ancien pour que ça compte."
                                   : "En plein dans la paille. La prochaine fête aura lieu le jour " + VillageFestival.NextFestivalDay() + ".");
        }

        public string Prompt
        {
            get
            {
                var attempt = VillageFestival.AttemptOf(GameObject.FindGameObjectWithTag("Player")?.transform);
                if (attempt != null)
                {
                    int left = Mathf.Max(0, Mathf.CeilToInt(VillageFestival.ContestSeconds - (Time.time - attempt.startedAt)));
                    return $"Concours : {attempt.points} points, {attempt.shots}/{VillageFestival.ContestShots} — {left} s";
                }
                return VillageFestival.Today ? "Cible du concours de tir (inscription auprès de l'Ancien)" : "Cible de tir à l'arc";
            }
        }

        public bool CanInteract => true;

        public void Interact(PlayerInteractor player)
        {
            MessageLog.Add(VillageFestival.Today
                               ? $"Concours de tir de {NPCAgent.HourText(VillageFestival.ContestFrom)} à {NPCAgent.HourText(VillageFestival.ContestTo)}. Score de Rurik : {VillageFestival.RurikScore(NPCAgent.Day)}. Inscription auprès de l'Ancien."
                               : $"Une cible de paille. Le concours de tir a lieu les jours de fête (prochaine : jour {VillageFestival.NextFestivalDay()}).");
        }
    }
}
