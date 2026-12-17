using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Un oiseau posé (les oiseaux qui picorent les miettes d'Aldric, devant son banc).
    /// Il s'envole quand quelqu'un arrive en courant, s'approche trop, ou qu'un monstre rôde :
    /// un petit signe de danger. L'Ancien le fait revenir (SetActive) la prochaine fois qu'il jette des miettes.
    /// </summary>
    public class PerchedBird : MonoBehaviour
    {
        [Tooltip("Il s'envole si un joueur s'approche à cette distance (deux fois plus loin s'il court).")]
        public float shyDistance = 2.5f;
        [Tooltip("Il s'envole si un monstre est à cette distance.")]
        public float monsterDistance = 18f;
        public float flySeconds = 1.6f;

        private Vector3 restPosition;
        private bool hasRest, flying;
        private float flyStart, nextCheck, nextPeck;
        private Vector3 flyDirection;
        private Transform player;
        private Vector3 lastPlayerPosition;

        private void OnEnable()
        {
            if (!hasRest)
            {
                restPosition = transform.localPosition;
                hasRest = true;
            }
            transform.localPosition = restPosition; // il revient se poser
            flying = false;
            nextPeck = Time.time + Random.Range(0.5f, 3f);
        }

        private void Update()
        {
            if (flying)
            {
                float t = (Time.time - flyStart) / flySeconds;
                transform.position += (flyDirection * 4f + Vector3.up * 3f) * Time.deltaTime;
                if (t >= 1f) gameObject.SetActive(false);
                return;
            }

            if (Time.time >= nextPeck)
            {
                nextPeck = Time.time + Random.Range(1.5f, 4f);
                CharacterActions.Trigger(this, ActionType.Peck);
                transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            if (player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p == null) return;
                player = p.transform;
                lastPlayerPosition = player.position;
            }

            float speed = NPCAgent.FlatDistance(player.position, lastPlayerPosition) / 0.25f;
            lastPlayerPosition = player.position;
            float d = NPCAgent.FlatDistance(player.position, transform.position);
            bool startled = d < shyDistance || (speed > 3.5f && d < shyDistance * 2.5f);
            if (!startled)
            {
                foreach (var monster in MonsterAI.All)
                {
                    if (monster == null || monster.IsDead) continue;
                    if (NPCAgent.FlatDistance(monster.transform.position, transform.position) < monsterDistance) { startled = true; break; }
                }
            }
            if (startled) FlyAway(player.position);
        }

        public void FlyAway(Vector3 from)
        {
            if (flying) return;
            flying = true;
            flyStart = Time.time;
            Vector3 away = transform.position - from;
            away.y = 0f;
            flyDirection = away.sqrMagnitude > 0.01f ? away.normalized : Random.onUnitSphere;
            flyDirection.y = 0f;
            CharacterActions.Trigger(this, ActionType.FlyAway);
        }
    }
}
