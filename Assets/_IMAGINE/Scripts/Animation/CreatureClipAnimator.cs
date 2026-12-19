using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Joue les animations d'un vrai modèle d'animal ou de bête (clips "Legacy" des packs Quaternius) :
    /// repos, marche, course selon la vitesse ; attaque quand la bête frappe (MonsterAI) ; mort.
    /// Les clips sont trouvés par la fin de leur nom (…Idle, …Walk, …Run, …Attack, …Death).
    /// Sans clip de marche, le modèle sautille un peu pour montrer qu'il avance.
    /// Posé par WorldModelLibrary.TryReplaceCreature, sur le support du modèle.
    /// </summary>
    public class CreatureClipAnimator : MonoBehaviour
    {
        private Animation anim;
        private string idle, walk, run, attack, death;
        private Transform mover;      // la racine qui se déplace (contrôleur, IA)
        private MonsterAI ai;
        private Health health;
        private Vector3 lastPosition, basePosition;
        private Quaternion baseRotation;
        private float speed, hop;
        private float lastAttackSeen = -10f;
        private bool dead;

        [Tooltip("Au-dessus de cette vitesse (m/s), il court.")]
        public float runThreshold = 2.5f;

        /// <summary>Durée du clip de mort (0 = pas de clip). Lue par WorldModelLibrary pour garder le corps visible.</summary>
        public float DeathLength => Has(death) ? anim[death].length : 0f;

        /// <summary>Le clip existe vraiment sur ce modèle (un nom vide ou inconnu ne doit jamais être joué).</summary>
        private bool Has(string clip) => anim != null && !string.IsNullOrEmpty(clip) && anim[clip] != null;

        public void Setup(Animation animation)
        {
            if (animation == null) return;
            anim = animation;
            idle = walk = run = attack = death = null;
            anim.playAutomatically = false;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationState state in anim)
            {
                string n = state.name;
                if (n.EndsWith("Idle")) idle = n;
                else if (n.EndsWith("WalkSlow")) { if (walk == null) walk = n; }
                else if (n.EndsWith("Walk")) walk = n;
                else if (n.EndsWith("Run") || n.EndsWith("Gallop")) run = n;
                else if (n.EndsWith("Attack") || n.EndsWith("Attack_Headbutt") || n.EndsWith("Attack_Kick")) { if (attack == null) attack = n; }
                else if (n.EndsWith("Death")) death = n;
                bool once = n == attack || n == death || n.EndsWith("Jump");
                state.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
            }
            if (walk == null && run != null) walk = run;
            if (run == null) run = walk;
            if (Has(idle)) anim.Play(idle);
        }

        private void Start()
        {
            // Copie d'un modèle caché (Grondefer, la Reine, ses petites) : Instantiate ne copie pas les champs privés,
            // les clips sont donc à retrouver.
            if (anim == null) Setup(GetComponentInChildren<Animation>());
            ai = GetComponentInParent<MonsterAI>();
            health = GetComponentInParent<Health>();
            mover = ai != null ? ai.transform : (health != null ? health.transform : transform.root);
            lastPosition = mover.position;
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            if (anim == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!dead && health != null && health.IsDead)
            {
                dead = true;
                if (Has(death)) anim.CrossFade(death, 0.15f);
                else transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, 90f); // couché sur le flanc
            }
            if (dead)
            {
                if (health != null && !health.IsDead) // réapparition
                {
                    dead = false;
                    transform.localRotation = baseRotation;
                    if (Has(idle)) anim.Play(idle);
                }
                return;
            }

            Vector3 delta = mover.position - lastPosition;
            delta.y = 0f;
            lastPosition = mover.position;
            float instant = delta.magnitude / dt;
            if (instant > 25f) instant = 0f;
            speed = Mathf.Lerp(speed, instant, 1f - Mathf.Exp(-10f * dt));

            // Attaque : une fois par coup porté.
            if (ai != null && Has(attack) && ai.LastAttackTime > lastAttackSeen)
            {
                lastAttackSeen = ai.LastAttackTime;
                if (Time.time - ai.LastAttackTime < 0.3f)
                {
                    anim.CrossFade(attack, 0.08f);
                    anim[attack].time = 0f;
                }
            }
            if (Has(attack) && anim.IsPlaying(attack) && anim[attack].time < anim[attack].length) return;

            string wanted = speed < 0.15f ? idle : (speed > runThreshold ? run : walk);
            if (!Has(wanted)) wanted = Has(idle) ? idle : null;
            if (wanted != null && !anim.IsPlaying(wanted)) anim.CrossFade(wanted, 0.2f);
            if (wanted != null && (wanted == walk || wanted == run))
                anim[wanted].speed = Mathf.Clamp(speed / (wanted == run ? 4f : 1.3f), 0.6f, 1.8f);

            // Pas de clip de marche : petits bonds.
            if (!Has(walk) && speed >= 0.15f) hop += dt * speed * 4f;
            else hop = 0f;
            transform.localPosition = basePosition + Vector3.up * (Mathf.Abs(Mathf.Sin(hop)) * 0.06f);
        }
    }
}
