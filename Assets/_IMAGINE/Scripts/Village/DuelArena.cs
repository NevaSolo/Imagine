using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// LES RÈGLES DU DUEL OFFICIEL (entre joueurs), arbitré par l'Ancien.
    ///
    ///   1. Les deux joueurs le demandent à l'Ancien, qui les place dans le cercle de duel.
    ///   2. Il bénit le duel, compte « Trois... Deux... Un... » : le combat commence.
    ///   3. Celui qui tombe sous 30 % de vie, sort du cercle ou abandonne a PERDU.
    ///   4. Le perdant perd son ÉQUIPEMENT (arme en main et armure) : ils passent au gagnant.
    ///      Une arme unique change de propriétaire officiel (WorldState) et le Livre du village l'écrit.
    ///   5. Personne ne meurt pendant un duel ; un monstre qui entre au village l'interrompt (rien n'est perdu).
    ///
    /// 🌐 Le duel officiel demande un deuxième joueur : il sera branché avec le multijoueur.
    /// En solo, l'Ancien arbitre des DUELS D'ENTRAÎNEMENT contre un villageois volontaire (DuelArena) :
    /// mêmes règles, mais personne ne perd rien.
    /// </summary>
    public static class DuelRules
    {
        public const bool LoserLosesEquipment = true;
        public const float YieldHealth = 0.3f;

        /// <summary>
        /// 🌐 Fin d'un duel officiel : l'arme en main et l'armure du perdant passent dans l'inventaire du gagnant.
        /// Retourne la liste lisible de ce qui a changé de main. (Prêt pour le multijoueur : pas appelé en solo.)
        /// </summary>
        public static List<string> TransferEquipment(PlayerEquipment loser, Inventory winner)
        {
            var moved = new List<string>();
            if (loser == null || winner == null) return moved;
            var loserInventory = loser.GetComponent<Inventory>();
            if (loserInventory == null) return moved;

            // Les index d'abord : déplacer un objet change l'équipement.
            var slots = new List<int>();
            if (loser.MainHandIndex >= 0) slots.Add(loser.MainHandIndex);
            if (loser.ArmorIndex >= 0 && loser.ArmorIndex != loser.MainHandIndex) slots.Add(loser.ArmorIndex);
            foreach (int index in slots)
            {
                InventorySlot slot = loserInventory.Slots[index];
                if (slot.IsEmpty) continue;
                string itemName = slot.item.displayName;
                loserInventory.TransferSlotTo(index, winner); // l'objet unique change de propriétaire via UniqueItemTracker
                moved.Add(itemName);
            }
            loser.RefreshStats();
            return moved;
        }
    }

    /// <summary>
    /// Le cercle de duel, sur la place. L'Ancien y arbitre les duels d'ENTRAÎNEMENT (solo) :
    /// le joueur défie un villageois volontaire (un brave qui défend le village : Tora, Borin...).
    ///
    ///   Rassemblement  : le volontaire vient au cercle, le joueur y entre (1 minute au plus).
    ///   Compte à rebours : l'Ancien bénit le duel, « Trois... Deux... Un... Combattez ! »
    ///   Combat         : le villageois peut être frappé (seulement par son adversaire), et il frappe.
    ///   Fin            : sous 30 % de vie, sortie du cercle, temps écoulé (égalité), ou monstre au village.
    ///                    Chacun retrouve sa vie d'avant : un entraînement ne coûte rien.
    /// </summary>
    public class DuelArena : MonoBehaviour
    {
        public enum Phase { None, Gathering, Countdown, Fight }

        public static DuelArena Instance { get; private set; }

        public float radius = 5f;
        public float gatherSeconds = 60f;
        public float timeLimit = 90f;
        [Tooltip("Le villageois frappe moins fort qu'un monstre (c'est un entraînement).")]
        public float damageFactor = 0.6f;
        public ElderBrain elder;

        public Phase State { get; private set; } = Phase.None;
        public VillagerBrain Opponent { get; private set; }
        public GameObject Challenger { get; private set; }
        public bool Active => State != Phase.None;
        public bool Fighting => State == Phase.Fight;
        public bool OpponentReady { get; set; }

        public Vector3 Center => transform.position;
        public Vector3 ChallengerSpot => Center - transform.forward * 2.5f;
        public Vector3 OpponentSpot => Center + transform.forward * 2.5f;
        public Vector3 ArbiterSpot => Center + transform.right * (radius + 1.3f);

        private float phaseStart, playerHealthBefore;
        private bool playerCouldNotDie;
        private Health playerHealth;
        private int countdownStep;

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        public bool IsFighter(VillagerBrain v) => Active && Opponent == v;

        // ================================================================== Volontaires

        /// <summary>Un villageois prêt à se battre pour de faux : un brave qui défend le village, libre, de jour.</summary>
        public bool CanVolunteer(VillagerBrain v)
        {
            if (v == null || !v.defendsVillage || !v.personality.IsBrave) return false;
            if (v.Hidden || v.Sleeping || v.Injured || v.Traveling || v.Sheltering || v.Defending || v.Exposed) return false;
            if (!NPCAgent.IsBetween(NPCAgent.Hour, 8f, 19f)) return false;
            return NPCAgent.FlatDistance(v.transform.position, Center) < 45f;
        }

        public List<VillagerBrain> Volunteers()
        {
            var list = new List<VillagerBrain>();
            foreach (var npc in NPCAgent.All)
                if (npc is VillagerBrain v && v.defendsVillage && v.personality.IsBrave) list.Add(v);
            return list;
        }

        /// <summary>Pourquoi ce duel est impossible (null = il peut commencer).</summary>
        public string ChallengeProblem(Component player, VillagerBrain opponent)
        {
            if (Active) return Opponent != null ? $"un duel est en cours ({Opponent.npcName})" : "un duel est en cours";
            if (elder == null || !elder.ServiceOpen) return elder != null ? elder.ClosedReason : "pas d'arbitre";
            if (AlarmBell.Alarm || (AlarmBell.Instance != null && AlarmBell.Instance.ThreatInVillage() != null)) return "un monstre est au village !";
            if (opponent == null) return "pas d'adversaire";
            if (!opponent.defendsVillage || !opponent.personality.IsBrave) return $"{opponent.npcName} ne se bat pas";
            if (opponent.Traveling) return $"{opponent.npcName} est en voyage";
            if (opponent.Injured) return $"{opponent.npcName} est blessé{opponent.E}";
            if (!NPCAgent.IsBetween(NPCAgent.Hour, 8f, 19f)) return "les duels se font de jour (8h - 19h)";
            if (!CanVolunteer(opponent)) return $"{opponent.npcName} n'est pas disponible";
            if (opponent.TrustOf(player) <= -0.2f) return $"{opponent.npcName} refuse de se battre avec vous";
            var health = player != null ? player.GetComponentInParent<Health>() : null;
            if (health == null || health.Normalized < 0.6f) return "soignez-vous d'abord (60 % de vie au moins)";
            return null;
        }

        public bool Challenge(Component player, VillagerBrain opponent)
        {
            if (ChallengeProblem(player, opponent) != null) return false;
            Challenger = player.gameObject;
            Opponent = opponent;
            OpponentReady = false;
            playerHealth = Challenger.GetComponent<Health>();
            State = Phase.Gathering;
            phaseStart = Time.time;
            opponent.Duel = this;
            opponent.ThinkNow();
            if (elder != null) elder.ThinkNow();
            Announce(ElderLines.DuelCalled(opponent.npcName, PlayerIdentity.NameOf(Challenger)));
            MessageLog.Add($"Duel d'entraînement contre {opponent.npcName} : entrez dans le cercle de la place. Personne ne perd rien.",
                           new Color(1f, 0.85f, 0.4f));
            return true;
        }

        // ================================================================== Déroulement

        private void Update()
        {
            if (!Active) return;

            if (Opponent == null || Challenger == null) { End(null, "le duel est annulé"); return; }
            if (AlarmBell.Alarm || (AlarmBell.Instance != null && AlarmBell.Instance.ThreatInVillage() != null))
            {
                End(null, "un monstre au village ! Le duel est interrompu");
                return;
            }

            float playerDistance = NPCAgent.FlatDistance(Challenger.transform.position, Center);
            switch (State)
            {
                case Phase.Gathering:
                    if (Time.time - phaseStart > gatherSeconds) { End(null, "personne n'est venu au cercle"); return; }
                    if (OpponentReady && playerDistance < radius)
                    {
                        State = Phase.Countdown;
                        phaseStart = Time.time;
                        countdownStep = 0;
                        if (elder != null) elder.Act(ActionType.Bless);
                        Opponent.Act(ActionType.Duel, Challenger);
                        Announce(ElderLines.DuelBlessing());
                    }
                    break;

                case Phase.Countdown:
                    float t = Time.time - phaseStart;
                    if (countdownStep == 0 && t > 2f) { countdownStep = 1; Announce("Trois..."); }
                    if (countdownStep == 1 && t > 3f) { countdownStep = 2; Announce("Deux..."); }
                    if (countdownStep == 2 && t > 4f) { countdownStep = 3; Announce("Un..."); }
                    if (countdownStep == 3 && t > 5f) BeginFight();
                    break;

                case Phase.Fight:
                    if (playerHealth == null) { End(null, "le duel est annulé"); return; }
                    if (Opponent.Health.Normalized <= DuelRules.YieldHealth) { End(Challenger, null); return; }
                    if (playerHealth.Normalized <= DuelRules.YieldHealth) { End(Opponent.gameObject, null); return; }
                    if (playerDistance > radius + 4f) { End(Opponent.gameObject, "vous êtes sorti du cercle"); return; }
                    if (Time.time - phaseStart > timeLimit) { End(null, "le temps est écoulé : égalité"); return; }
                    break;
            }
        }

        private void BeginFight()
        {
            State = Phase.Fight;
            phaseStart = Time.time;
            playerHealthBefore = playerHealth != null ? playerHealth.Current : 0f;
            if (playerHealth != null)
            {
                playerCouldNotDie = playerHealth.cannotDie;
                playerHealth.cannotDie = true;           // personne ne meurt en duel
            }
            Opponent.Health.protectedFromPlayers = false; // il peut être frappé... le temps du duel
            Announce("Combattez !");
        }

        /// <summary>Fin du duel. winner = null : annulé ou égalité.</summary>
        public void End(GameObject winner, string reason)
        {
            if (!Active) return;
            bool fought = State == Phase.Fight;
            VillagerBrain opponent = Opponent;
            GameObject challenger = Challenger;

            // Chacun retrouve sa vie d'avant : un entraînement ne coûte rien.
            if (opponent != null)
            {
                opponent.Health.protectedFromPlayers = true;
                opponent.Health.ResetHealth();
                opponent.Duel = null;
                opponent.ThinkNow();
            }
            if (fought && playerHealth != null)
            {
                playerHealth.cannotDie = playerCouldNotDie;
                if (!playerHealth.IsDead) playerHealth.SetCurrent(Mathf.Max(playerHealthBefore, playerHealth.Current));
            }

            State = Phase.None;
            Opponent = null;
            Challenger = null;
            OpponentReady = false;
            playerHealth = null;
            if (elder != null) elder.ThinkNow();

            if (opponent == null) return;
            string playerName = challenger != null ? PlayerIdentity.NameOf(challenger) : "le joueur";

            if (winner != null && challenger != null && winner == challenger)
            {
                opponent.AddTrust(challenger.transform, 0.04f); // le respect d'un brave
                opponent.Act(ActionType.Yield, challenger);
                opponent.Say(ElderLines.OpponentLost(), 3f);
                Announce(ElderLines.DuelWon(playerName, opponent.npcName));
                VillageChronicle.Record(ChronicleKind.Duel, $"{playerName} a battu {opponent.npcName} en duel d'entraînement.", challenger);
                MessageLog.Add($"Vous avez battu {opponent.npcName} ! (entraînement : personne ne perd rien)", MessageLog.Good);
            }
            else if (winner != null)
            {
                if (challenger != null) opponent.AddTrust(challenger.transform, 0.02f);
                opponent.Act(ActionType.Cheer);
                opponent.Say(ElderLines.OpponentWon(), 3f);
                Announce(ElderLines.DuelLost(playerName, opponent.npcName, reason));
                MessageLog.Add($"{opponent.npcName} remporte le duel{(reason != null ? $" ({reason})" : "")}. Rien n'est perdu : c'était un entraînement.",
                               MessageLog.Warning);
            }
            else
            {
                Announce(ElderLines.DuelCancelled(reason));
                MessageLog.Add($"Duel terminé : {reason ?? "annulé"}.", MessageLog.Warning);
            }
        }

        private void Announce(string text)
        {
            if (elder != null && !elder.Hidden && NPCAgent.FlatDistance(elder.transform.position, Center) < 30f) elder.Say(text, 2.5f);
            else MessageLog.Add(text, new Color(1f, 0.85f, 0.4f));
        }
    }
}
