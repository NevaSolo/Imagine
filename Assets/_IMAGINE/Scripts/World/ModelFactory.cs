using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Apparence d'un personnage fait de formes simples : couleurs, coiffure et traits de race.
    /// (Pour le joueur, elle est fabriquée par CharacterAppearance.ToLook.)
    /// </summary>
    public class HumanoidLook
    {
        public Color skin = new Color(0.93f, 0.76f, 0.6f);
        public Color shirt = new Color(0.25f, 0.45f, 0.75f);
        public Color pants = new Color(0.25f, 0.27f, 0.33f);
        public Color shoes = new Color(0.32f, 0.22f, 0.14f);
        public Color hair = new Color(0.2f, 0.14f, 0.1f);
        public Color eyes = new Color(0.1f, 0.1f, 0.12f);
        public bool dress;

        // Silhouette
        public bool feminine;
        public float heightScale = 1f;
        public float widthScale = 1f;
        public HairStyle hairStyle = HairStyle.Short;
        public bool beard;

        // Traits de race
        public EarStyle ears = EarStyle.Human;
        public TailStyle tail = TailStyle.None;
        public Color tailTip = Color.clear;
        public bool snout, tusks, horns, scales;
        [Tooltip("Toujours en formes simples, même si un vrai modèle existe (ex. : squelettes).")]
        public bool primitiveOnly;
    }

    /// <summary>
    /// Fabrique de MODÈLES SIMPLES (cubes, sphères, cylindres) pour illustrer le jeu
    /// avant d'avoir de vrais modèles 3D : personnages, monstres et objets.
    ///
    /// Chaque partie qui doit bouger (bras, jambes, tête...) est accrochée à un "pivot"
    /// (un GameObject vide placé à l'articulation : épaule, hanche...). Les animateurs
    /// (HumanoidAnimator, LegSwingAnimator) font simplement tourner ces pivots.
    ///
    /// Plus tard : remplace ces modèles par de vrais modèles (Mixamo, Asset Store...).
    /// Pour un objet, il suffit de remplir le champ « modelPrefab » de son ItemData.
    /// </summary>
    public static class ModelFactory
    {
        private static readonly Color HandleWood = new Color(0.45f, 0.3f, 0.17f);
        private static readonly Color DarkMetal = new Color(0.35f, 0.33f, 0.3f);
        private static readonly Color LeatherBrown = new Color(0.35f, 0.22f, 0.12f);
        private static readonly Color Bone = new Color(0.95f, 0.92f, 0.85f);

        // ================================================================== Personnage

        /// <summary>
        /// Construit un personnage (environ 1,8 m, pieds à l'origine, regard vers +Z).
        /// Ajoute ensuite un HumanoidAnimator sur l'objet retourné pour l'animer.
        /// </summary>
        public static HumanoidRig BuildHumanoid(Transform parent, HumanoidLook look)
        {
            // Un vrai modèle 3D (Mixamo) est disponible pour cette apparence ? On l'utilise.
            GameObject skinned = CharacterModelLibrary.Pick(look);
            if (skinned != null)
            {
                HumanoidRig real = BuildSkinnedHumanoid(parent, look, skinned);
                if (real != null) return real;
            }

            var model = new GameObject("Modèle").transform;
            model.SetParent(parent, false);
            // Taille et carrure de la race (un Nain est petit et large, un Elfe grand et fin).
            model.localScale = new Vector3(look.widthScale, look.heightScale, look.widthScale);
            var rig = model.gameObject.AddComponent<HumanoidRig>();
            float torsoWidth = look.feminine ? 0.44f : 0.48f;
            float shoulderX = look.feminine ? 0.29f : 0.31f;

            // Jambes : pivots aux hanches, accrochés au modèle (les pieds restent au sol).
            rig.hipL = Pivot("Hanche G", model, V(-0.13f, 0.9f, 0f));
            rig.hipR = Pivot("Hanche D", model, V(0.13f, 0.9f, 0f));
            foreach (var hip in new[] { rig.hipL, rig.hipR })
            {
                P(PrimitiveType.Cube, "Jambe", hip, V(0f, -0.42f, 0f), V(0.17f, 0.8f, 0.19f), look.pants);
                P(PrimitiveType.Cube, "Pied", hip, V(0f, -0.85f, 0.05f), V(0.18f, 0.1f, 0.28f), look.shoes);
            }
            P(PrimitiveType.Cube, "Bassin", model, V(0f, 0.88f, 0f), V(look.feminine ? 0.5f : 0.46f, 0.14f, 0.26f), look.pants);

            // Buste : tout le haut du corps (il se penche et respire).
            rig.body = Pivot("Buste", model, V(0f, 0.9f, 0f));
            P(PrimitiveType.Cube, "Torse", rig.body, V(0f, 0.3f, 0f), V(torsoWidth, 0.58f, 0.26f), look.shirt);
            P(PrimitiveType.Cube, "Ceinture", rig.body, V(0f, 0.04f, 0f), V(0.5f, 0.08f, 0.28f), look.shoes);
            if (look.dress)
                P(PrimitiveType.Cube, "Robe", rig.body, V(0f, -0.22f, 0f), V(0.52f, 0.5f, 0.32f), look.shirt);

            // Tête
            rig.head = Pivot("Tête", rig.body, V(0f, 0.6f, 0f));
            P(PrimitiveType.Cube, "Visage", rig.head, V(0f, 0.16f, 0f), V(0.3f, 0.3f, 0.3f), look.skin);
            foreach (var x in new[] { -0.07f, 0.07f })
                P(PrimitiveType.Cube, "Œil", rig.head, V(x, 0.18f, 0.151f), V(0.05f, 0.05f, 0.01f), look.eyes);
            BuildHair(rig.head, look);
            BuildRaceFeatures(model, rig.head, look);

            // Bras : pivots aux épaules.
            rig.shoulderL = Pivot("Épaule G", rig.body, V(-shoulderX, 0.54f, 0f));
            rig.shoulderR = Pivot("Épaule D", rig.body, V(shoulderX, 0.54f, 0f));
            foreach (var shoulder in new[] { rig.shoulderL, rig.shoulderR })
            {
                P(PrimitiveType.Cube, "Bras", shoulder, V(0f, -0.27f, 0f), V(0.14f, 0.56f, 0.15f), look.shirt);
                P(PrimitiveType.Cube, "Main", shoulder, V(0f, -0.6f, 0f), V(0.12f, 0.12f, 0.12f), look.skin);
            }

            // Point où l'on accroche l'objet tenu (outil / arme), dans la main droite.
            rig.handSocket = Pivot("Prise en main", rig.shoulderR, V(0f, -0.6f, 0.02f));
            rig.handSocket.localRotation = Quaternion.Euler(120f, 0f, 0f);

            // Armure (cachée tant qu'aucune n'est équipée ; sa couleur vient de l'objet).
            rig.armor = Pivot("Armure", rig.body, Vector3.zero);
            P(PrimitiveType.Cube, "Plastron", rig.armor, V(0f, 0.33f, 0f), V(0.54f, 0.5f, 0.32f), Color.white);
            foreach (var x in new[] { -0.31f, 0.31f })
                P(PrimitiveType.Cube, "Épaulière", rig.armor, V(x, 0.6f, 0f), V(0.22f, 0.1f, 0.22f), Color.white);
            rig.armor.gameObject.SetActive(false);

            return rig;
        }

        private static void BuildHair(Transform head, HumanoidLook look)
        {
            switch (look.hairStyle)
            {
                case HairStyle.Short:
                    P(PrimitiveType.Cube, "Cheveux", head, V(0f, 0.3f, -0.02f), V(0.32f, 0.08f, 0.34f), look.hair);
                    P(PrimitiveType.Cube, "Nuque", head, V(0f, 0.2f, -0.14f), V(0.32f, 0.24f, 0.06f), look.hair);
                    break;
                case HairStyle.Long:
                    P(PrimitiveType.Cube, "Cheveux", head, V(0f, 0.3f, -0.02f), V(0.32f, 0.08f, 0.34f), look.hair);
                    P(PrimitiveType.Cube, "Nuque", head, V(0f, 0.07f, -0.155f), V(0.33f, 0.48f, 0.05f), look.hair);
                    foreach (var x in new[] { -0.16f, 0.16f })
                        P(PrimitiveType.Cube, "Mèche", head, V(x, 0.12f, -0.05f), V(0.03f, 0.34f, 0.2f), look.hair);
                    break;
                case HairStyle.Ponytail:
                    P(PrimitiveType.Cube, "Cheveux", head, V(0f, 0.3f, -0.02f), V(0.32f, 0.08f, 0.34f), look.hair);
                    P(PrimitiveType.Cube, "Nuque", head, V(0f, 0.22f, -0.14f), V(0.32f, 0.2f, 0.06f), look.hair);
                    P(PrimitiveType.Cube, "Queue de cheval", head, V(0f, 0.08f, -0.21f), V(0.09f, 0.3f, 0.08f), look.hair, V(15f, 0f, 0f));
                    break;
                // HairStyle.Shaved : pas de cheveux.
            }

            if (look.beard)
                P(PrimitiveType.Cube, "Barbe", head, V(0f, 0.04f, 0.13f), V(0.27f, 0.16f, 0.07f), look.hair);
        }

        /// <summary>Oreilles, museau, défenses, cornes, écailles et queue selon la race.</summary>
        private static void BuildRaceFeatures(Transform model, Transform head, HumanoidLook look)
        {
            Color fur = look.skin, dark = Dark(look.skin, 0.25f);

            foreach (var s in new[] { -1f, 1f })
            {
                switch (look.ears)
                {
                    case EarStyle.Elf:   // longues et pointues, vers l'extérieur
                        P(PrimitiveType.Cube, "Oreille", head, V(s * 0.165f, 0.2f, -0.02f), V(0.03f, 0.18f, 0.07f), fur, V(0f, 0f, -s * 35f));
                        break;
                    case EarStyle.Tall:  // loup, renard : dressées sur le crâne
                        P(PrimitiveType.Cube, "Oreille", head, V(s * 0.1f, 0.38f, -0.02f), V(0.09f, 0.16f, 0.05f), dark, V(0f, 0f, -s * 12f));
                        break;
                    case EarStyle.Round: // ours
                        P(PrimitiveType.Sphere, "Oreille", head, V(s * 0.13f, 0.33f, -0.02f), V(0.11f, 0.11f, 0.05f), dark);
                        break;
                    case EarStyle.Cat:   // triangles (cube posé sur la pointe)
                        P(PrimitiveType.Cube, "Oreille", head, V(s * 0.1f, 0.34f, 0f), V(0.1f, 0.1f, 0.04f), dark, V(0f, 0f, 45f));
                        break;
                }

                if (look.tusks)
                    P(PrimitiveType.Cube, "Défense", head, V(s * 0.065f, 0.06f, 0.16f), V(0.03f, 0.07f, 0.03f), Bone);
                if (look.horns)
                    P(PrimitiveType.Cube, "Corne", head, V(s * 0.1f, 0.36f, -0.06f), V(0.05f, 0.18f, 0.05f),
                      new Color(0.82f, 0.76f, 0.62f), V(-35f, 0f, -s * 10f));
                if (look.scales)
                    P(PrimitiveType.Cube, "Écailles", head, V(s * 0.151f, 0.12f, 0.03f), V(0.01f, 0.08f, 0.12f), dark);
            }

            if (look.snout)
            {
                P(PrimitiveType.Cube, "Museau", head, V(0f, 0.09f, 0.19f), V(0.16f, 0.12f, 0.1f), Light(fur, 0.2f));
                P(PrimitiveType.Cube, "Truffe", head, V(0f, 0.125f, 0.245f), V(0.06f, 0.04f, 0.02f), new Color(0.08f, 0.07f, 0.07f));
            }

            if (look.scales) // crête sur le crâne
                foreach (var z in new[] { 0.06f, -0.04f, -0.13f })
                    P(PrimitiveType.Cube, "Crête", head, V(0f, 0.33f, z), V(0.04f, 0.06f, 0.07f), Dark(fur, 0.35f));

            if (look.tail == TailStyle.None) return;

            // La queue part du bas du dos ; un angle X négatif la fait pendre vers le bas.
            var tail = Pivot("Queue", model, V(0f, 0.86f, -0.14f));
            Color tip = look.tailTip.a > 0f ? look.tailTip : dark;
            switch (look.tail)
            {
                case TailStyle.Bushy:
                    tail.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                    P(PrimitiveType.Cube, "Fourrure", tail, V(0f, 0f, -0.25f), V(0.13f, 0.13f, 0.5f), fur);
                    P(PrimitiveType.Cube, "Bout", tail, V(0f, 0f, -0.53f), V(0.1f, 0.1f, 0.08f), tip);
                    break;
                case TailStyle.Thin:
                    tail.localRotation = Quaternion.Euler(-20f, 0f, 0f);
                    P(PrimitiveType.Cube, "Queue", tail, V(0f, 0f, -0.3f), V(0.05f, 0.05f, 0.6f), fur);
                    P(PrimitiveType.Cube, "Bout", tail, V(0f, 0f, -0.61f), V(0.06f, 0.06f, 0.05f), tip);
                    break;
                case TailStyle.Short:
                    tail.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                    P(PrimitiveType.Cube, "Queue", tail, V(0f, 0f, -0.06f), V(0.12f, 0.11f, 0.12f), fur);
                    break;
                case TailStyle.Reptile:
                    tail.localRotation = Quaternion.Euler(-45f, 0f, 0f);
                    P(PrimitiveType.Cube, "Queue", tail, V(0f, 0f, -0.2f), V(0.17f, 0.15f, 0.42f), fur);
                    P(PrimitiveType.Cube, "Pointe", tail, V(0f, 0f, -0.55f), V(0.1f, 0.09f, 0.32f), dark);
                    break;
            }
        }

        // ================================================================== Monstres

        /// <summary>Loup à quatre pattes animées. Les yeux s'appellent « Œil » (pour les recolorer).</summary>
        public static LegSwingAnimator BuildWolf(Transform root, Color fur, Color eyes)
        {
            Color dark = Dark(fur, 0.35f), light = Light(fur, 0.25f);

            var body = Pivot("Corps", root, V(0f, 0.78f, 0f));
            P(PrimitiveType.Cube, "Torse", body, V(0f, 0f, -0.05f), V(0.6f, 0.52f, 1.25f), fur);
            P(PrimitiveType.Cube, "Poitrail", body, V(0f, -0.04f, 0.5f), V(0.56f, 0.56f, 0.35f), light);

            var head = Pivot("Tête", body, V(0f, 0.18f, 0.68f));
            P(PrimitiveType.Cube, "Crâne", head, V(0f, 0.06f, 0.15f), V(0.42f, 0.38f, 0.4f), fur);
            P(PrimitiveType.Cube, "Museau", head, V(0f, -0.04f, 0.44f), V(0.22f, 0.18f, 0.28f), light);
            P(PrimitiveType.Cube, "Truffe", head, V(0f, 0.02f, 0.59f), V(0.09f, 0.07f, 0.04f), new Color(0.08f, 0.07f, 0.07f));
            foreach (var x in new[] { -1f, 1f })
            {
                P(PrimitiveType.Cube, "Oreille", head, V(x * 0.12f, 0.31f, 0.08f), V(0.1f, 0.17f, 0.06f), dark, V(-10f, 0f, x * -12f));
                P(PrimitiveType.Sphere, "Œil", head, V(x * 0.12f, 0.12f, 0.355f), Vector3.one * 0.07f, eyes);
            }

            var tail = Pivot("Queue", body, V(0f, 0.12f, -0.66f));
            tail.localRotation = Quaternion.Euler(20f, 0f, 0f); // un peu relevée
            P(PrimitiveType.Cube, "Fourrure", tail, V(0f, 0f, -0.27f), V(0.13f, 0.13f, 0.55f), fur);
            P(PrimitiveType.Cube, "Bout", tail, V(0f, 0f, -0.56f), V(0.1f, 0.1f, 0.1f), light);

            var anim = root.gameObject.AddComponent<LegSwingAnimator>();
            anim.body = body;
            anim.head = head;
            anim.tail = tail;
            anim.strideLength = 1.3f;
            anim.fullSpeed = 5.5f;
            anim.headAttackAngle = 25f;

            // Trot : les pattes en diagonale bougent ensemble.
            AddLeg(anim, root, V(-0.2f, 0.56f, 0.45f), 0f, fur, dark);
            AddLeg(anim, root, V(0.2f, 0.56f, 0.45f), 0.5f, fur, dark);
            AddLeg(anim, root, V(-0.2f, 0.56f, -0.48f), 0.5f, fur, dark);
            AddLeg(anim, root, V(0.2f, 0.56f, -0.48f), 0f, fur, dark);
            return anim;
        }

        private static void AddLeg(LegSwingAnimator anim, Transform root, Vector3 position, float phase, Color fur, Color dark)
        {
            var pivot = Pivot("Patte", root, position);
            P(PrimitiveType.Cube, "Jambe", pivot, V(0f, -0.26f, 0f), V(0.14f, 0.5f, 0.14f), fur);
            P(PrimitiveType.Cube, "Pied", pivot, V(0f, -0.52f, 0.03f), V(0.16f, 0.06f, 0.2f), dark);
            anim.limbs.Add(new LegSwingAnimator.Limb { pivot = pivot, phaseOffset = phase, amplitude = 32f });
        }

        // ================================================================== Gibier
        // Le cerf et le lièvre réutilisent la charpente du loup (corps, tête, queue, 4 pattes), mise à l'échelle.

        /// <summary>Cerf (environ 1,5 m au garrot) : grand et fin, avec des bois. Le modèle est sur un enfant mis à l'échelle.</summary>
        public static LegSwingAnimator BuildDeer(Transform root, Color fur)
        {
            var model = Pivot("Modèle du cerf", root, Vector3.zero);
            model.localScale = V(0.85f, 1.45f, 1.15f);
            var anim = BuildWolf(model, fur, new Color(0.08f, 0.06f, 0.05f));
            anim.strideLength *= 1.4f;
            anim.fullSpeed = 8f;
            anim.headAttackAngle = 0f;
            if (anim.tail != null) anim.tail.localScale = V(1f, 1f, 0.35f); // petite queue
            if (anim.head != null)
            {
                Color antler = new Color(0.82f, 0.74f, 0.6f);
                foreach (var x in new[] { -1f, 1f })
                {
                    P(PrimitiveType.Cube, "Bois", anim.head, V(x * 0.1f, 0.42f, 0.05f), V(0.04f, 0.32f, 0.04f), antler, V(-15f, 0f, x * -25f));
                    P(PrimitiveType.Cube, "Andouiller", anim.head, V(x * 0.19f, 0.55f, 0.14f), V(0.03f, 0.16f, 0.03f), antler, V(-50f, 0f, x * -20f));
                    P(PrimitiveType.Cube, "Andouiller", anim.head, V(x * 0.2f, 0.62f, -0.02f), V(0.03f, 0.14f, 0.03f), antler, V(20f, 0f, x * -35f));
                }
            }
            return anim;
        }

        /// <summary>Lièvre (environ 40 cm) : tout petit, grandes oreilles.</summary>
        public static LegSwingAnimator BuildHare(Transform root, Color fur)
        {
            var model = Pivot("Modèle du lièvre", root, Vector3.zero);
            model.localScale = Vector3.one * 0.38f;
            var anim = BuildWolf(model, fur, new Color(0.05f, 0.04f, 0.03f));
            anim.strideLength *= 0.5f;
            anim.fullSpeed = 7f;
            anim.headAttackAngle = 0f;
            anim.bobHeight = 0.12f; // il bondit
            if (anim.head != null)
                foreach (var x in new[] { -1f, 1f })
                    P(PrimitiveType.Cube, "Grande oreille", anim.head, V(x * 0.1f, 0.5f, 0f), V(0.09f, 0.5f, 0.05f), fur, V(-15f, 0f, x * -8f));
            if (anim.tail != null) anim.tail.localScale = V(1.6f, 1.6f, 0.25f); // petite boule
            return anim;
        }

        /// <summary>Sanglier (environ 0,9 m au garrot) : trapu, tête basse, défenses. « scale » : 1 = normal, ~1,9 = Grondefer.</summary>
        public static LegSwingAnimator BuildBoar(Transform root, Color bristles, float scale = 1f)
        {
            var model = Pivot("Modèle du sanglier", root, Vector3.zero);
            model.localScale = V(1.15f, 1f, 1f) * scale;
            var anim = BuildWolf(model, bristles, new Color(0.25f, 0.08f, 0.05f));
            anim.strideLength *= 0.8f;
            anim.fullSpeed = 7f;
            anim.headAttackAngle = 35f; // coup de boutoir
            if (anim.tail != null) anim.tail.localScale = V(0.5f, 0.5f, 0.3f);
            if (anim.body != null)
                P(PrimitiveType.Cube, "Crinière", anim.body, V(0f, 0.32f, 0.1f), V(0.18f, 0.16f, 0.9f), Dark(bristles, 0.4f));
            if (anim.head != null)
            {
                anim.head.localRotation = Quaternion.Euler(18f, 0f, 0f); // tête basse
                P(PrimitiveType.Cube, "Groin", anim.head, V(0f, -0.06f, 0.5f), V(0.2f, 0.16f, 0.12f), new Color(0.55f, 0.38f, 0.33f));
                foreach (var x in new[] { -1f, 1f })
                    P(PrimitiveType.Cube, "Défense", anim.head, V(x * 0.12f, -0.02f, 0.46f), V(0.04f, 0.16f, 0.04f), new Color(0.95f, 0.92f, 0.82f), V(-30f, 0f, x * 20f));
            }
            return anim;
        }

        /// <summary>Ours (environ 1,3 m au garrot, 2,4 m dressé) : massif, pattes épaisses, petites oreilles rondes.</summary>
        public static LegSwingAnimator BuildBear(Transform root, Color fur)
        {
            var model = Pivot("Modèle de l'ours", root, Vector3.zero);
            model.localScale = V(1.9f, 1.6f, 1.5f);
            var anim = BuildWolf(model, fur, new Color(0.05f, 0.04f, 0.03f));
            anim.strideLength *= 0.7f;
            anim.fullSpeed = 5f;
            anim.headAttackAngle = 20f;
            anim.lungeDistance = 0.35f;
            if (anim.tail != null) anim.tail.localScale = V(0.6f, 0.6f, 0.2f);
            if (anim.body != null)
                P(PrimitiveType.Sphere, "Bosse", anim.body, V(0f, 0.25f, 0.3f), V(0.55f, 0.35f, 0.5f), fur);
            if (anim.head != null)
                foreach (var x in new[] { -1f, 1f })
                    P(PrimitiveType.Sphere, "Oreille ronde", anim.head, V(x * 0.15f, 0.3f, 0.05f), V(0.1f, 0.1f, 0.06f), Dark(fur, 0.3f));
            return anim;
        }

        /// <summary>Araignée géante (environ 1,8 m d'envergure) : corps, abdomen, huit pattes. « scale » ~2,2 = la Reine.</summary>
        public static LegSwingAnimator BuildSpider(Transform root, Color body, Color eyes, float scale = 1f)
        {
            var model = Pivot("Modèle de l'araignée", root, Vector3.zero);
            model.localScale = Vector3.one * scale;
            Color dark = Dark(body, 0.4f);

            var torso = Pivot("Corps", model, V(0f, 0.45f, 0f));
            P(PrimitiveType.Sphere, "Céphalothorax", torso, V(0f, 0f, 0.25f), V(0.5f, 0.35f, 0.55f), body);
            P(PrimitiveType.Sphere, "Abdomen", torso, V(0f, 0.12f, -0.45f), V(0.75f, 0.6f, 0.9f), dark);
            P(PrimitiveType.Cube, "Marque", torso, V(0f, 0.42f, -0.45f), V(0.2f, 0.02f, 0.35f), new Color(0.7f, 0.15f, 0.12f));
            var head = Pivot("Tête", torso, V(0f, 0.05f, 0.5f));
            for (int i = 0; i < 4; i++)
                P(PrimitiveType.Sphere, "Œil", head, V(-0.09f + i * 0.06f, 0.08f, 0.05f), Vector3.one * 0.05f, eyes);
            foreach (var x in new[] { -1f, 1f })
                P(PrimitiveType.Cube, "Crochet", head, V(x * 0.06f, -0.1f, 0.08f), V(0.04f, 0.14f, 0.04f), new Color(0.1f, 0.08f, 0.06f), V(20f, 0f, 0f));

            var anim = model.gameObject.AddComponent<LegSwingAnimator>();
            anim.body = torso;
            anim.head = head;
            anim.strideLength = 0.9f;
            anim.fullSpeed = 5f;
            anim.headAttackAngle = 30f;
            anim.bobHeight = 0.02f;
            // Huit pattes, en deux groupes qui alternent.
            for (int i = 0; i < 4; i++)
                foreach (var side in new[] { -1f, 1f })
                {
                    var pivot = Pivot("Patte", model, V(side * 0.22f, 0.45f, 0.4f - i * 0.22f));
                    pivot.localRotation = Quaternion.Euler(0f, side * (60f - i * 35f), 0f);
                    var upper = P(PrimitiveType.Cube, "Cuisse", pivot, V(side * 0.3f, 0.1f, 0f), V(0.6f, 0.06f, 0.06f), body);
                    upper.transform.localRotation = Quaternion.Euler(0f, 0f, side * 25f);
                    P(PrimitiveType.Cube, "Tibia", pivot, V(side * 0.62f, -0.18f, 0f), V(0.06f, 0.55f, 0.06f), dark);
                    anim.limbs.Add(new LegSwingAnimator.Limb { pivot = pivot, phaseOffset = (i + (side > 0 ? 1 : 0)) % 2 * 0.5f, amplitude = 18f });
                }
            return anim;
        }

        /// <summary>Golem de pierre (environ 4,5 m) : jambes et bras animés, bras levés pour frapper.</summary>
        public static LegSwingAnimator BuildGolem(Transform root, Color moss, Color stone, Color eyes)
        {
            var anim = root.gameObject.AddComponent<LegSwingAnimator>();

            foreach (var x in new[] { -1f, 1f })
            {
                var hip = Pivot("Hanche", root, V(x * 0.55f, 1.4f, 0f));
                P(PrimitiveType.Cube, "Jambe", hip, V(0f, -0.7f, 0f), V(0.75f, 1.4f, 0.75f), stone);
                anim.limbs.Add(new LegSwingAnimator.Limb { pivot = hip, phaseOffset = x < 0f ? 0f : 0.5f, amplitude = 22f });
            }

            var body = Pivot("Buste", root, V(0f, 1.4f, 0f));
            P(PrimitiveType.Cube, "Torse", body, V(0f, 1.1f, 0f), V(2f, 2.2f, 1.4f), moss);
            P(PrimitiveType.Cube, "Mousse", body, V(0.45f, 1.8f, 0.71f), V(0.7f, 0.45f, 0.05f), Dark(moss, 0.25f));
            P(PrimitiveType.Cube, "Fissure", body, V(-0.4f, 0.9f, 0.71f), V(0.08f, 0.8f, 0.04f), Dark(stone, 0.5f));

            var head = Pivot("Tête", body, V(0f, 2.2f, 0f));
            P(PrimitiveType.Cube, "Crâne", head, V(0f, 0.45f, 0.1f), V(1f, 0.9f, 1f), moss);
            foreach (var x in new[] { -1f, 1f })
                P(PrimitiveType.Sphere, "Œil", head, V(x * 0.25f, 0.55f, 0.62f), Vector3.one * 0.18f, eyes);

            foreach (var x in new[] { -1f, 1f })
            {
                var shoulder = Pivot("Épaule", body, V(x * 1.45f, 1.9f, 0f));
                P(PrimitiveType.Cube, "Bras", shoulder, V(0f, -1f, 0f), V(0.65f, 2f, 0.65f), stone);
                P(PrimitiveType.Cube, "Poing", shoulder, V(0f, -2.1f, 0.05f), V(0.85f, 0.6f, 0.85f), stone);
                // Le bras se balance à l'opposé de la jambe du même côté.
                anim.limbs.Add(new LegSwingAnimator.Limb
                    { pivot = shoulder, phaseOffset = x < 0f ? 0.5f : 0f, amplitude = 15f, isArm = true });
            }

            anim.body = body;
            anim.head = head;
            anim.strideLength = 2.4f;
            anim.fullSpeed = 3.2f;
            anim.bobHeight = 0.08f;
            anim.headAttackAngle = 0f;
            anim.lungeDistance = 0.15f;
            anim.attackDuration = 0.7f;
            return anim;
        }

        // ================================================================== Objets

        /// <summary>Choisit la forme d'un objet (celle de sa fiche, ou une forme d'après sa catégorie).</summary>
        public static ItemShape ResolveShape(ItemData item)
        {
            if (item.shape != ItemShape.Auto) return item.shape;
            switch (item.category)
            {
                case ItemCategory.Tool:
                    return item.toolType == ToolType.Axe ? ItemShape.Axe
                         : item.toolType == ToolType.Pickaxe ? ItemShape.Pickaxe
                         : ItemShape.Club;
                case ItemCategory.Weapon: return ItemShape.Sword;
                case ItemCategory.Armor: return ItemShape.Armor;
                case ItemCategory.Currency: return ItemShape.Coin;
                case ItemCategory.Consumable: return ItemShape.Potion;
                default: return ItemShape.Cube;
            }
        }

        /// <summary>Les formes « longues » qui se tiennent en main (posées en biais au sol).</summary>
        public static bool IsHandHeld(ItemShape shape) =>
            shape == ItemShape.Axe || shape == ItemShape.Pickaxe || shape == ItemShape.Sword ||
            shape == ItemShape.Dagger || shape == ItemShape.Club || shape == ItemShape.Bow;

        /// <summary>
        /// Construit le modèle d'un objet, enfant de « parent ».
        /// Outils et armes : origine = point de prise en main, manche vers +Y.
        /// Autres objets : à peu près centrés sur l'origine.
        /// </summary>
        public static GameObject BuildItem(ItemData item, Transform parent)
        {
            if (item == null) return null;

            if (item.modelPrefab != null)
            {
                var instance = Object.Instantiate(item.modelPrefab, parent, false);
                instance.name = "Modèle - " + item.displayName;
                foreach (var col in instance.GetComponentsInChildren<Collider>()) col.enabled = false;
                return instance;
            }

            var root = new GameObject("Modèle - " + item.displayName).transform;
            root.SetParent(parent, false);
            Color c = item.worldColor;

            switch (ResolveShape(item))
            {
                case ItemShape.Axe: Axe(root, c); break;
                case ItemShape.Pickaxe: Pickaxe(root, c); break;
                case ItemShape.Sword: Blade(root, c, 0.72f); break;
                case ItemShape.Dagger: Blade(root, c, 0.38f); break;
                case ItemShape.Club: Club(root, c); break;
                case ItemShape.Log: Log(root, c); break;
                case ItemShape.Rock: Rock(root, c); break;
                case ItemShape.Ore: Ore(root, c); break;
                case ItemShape.Ingot: Ingot(root, c); break;
                case ItemShape.Hide: Hide(root, c); break;
                case ItemShape.Fang: Fang(root, c); break;
                case ItemShape.Crystal: Crystal(root, c); break;
                case ItemShape.Coin: Coins(root, c); break;
                case ItemShape.Potion: Potion(root, c); break;
                case ItemShape.Bandage: Bandage(root, c); break;
                case ItemShape.Berries: Berries(root, c); break;
                case ItemShape.Meat: Meat(root, c); break;
                case ItemShape.Flask: Flask(root, c); break;
                case ItemShape.Armor: ArmorPiece(root, c); break;
                case ItemShape.Herb: Herb(root, c); break;
                case ItemShape.Bow: Bow(root, c); break;
                case ItemShape.Arrow: Arrows(root, c); break;
                default: P(PrimitiveType.Cube, "Objet", root, Vector3.zero, Vector3.one * 0.3f, c); break;
            }
            return root.gameObject;
        }

        // --- Outils et armes (manche vers +Y, prise en main à l'origine)

        private static void Axe(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Manche", r, V(0f, 0.28f, 0f), V(0.05f, 0.38f, 0.05f), HandleWood);
            P(PrimitiveType.Cube, "Fer", r, V(0f, 0.56f, 0.09f), V(0.05f, 0.16f, 0.2f), c);
            P(PrimitiveType.Cube, "Tranchant", r, V(0f, 0.56f, 0.2f), V(0.045f, 0.22f, 0.04f), Light(c, 0.35f));
        }

        private static void Pickaxe(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Manche", r, V(0f, 0.28f, 0f), V(0.05f, 0.38f, 0.05f), HandleWood);
            P(PrimitiveType.Cube, "Fer", r, V(0f, 0.64f, 0f), V(0.06f, 0.07f, 0.42f), c);
            P(PrimitiveType.Cube, "Pointe", r, V(0f, 0.6f, 0.25f), V(0.05f, 0.05f, 0.14f), Light(c, 0.3f), V(25f, 0f, 0f));
            P(PrimitiveType.Cube, "Pointe", r, V(0f, 0.6f, -0.25f), V(0.05f, 0.05f, 0.14f), Light(c, 0.3f), V(-25f, 0f, 0f));
        }

        private static void Blade(Transform r, Color c, float length)
        {
            P(PrimitiveType.Sphere, "Pommeau", r, V(0f, -0.1f, 0f), Vector3.one * 0.07f, DarkMetal);
            P(PrimitiveType.Cylinder, "Poignée", r, Vector3.zero, V(0.04f, 0.09f, 0.04f), LeatherBrown);
            P(PrimitiveType.Cube, "Garde", r, V(0f, 0.11f, 0f), V(0.05f, 0.04f, 0.26f), DarkMetal);
            P(PrimitiveType.Cube, "Lame", r, V(0f, 0.13f + length * 0.5f, 0f), V(0.02f, length, 0.07f), c);
            P(PrimitiveType.Cube, "Pointe", r, V(0f, 0.13f + length, 0f), V(0.02f, 0.05f, 0.05f), c, V(45f, 0f, 0f));
        }

        // L'arc se tient par le milieu : les branches montent et descendent, la corde est à l'arrière (-Z).
        private static void Bow(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Poignée", r, Vector3.zero, V(0.045f, 0.08f, 0.045f), LeatherBrown);
            foreach (var y in new[] { -1f, 1f })
            {
                P(PrimitiveType.Cube, "Branche", r, V(0f, y * 0.25f, 0.03f), V(0.035f, 0.36f, 0.035f), c, V(y * -10f, 0f, 0f));
                P(PrimitiveType.Cube, "Pointe", r, V(0f, y * 0.47f, -0.01f), V(0.03f, 0.12f, 0.03f), Dark(c, 0.25f), V(y * -35f, 0f, 0f));
            }
            P(PrimitiveType.Cube, "Corde", r, V(0f, 0f, -0.045f), V(0.008f, 1.02f, 0.008f), new Color(0.9f, 0.88f, 0.8f));
        }

        /// <summary>Une flèche seule (pour les projectiles) : pointe vers +Z.</summary>
        public static GameObject BuildArrow(Transform parent, Color fletching)
        {
            var root = new GameObject("Flèche").transform;
            root.SetParent(parent, false);
            P(PrimitiveType.Cube, "Hampe", root, Vector3.zero, V(0.02f, 0.02f, 0.7f), HandleWood);
            P(PrimitiveType.Cube, "Pointe", root, V(0f, 0f, 0.37f), V(0.035f, 0.035f, 0.07f), DarkMetal, V(0f, 0f, 45f));
            P(PrimitiveType.Cube, "Empenne", root, V(0f, 0f, -0.3f), V(0.07f, 0.005f, 0.1f), fletching);
            P(PrimitiveType.Cube, "Empenne", root, V(0f, 0f, -0.3f), V(0.005f, 0.07f, 0.1f), fletching);
            return root.gameObject;
        }

        // Un petit fagot de flèches (au sol, dans l'inventaire).
        private static void Arrows(Transform r, Color c)
        {
            for (int i = 0; i < 3; i++)
            {
                var arrow = BuildArrow(r, c).transform;
                arrow.localPosition = V((i - 1) * 0.03f, 0f, 0f);
                arrow.localRotation = Quaternion.Euler(0f, (i - 1) * 6f, 0f);
                arrow.localScale = Vector3.one * 0.6f;
            }
        }

        private static void Club(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Manche", r, V(0f, 0.12f, 0f), V(0.05f, 0.22f, 0.05f), Dark(c, 0.2f));
            P(PrimitiveType.Cylinder, "Tête", r, V(0f, 0.5f, 0f), V(0.13f, 0.2f, 0.13f), c);
            P(PrimitiveType.Sphere, "Bout", r, V(0f, 0.7f, 0f), Vector3.one * 0.14f, c);
            P(PrimitiveType.Cube, "Nœud", r, V(0.065f, 0.45f, 0f), Vector3.one * 0.05f, Dark(c, 0.3f));
            P(PrimitiveType.Cube, "Nœud", r, V(-0.03f, 0.58f, 0.06f), Vector3.one * 0.05f, Dark(c, 0.3f));
        }

        // --- Ressources

        private static void Log(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Bûche", r, Vector3.zero, V(0.16f, 0.24f, 0.16f), c, V(0f, 0f, 90f));
            foreach (var x in new[] { -0.242f, 0.242f })
                P(PrimitiveType.Cylinder, "Cerne", r, V(x, 0f, 0f), V(0.13f, 0.005f, 0.13f), Light(c, 0.35f), V(0f, 0f, 90f));
            P(PrimitiveType.Cube, "Branche", r, V(0.05f, 0.09f, 0f), V(0.03f, 0.1f, 0.03f), Dark(c, 0.2f), V(0f, 0f, -30f));
        }

        private static void Rock(Transform r, Color c)
        {
            P(PrimitiveType.Sphere, "Pierre", r, Vector3.zero, V(0.32f, 0.22f, 0.28f), c);
            P(PrimitiveType.Sphere, "Caillou", r, V(0.13f, -0.03f, 0.08f), V(0.16f, 0.12f, 0.15f), Dark(c, 0.15f));
        }

        private static void Ore(Transform r, Color c)
        {
            P(PrimitiveType.Sphere, "Roche", r, Vector3.zero, V(0.32f, 0.26f, 0.3f), new Color(0.38f, 0.34f, 0.32f));
            P(PrimitiveType.Cube, "Pépite", r, V(0.1f, 0.08f, 0.06f), Vector3.one * 0.08f, c, V(20f, 30f, 10f));
            P(PrimitiveType.Cube, "Pépite", r, V(-0.08f, 0.06f, 0.09f), Vector3.one * 0.07f, c, V(-15f, 10f, 25f));
            P(PrimitiveType.Cube, "Pépite", r, V(0.02f, 0.1f, -0.1f), Vector3.one * 0.07f, c, V(35f, 45f, 0f));
        }

        private static void Ingot(Transform r, Color c)
        {
            P(PrimitiveType.Cube, "Lingot", r, Vector3.zero, V(0.3f, 0.08f, 0.13f), c);
            P(PrimitiveType.Cube, "Dessus", r, V(0f, 0.05f, 0f), V(0.24f, 0.03f, 0.09f), Light(c, 0.2f));
        }

        private static void Hide(Transform r, Color c)
        {
            P(PrimitiveType.Cube, "Peau", r, Vector3.zero, V(0.42f, 0.025f, 0.32f), c, V(0f, 0f, 3f));
            P(PrimitiveType.Cube, "Rabat", r, V(0.05f, 0.02f, 0.02f), V(0.28f, 0.025f, 0.2f), Dark(c, 0.2f), V(0f, 25f, 0f));
        }

        private static void Fang(Transform r, Color c)
        {
            P(PrimitiveType.Cube, "Croc", r, Vector3.zero, V(0.05f, 0.18f, 0.06f), c, V(0f, 0f, 12f));
            P(PrimitiveType.Cube, "Pointe", r, V(-0.025f, 0.11f, 0f), V(0.035f, 0.07f, 0.045f), c, V(0f, 0f, 28f));
        }

        private static void Crystal(Transform r, Color c)
        {
            P(PrimitiveType.Cube, "Éclat", r, V(0f, 0.04f, 0f), V(0.06f, 0.26f, 0.06f), c, V(0f, 20f, 8f));
            P(PrimitiveType.Cube, "Éclat", r, V(0.05f, 0f, 0.03f), V(0.05f, 0.18f, 0.05f), Light(c, 0.3f), V(15f, 40f, -25f));
            P(PrimitiveType.Cube, "Éclat", r, V(-0.05f, -0.01f, -0.02f), V(0.05f, 0.15f, 0.05f), c, V(-12f, 10f, 28f));
        }

        private static void Coins(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Pièce", r, V(0f, 0f, 0f), V(0.16f, 0.011f, 0.16f), Dark(c, 0.1f));
            P(PrimitiveType.Cylinder, "Pièce", r, V(0.01f, 0.024f, 0.005f), V(0.16f, 0.011f, 0.16f), c);
            P(PrimitiveType.Cylinder, "Pièce", r, V(-0.012f, 0.048f, 0f), V(0.16f, 0.011f, 0.16f), Light(c, 0.2f));
        }

        // --- Consommables

        private static void Potion(Transform r, Color c)
        {
            P(PrimitiveType.Sphere, "Fiole", r, Vector3.zero, Vector3.one * 0.2f, c);
            P(PrimitiveType.Cylinder, "Goulot", r, V(0f, 0.13f, 0f), V(0.07f, 0.05f, 0.07f), new Color(0.85f, 0.9f, 0.95f));
            P(PrimitiveType.Cylinder, "Bouchon", r, V(0f, 0.19f, 0f), V(0.06f, 0.025f, 0.06f), new Color(0.6f, 0.45f, 0.3f));
        }

        private static void Bandage(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Rouleau", r, Vector3.zero, V(0.14f, 0.06f, 0.14f), c, V(0f, 0f, 90f));
            P(PrimitiveType.Cube, "Bande", r, V(0f, -0.06f, 0.09f), V(0.1f, 0.01f, 0.12f), Dark(c, 0.05f));
        }

        private static void Berries(Transform r, Color c)
        {
            foreach (var p in new[] { V(0f, 0f, 0f), V(0.08f, 0f, 0.03f), V(-0.04f, 0f, 0.07f), V(0.03f, 0.07f, 0.03f) })
                P(PrimitiveType.Sphere, "Baie", r, p, Vector3.one * 0.09f, c);
            P(PrimitiveType.Cube, "Feuille", r, V(0f, 0.11f, 0.02f), V(0.1f, 0.01f, 0.06f), new Color(0.25f, 0.55f, 0.2f), V(0f, 30f, 0f));
        }

        // Un petit bouquet : trois feuilles (ou pétales) de la couleur de la plante sur une tige.
        private static void Herb(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Tige", r, V(0f, 0.05f, 0f), V(0.02f, 0.06f, 0.02f), new Color(0.3f, 0.5f, 0.2f));
            for (int i = 0; i < 3; i++)
                P(PrimitiveType.Cube, "Feuille", r, V(0f, 0.12f, 0f), V(0.05f, 0.01f, 0.16f), c, V(20f, i * 60f, 0f));
        }

        private static void Meat(Transform r, Color c)
        {
            P(PrimitiveType.Sphere, "Viande", r, V(-0.03f, 0f, 0f), V(0.26f, 0.16f, 0.2f), c);
            P(PrimitiveType.Cylinder, "Os", r, V(0.17f, 0f, 0f), V(0.04f, 0.1f, 0.04f), Bone, V(0f, 0f, 90f));
            P(PrimitiveType.Sphere, "Bout d'os", r, V(0.27f, 0f, 0f), Vector3.one * 0.07f, Bone);
        }

        private static void Flask(Transform r, Color c)
        {
            P(PrimitiveType.Cylinder, "Gourde", r, Vector3.zero, V(0.16f, 0.1f, 0.16f), c);
            P(PrimitiveType.Cylinder, "Sangle", r, V(0f, 0.03f, 0f), V(0.165f, 0.012f, 0.165f), LeatherBrown);
            P(PrimitiveType.Cylinder, "Goulot", r, V(0f, 0.14f, 0f), V(0.05f, 0.04f, 0.05f), LeatherBrown);
            P(PrimitiveType.Cylinder, "Bouchon", r, V(0f, 0.18f, 0f), V(0.06f, 0.015f, 0.06f), DarkMetal);
        }

        private static void ArmorPiece(Transform r, Color c)
        {
            P(PrimitiveType.Cube, "Plastron", r, Vector3.zero, V(0.4f, 0.42f, 0.2f), c);
            P(PrimitiveType.Cube, "Col", r, V(0f, 0.22f, 0f), V(0.2f, 0.06f, 0.2f), Dark(c, 0.25f));
            foreach (var x in new[] { -0.25f, 0.25f })
                P(PrimitiveType.Cube, "Épaulière", r, V(x, 0.18f, 0f), V(0.14f, 0.07f, 0.2f), Dark(c, 0.15f));
        }

        // ================================================================== Outils

        /// <summary>Boîte qui englobe tous les rendus d'un objet (en coordonnées du monde).</summary>
        public static Bounds WorldBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.3f);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static GameObject P(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
                                    Color color, Vector3? euler = null)
        {
            // Pas de collider : ce sont des décors, les collisions sont gérées par l'objet parent.
            var go = Visuals.Primitive(type, name, parent, position, scale, color, false);
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            return go;
        }

        // ================================================================== Vrai modèle (Mixamo)

        /// <summary>
        /// Place un vrai modèle 3D (rig Humanoid) et lui crée les MÊMES articulations que le modèle
        /// en formes simples (hanches, buste, tête, épaules, prise en main). HumanoidAnimator l'anime
        /// donc tout de suite, sans aucun clip. Le jour où de vrais clips arrivent, AnimatorBridge prendra le relais.
        /// Retourne null si le modèle n'est pas un humanoïde utilisable.
        /// </summary>
        private static HumanoidRig BuildSkinnedHumanoid(Transform parent, HumanoidLook look, GameObject prefab)
        {
            var model = new GameObject("Modèle").transform;
            model.SetParent(parent, false);

            GameObject instance = Object.Instantiate(prefab, model, false);
            instance.name = prefab.name;
            var animator = instance.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Object.Destroy(model.gameObject);
                return null;
            }

            Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
            Transform hips = Bone(HumanBodyBones.Hips), spine = Bone(HumanBodyBones.Spine), head = Bone(HumanBodyBones.Head);
            Transform legL = Bone(HumanBodyBones.LeftUpperLeg), legR = Bone(HumanBodyBones.RightUpperLeg);
            Transform armL = Bone(HumanBodyBones.LeftUpperArm), armR = Bone(HumanBodyBones.RightUpperArm);
            Transform handR = Bone(HumanBodyBones.RightHand);
            if (hips == null || spine == null || head == null || legL == null || legR == null || armL == null || armR == null || handR == null)
            {
                Object.Destroy(model.gameObject);
                return null;
            }

            // Des clips Mixamo reliés (menu IMAGINE > 7) ? L'Animator anime le squelette, intact.
            // Sinon, il ne doit pas toucher aux os : HumanoidAnimator s'en charge « à la main ».
            RuntimeAnimatorController clips = CharacterModelLibrary.Instance.controller;
            bool animated = clips != null;
            animator.enabled = animated;
            if (animated)
            {
                animator.runtimeAnimatorController = clips;
                animator.applyRootMotion = false; // c'est le jeu qui déplace le personnage, pas l'animation
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            // Mise à l'échelle : un humain adulte = baseHeight (1,8 m), puis taille et carrure de la race.
            var renderers = instance.GetComponentsInChildren<Renderer>();
            float height = 0f;
            foreach (var r in renderers) height = Mathf.Max(height, r.bounds.max.y - model.position.y);
            float parentScale = Mathf.Max(0.0001f, model.lossyScale.y);
            if (height > 0.01f) instance.transform.localScale *= CharacterModelLibrary.Instance.baseHeight / (height / parentScale);
            foreach (var r in renderers)
            {
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true; // pas de disparition quand il tombe ou se penche
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            var rig = model.gameObject.AddComponent<HumanoidRig>();
            rig.animated = animated;
            if (animated)
            {
                // Le squelette reste intact (l'Animator le reconnaît par ses os) : on pointe les vrais os.
                rig.hipL = legL; rig.hipR = legR;
                rig.body = spine; rig.head = head;
                rig.shoulderL = armL; rig.shoulderR = armR;
            }
            else
            {
                rig.hipL = JointPivot("Hanche G", legL, model);
                rig.hipR = JointPivot("Hanche D", legR, model);
                rig.body = JointPivot("Buste", spine, model);
                rig.head = JointPivot("Tête", head, model);
                rig.shoulderL = JointPivot("Épaule G", armL, model);
                rig.shoulderR = JointPivot("Épaule D", armR, model);

                // Les modèles Mixamo sont livrés bras à l'horizontale (pose en T) : on baisse les bras le long du corps.
                armL.rotation = Quaternion.AngleAxis(75f, model.forward) * armL.rotation;
                armR.rotation = Quaternion.AngleAxis(-75f, model.forward) * armR.rotation;
            }

            // Prise en main : au creux de la main droite, orientée comme sur le modèle en formes simples.
            Transform finger = Bone(HumanBodyBones.RightMiddleProximal);
            rig.handSocket = new GameObject("Prise en main").transform;
            rig.handSocket.SetParent(handR, false);
            rig.handSocket.position = finger != null ? Vector3.Lerp(handR.position, finger.position, 0.7f) : handR.position;
            rig.handSocket.rotation = model.rotation * Quaternion.Euler(120f, 0f, 0f);
            // Animé : le bras est encore en pose en T ici ; on oriente la prise comme si le bras était baissé
            // (même rotation que le cas « à la main »), pour que l'objet tombe juste une fois le bras le long du corps.
            if (animated) rig.handSocket.rotation = Quaternion.AngleAxis(75f, model.forward) * rig.handSocket.rotation;
            rig.handSocket.localScale = new Vector3(1f / handR.lossyScale.x, 1f / handR.lossyScale.y, 1f / handR.lossyScale.z);

            // Armure : un plastron simple sur le buste (sa couleur vient de l'objet équipé).
            float h = CharacterModelLibrary.Instance.baseHeight / 1.8f;
            rig.armor = new GameObject("Armure").transform;
            rig.armor.SetParent(rig.body, false);
            rig.armor.rotation = model.rotation;
            rig.armor.localScale = new Vector3(1f / rig.body.lossyScale.x, 1f / rig.body.lossyScale.y, 1f / rig.body.lossyScale.z);
            P(PrimitiveType.Cube, "Plastron", rig.armor, V(0f, 0.3f * h, 0.02f), V(0.42f, 0.42f, 0.28f), Color.white);
            foreach (var x in new[] { -0.2f, 0.2f })
                P(PrimitiveType.Cube, "Épaulière", rig.armor, V(x, 0.5f * h, 0f), V(0.18f, 0.08f, 0.2f), Color.white);
            rig.armor.gameObject.SetActive(false);

            // Taille et carrure de la race, appliquées à tout le modèle (comme pour les formes simples).
            model.localScale = new Vector3(look.widthScale, look.heightScale, look.widthScale);
            return rig;
        }

        /// <summary>
        /// Insère une articulation (pivot) juste au-dessus d'un os, orientée comme le personnage :
        /// tourner le pivot autour de X fait balancer l'os d'avant en arrière, exactement
        /// comme les pivots du modèle en formes simples.
        /// </summary>
        private static Transform JointPivot(string name, Transform bone, Transform model)
        {
            var axis = new GameObject(name + " (axe)").transform;
            axis.SetParent(bone.parent, false);
            axis.SetPositionAndRotation(bone.position, model.rotation);
            var pivot = new GameObject(name).transform;
            pivot.SetParent(axis, false);
            bone.SetParent(pivot, true);
            return pivot;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            return t;
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Color Dark(Color c, float amount) => Color.Lerp(c, Color.black, amount);
        private static Color Light(Color c, float amount) => Color.Lerp(c, Color.white, amount);
    }
}
