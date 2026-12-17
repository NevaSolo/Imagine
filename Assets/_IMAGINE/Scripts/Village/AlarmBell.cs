using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// LA CLOCHE D'ALARME, devant la maison de l'Ancien.
    ///
    /// Quand un monstre entre au village, l'Ancien court la sonner (n'importe quel joueur peut aussi le faire [E]).
    /// Tant qu'elle sonne :
    ///   - tous les villageois qui l'entendent se mettent à l'abri (chez eux ou à l'auberge) ;
    ///   - les braves qui défendent le village (Tora, Borin... et Rurik s'il est assez près) accourent.
    /// Elle se tait quand plus aucun monstre n'est au village (et au moins minRingSeconds après).
    ///
    /// Sonner pour rien ? Le village n'aime pas ça (un peu de confiance en moins partout).
    /// </summary>
    public class AlarmBell : MonoBehaviour, IInteractable
    {
        public static AlarmBell Instance { get; private set; }

        /// <summary>La cloche sonne en ce moment (lu par les villageois).</summary>
        public static bool Alarm => Instance != null && Instance.Ringing;

        public Vector3 villageCenter;
        [Tooltip("Un monstre à moins de cette distance du centre est « au village ».")]
        public float villageRadius = 26f;
        [Tooltip("Les villageois à moins de cette distance du centre entendent la cloche.")]
        public float callRadius = 55f;
        public float minRingSeconds = 20f;
        [Tooltip("La cloche elle-même (elle se balance quand elle sonne).")]
        public Transform bell;
        [Tooltip("Où l'on se tient pour tirer la corde.")]
        public Vector3 ropeSpot;

        public bool Ringing { get; private set; }
        public GameObject RungBy { get; private set; }

        /// <summary>La cloche vient de sonner (qui l'a sonnée, y avait-il vraiment un monstre).</summary>
        public static event Action<GameObject, bool> Rung;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Rung = null;

        private float ringUntil, nextCheck;

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        public bool InVillage(Vector3 position) => NPCAgent.FlatDistance(position, villageCenter) < villageRadius;

        public bool Hears(Vector3 position) => NPCAgent.FlatDistance(position, villageCenter) < callRadius;

        /// <summary>Un monstre vivant au village (ou null).</summary>
        public MonsterAI ThreatInVillage()
        {
            foreach (var monster in MonsterAI.All)
                if (monster != null && !monster.IsDead && InVillage(monster.transform.position)) return monster;
            return null;
        }

        /// <summary>Fait sonner la cloche. Retourne false si elle sonnait déjà.</summary>
        public bool Ring(GameObject who)
        {
            if (Ringing) return false;
            MonsterAI threat = ThreatInVillage();
            Ringing = true;
            RungBy = who;
            ringUntil = Time.time + minRingSeconds;
            nextCheck = Time.time + 1f;

            string by = who == null ? "Quelqu'un" : who.CompareTag("Player") ? "Vous" : who.GetComponent<NPCAgent>()?.npcName ?? "Quelqu'un";
            // 🌐 En multijoueur : entendu par tous les joueurs proches du village.
            MessageLog.Add(threat != null
                               ? $"DONG ! DONG ! {by} {(by == "Vous" ? "sonnez" : "sonne")} la cloche d'alarme : {threat.displayName} au village ! Tous aux abris !"
                               : $"DONG ! DONG ! {by} {(by == "Vous" ? "sonnez" : "sonne")} la cloche d'alarme... mais il n'y a aucun monstre.",
                           MessageLog.Bad);
            Rung?.Invoke(who, threat != null);
            return true;
        }

        private void Update()
        {
            if (!Ringing) return;

            // La cloche se balance.
            if (bell != null) bell.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 9f) * 28f, 0f, 0f);

            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 1f;
            if (Time.time < ringUntil || ThreatInVillage() != null) return;

            Ringing = false;
            RungBy = null;
            if (bell != null) bell.localRotation = Quaternion.identity;
            MessageLog.Add("La cloche se tait. Le danger est passé.", MessageLog.Good);
        }

        // ================================================================== Interaction [E]

        public string Prompt => Ringing ? "La cloche d'alarme sonne !" : "Sonner la cloche d'alarme (monstre au village !)";
        public bool CanInteract => !Ringing;

        public void Interact(PlayerInteractor player)
        {
            if (Ringing) return;
            CharacterActions.Trigger(player, ActionType.RingBell, gameObject);
            bool real = ThreatInVillage() != null;
            Ring(player.gameObject);
            // Donner l'alerte : le village s'en souvient. Pour rien : il s'en souvient aussi.
            VillageReputation.AddToAll(player, real ? 0.02f : -0.03f);
        }
    }
}
