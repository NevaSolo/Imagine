using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // L'activité propre au marchand : tenir l'étal (0,6 à 0,7 pendant les heures d'ouverture).
    // Les autres (dormir, manger, fuir, voyager...) sont communes : voir NPC/Activities/VillagerActivities.cs.
    public partial class MerchantBrain
    {
        private abstract class MerchantActivity : NPCActivity
        {
            protected readonly MerchantBrain m;
            protected MerchantActivity(MerchantBrain brain) => m = brain;
        }

        // ================================================================== Tenir l'étal

        private class WorkActivity : MerchantActivity
        {
            public WorkActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => "Tient l'étal";

            public override float Score()
            {
                if (!m.IsWorkTime || m.Injured || m.Traveling) return 0f;
                return 0.6f + 0.1f * m.personality.diligence;
            }

            public override IEnumerator Run()
            {
                m.Note = "va à l'étal";
                yield return m.WalkTo(m.stallSpot, false, 0.3f);
                m.FacingPoint = m.stallLookAt;

                if (m.stallState == StallState.Pause)
                {
                    m.stallState = StallState.Open;
                    m.SayIfPlayerNear(NPCLines.BackFromPause());
                }
                else if (m.stallState != StallState.Open)
                {
                    m.Note = "ouvre l'étal";
                    yield return m.Do(ActionType.OpenStall);
                    yield return m.Do(ActionType.Stock);
                    m.stallState = StallState.Open;
                    m.SayIfPlayerNear(NPCLines.Opening());
                }
                m.Note = null;

                // Les petites occupations derrière le comptoir.
                while (m.IsWorkTime)
                {
                    yield return m.WaitSeconds(Random.Range(6f, 14f));
                    if (m.fatigue > 0.6f && Random.value < 0.5f)
                    {
                        m.Note = "se repose sur son tabouret";
                        yield return m.Do(ActionType.Sit, null, null, 6f);
                        m.fatigue = Mathf.Max(0f, m.fatigue - 0.1f);
                        m.Note = null;
                    }
                    else if (m.hunger > 0.4f && Random.value < 0.25f)
                    {
                        m.Note = "croque une pomme";
                        yield return m.Do(ActionType.Eat);
                        m.hunger = Mathf.Max(0f, m.hunger - 0.25f);
                        m.Note = null;
                    }
                    else if (Random.value < Mathf.Lerp(0.15f, 0.5f, m.personality.greed))
                    {
                        yield return m.Do(ActionType.CountGold);
                    }
                    else
                    {
                        yield return m.Do(ActionType.Stock); // range l'étal
                    }
                }
                m.CloseForTheDay();
            }

            public override void OnInterrupted()
            {
                if (m.stallState != StallState.Open) return;
                if (!m.IsWorkTime) m.CloseForTheDay();
                else
                {
                    m.stallState = StallState.Pause; // panneau « De retour bientôt »
                    m.SayIfPlayerNear(NPCLines.Pause(), 10f);
                }
            }
        }

        private void CloseForTheDay()
        {
            if (stallState != StallState.Open && stallState != StallState.Pause) return;
            stallState = StallState.Closed;
            Act(ActionType.CloseStall);
            SayIfPlayerNear(NPCLines.Closing());
        }
    }
}
