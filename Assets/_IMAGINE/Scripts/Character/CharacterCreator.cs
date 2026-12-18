using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// CRÉATION DU PERSONNAGE (première partie uniquement), en 3 étapes :
    ///   1. Pseudo     — définitif, visible par tous ;
    ///   2. Race       — son histoire, son INSTINCT (pas de pouvoir) et ses apprentissages futurs ;
    ///   3. Apparence  — genre (Homme / Femme), un modèle par défaut comme point de départ,
    ///                   puis TOUT se personnalise (peau, yeux, cheveux, barbe, tenue, taille, carrure).
    ///
    /// Ce script est le CONTRÔLEUR : l'état des choix, l'aperçu 3D (le vrai personnage, filmé de face, qui tourne),
    /// la validation et l'enregistrement du profil. L'affichage est l'écran « Or et cuir » CharacterCreationScreen
    /// (UI Toolkit), qui appelle les méthodes publiques ci-dessous.
    /// Le jeu est en pause pendant la création.
    ///
    /// Pour recréer son personnage pendant les tests : menu IMAGINE > Sauvegarde > Recréer mon personnage.
    /// </summary>
    public class CharacterCreator : MonoBehaviour
    {
        /// <summary>Vrai tant que l'écran est affiché (GameHUD se cache pendant ce temps).</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>La création en cours (null sinon).</summary>
        public static CharacterCreator Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
            Current = null;
            launchEdit = false;
            launchDone = null;
        }

        private static bool launchEdit;
        private static Action launchDone;

        /// <summary>
        /// Ouvre l'écran (appelé par le menu principal).
        /// editExisting : « Personnaliser » un personnage déjà créé (pré-rempli ; le pseudo, lui, est définitif).
        /// onFinished : appelé à la fin (confirmé ou annulé), par exemple pour revenir au menu principal.
        /// </summary>
        public static void Launch(bool editExisting, Action onFinished)
        {
            if (IsOpen) return;
            launchEdit = editExisting;
            launchDone = onFinished;
            new GameObject("Création du personnage").AddComponent<CharacterCreator>();
        }

        [Tooltip("Distance de la caméra au personnage pendant la création.")]
        public float cameraDistance = 3.4f;
        [Tooltip("Vitesse de rotation automatique de l'aperçu (degrés par seconde).")]
        public float spinSpeed = 18f;
        [Tooltip("Vitesse de rotation quand on maintient une flèche (degrés par seconde).")]
        public float manualSpinSpeed = 120f;

        public enum Step { Name, Race, Look }

        public static readonly string[] StepTitles = { "Pseudo", "Race", "Apparence" };
        public static readonly string[] HairStyleNames = { "Courts", "Longs", "Queue de cheval", "Rasés" };
        public static readonly string[] OutfitNames = { "Toile écrue", "Brun", "Vert mousse", "Bleu délavé", "Gris", "Rouge brique" };
        public static readonly string[] EyeNames = { "Noirs", "Bruns", "Noisette", "Verts", "Bleus", "Gris", "Ambre" };

        // ------------------------------------------------------------------ État (lu par l'écran)

        public Step CurrentStep { get; private set; } = Step.Name;
        public bool Editing { get; private set; }
        public string NameInput { get; set; } = "";
        public RaceData Race { get; private set; }
        public CharacterAppearance Look { get; private set; }
        public int PresetIndex { get; private set; }
        public int SkinIndex { get; private set; }
        public int HairIndex { get; private set; }
        public int OutfitIndex { get; private set; }
        public int PantsIndex { get; private set; }
        /// <summary>0 = la couleur de la race, sinon RaceCatalog.EyeColors[EyeIndex - 1].</summary>
        public int EyeIndex { get; private set; }
        public bool Customized { get; private set; }
        public bool AutoSpin { get; set; } = true;
        /// <summary>-1, 0 ou 1 : une flèche de rotation est maintenue.</summary>
        public float ManualSpin { get; set; }

        /// <summary>Le pseudo pose problème ? (null = valide)</summary>
        public string NameError => NameRules.Validate(NameInput.Trim());
        public Step FirstStep => Editing ? Step.Race : Step.Name;
        public bool CanGoBack => CurrentStep > FirstStep;
        public bool CanGoNext => CurrentStep != Step.Name || NameError == null;
        public string SkinLabel => Race != null && Race.scales ? "Écailles" : Race != null && (Race.snout || Race.tail != TailStyle.None) ? "Fourrure" : "Peau";

        /// <summary>L'étape a changé (l'écran reconstruit ses panneaux).</summary>
        public event Action StepChanged;
        /// <summary>La race, le genre ou le modèle de départ ont changé (l'écran reconstruit les réglages).</summary>
        public event Action RaceOrModelChanged;

        // ------------------------------------------------------------------ Interne

        private PlayerProfile editedProfile;
        private Action onFinished;
        private bool dirty;
        private GameObject player;
        private PlayerAppearance appearance;
        private PlayerCamera playerCamera;
        private Camera cam;
        private Vector3 frameForward, frameRight;
        private float yaw;

        // ================================================================== Ouverture / fermeture

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag("Player");
            Editing = launchEdit;
            onFinished = launchDone;
            launchEdit = false;
            launchDone = null;
            editedProfile = Editing ? ProfileStore.Load() : null;
            if (player == null || (!Editing && ProfileStore.Load() != null) || (Editing && editedProfile == null))
            {
                Destroy(gameObject); // pas de joueur, personnage déjà créé, ou rien à personnaliser
                return;
            }
            Open();
            if (Editing) Prefill(editedProfile);

            // L'écran « Or et cuir ».
            var ui = UI.ImagineUI.Instance != null ? UI.ImagineUI.Instance : UI.ImagineUI.Create(false);
            ui.Push(new UI.CharacterCreationScreen(this));
        }

        private void Open()
        {
            IsOpen = true;
            Current = this;
            appearance = player.GetComponent<PlayerAppearance>();
            if (appearance == null) appearance = player.AddComponent<PlayerAppearance>();

            cam = Camera.main;
            if (cam != null)
            {
                playerCamera = cam.GetComponent<PlayerCamera>();
                if (playerCamera != null) playerCamera.enabled = false;
            }

            frameForward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            if (frameForward.sqrMagnitude < 0.01f) frameForward = Vector3.forward;
            frameRight = Vector3.Cross(Vector3.up, frameForward);

            SelectRace(RaceCatalog.Default);
            UIState.MenuOpen = true;
        }

        private void Close()
        {
            IsOpen = false;
            if (Current == this) Current = null;
            if (playerCamera != null) playerCamera.enabled = true;
            if (player != null) player.transform.rotation = Quaternion.LookRotation(frameForward);

            if (UI.ImagineUI.Instance != null) UI.ImagineUI.Instance.CloseAll(); // fin de la pause, souris re-verrouillée
            Destroy(gameObject);
            Action done = onFinished;
            onFinished = null;
            done?.Invoke();
        }

        /// <summary>« Personnaliser » : on repart du personnage existant (race, apparence) ; le pseudo ne change pas.</summary>
        private void Prefill(PlayerProfile profile)
        {
            RaceData saved = RaceCatalog.Find(profile.raceId);
            if (saved != null) SelectRace(saved);
            if (profile.appearance != null)
            {
                Look = profile.appearance.Clone();
                ReadIndices();
                Customized = true;
                dirty = true;
            }
            NameInput = profile.playerName;
            CurrentStep = Step.Race;
        }

        private void OnDestroy()
        {
            // Sécurité : si l'objet disparaît pendant la création (arrêt du jeu), on rend la main au jeu.
            if (!IsOpen) return;
            IsOpen = false;
            if (Current == this) Current = null;
            UIState.MenuOpen = false;
            if (UI.ImagineUI.Instance != null) UI.ImagineUI.Instance.CloseAll();
        }

        // ================================================================== Navigation

        public void Next()
        {
            if (!CanGoNext) return;
            if (CurrentStep == Step.Look) { Confirm(); return; }
            if (CurrentStep == Step.Name) NameInput = NameInput.Trim();
            CurrentStep++;
            StepChanged?.Invoke();
        }

        public void Back()
        {
            if (!CanGoBack) return;
            CurrentStep--;
            StepChanged?.Invoke();
        }

        /// <summary>« Personnaliser » abandonné : le personnage reprend son apparence d'avant.</summary>
        public void Cancel()
        {
            if (!Editing) return;
            if (editedProfile != null) PlayerAppearance.ApplyProfile(player, editedProfile);
            Close();
        }

        private void Confirm()
        {
            string pseudo = NameInput.Trim();
            if (NameRules.Validate(pseudo) != null)
            {
                CurrentStep = Step.Name;
                StepChanged?.Invoke();
                return;
            }

            var profile = new PlayerProfile
            {
                playerName = pseudo,
                raceId = Race.id,
                appearance = Look.Clone(),
                createdAt = Editing && editedProfile != null ? editedProfile.createdAt : DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            };
            ProfileStore.Save(profile);
            PlayerAppearance.ApplyProfile(player, profile);

            if (Editing) MessageLog.Add($"{pseudo} a changé d'apparence.", MessageLog.Good);
            else
            {
                MessageLog.Add($"Bienvenue dans IMAGINE, {pseudo} !", MessageLog.Good);
                MessageLog.Add("Vous n'avez rien. Survivez, récoltez, apprenez.");
            }
            Close();
        }

        // ================================================================== Choix

        public void RandomName() => NameInput = NameRules.RandomName(Race);

        /// <summary>Choisit une famille (Humain, Elfe... Feral) : sa première race.</summary>
        public void SelectFamily(string family)
        {
            if (Race != null && RaceCatalog.FamilyOf(Race) == family) return;
            var members = RaceCatalog.InFamily(family);
            if (members.Count > 0) SelectRace(members[0]);
        }

        public void SelectRace(RaceData newRace)
        {
            if (newRace == null) return;
            Race = newRace;
            ApplyPreset(0);
        }

        public void ApplyPreset(int index)
        {
            PresetIndex = Mathf.Clamp(index, 0, Mathf.Max(0, Race.presets.Count - 1));
            Look = Race.presets.Count > 0 ? Race.presets[PresetIndex].Clone() : new CharacterAppearance();
            ReadIndices();
            Customized = false;
            dirty = true;
            RaceOrModelChanged?.Invoke();
        }

        /// <summary>Les modèles par défaut du genre actuel (indices dans Race.presets).</summary>
        public List<int> PresetsOfGender()
        {
            var list = new List<int>();
            for (int i = 0; i < Race.presets.Count; i++)
                if (Race.presets[i].feminine == Look.feminine) list.Add(i);
            return list;
        }

        /// <summary>
        /// Change le genre en GARDANT les retouches (peau, yeux, tenue...).
        /// Seule la barbe est retirée en passant à Femme (on peut la remettre si la race le permet).
        /// </summary>
        public void SetGender(bool feminine)
        {
            if (Look.feminine == feminine) return;
            Look.feminine = feminine;
            if (feminine) Look.beard = false;
            // Le modèle de départ devient le 1er modèle du nouveau genre (pour « Annuler les retouches »).
            for (int i = 0; i < Race.presets.Count; i++)
                if (Race.presets[i].feminine == feminine) { PresetIndex = i; break; }
            Changed();
            RaceOrModelChanged?.Invoke();
        }

        public void SetSkin(int i) { SkinIndex = Wrap(i, Race.skinTones.Count); Look.skin = Race.skinTones[SkinIndex]; Changed(); }
        public void SetHairColor(int i) { HairIndex = Wrap(i, Race.hairColors.Count); Look.hair = Race.hairColors[HairIndex]; Changed(); }
        public void SetHairStyle(int i) { Look.hairStyle = (HairStyle)Wrap(i, HairStyleNames.Length); Changed(); }
        public void SetBeard(bool on) { Look.beard = on; Changed(); }
        public void SetOutfit(int i) { OutfitIndex = Wrap(i, RaceCatalog.OutfitColors.Length); Look.outfit = RaceCatalog.OutfitColors[OutfitIndex]; Changed(); }
        public void SetPants(int i) { PantsIndex = Wrap(i, RaceCatalog.PantsColors.Length); Look.pants = RaceCatalog.PantsColors[PantsIndex]; Changed(); }
        public void SetHeight(float v) { Look.height = Mathf.Clamp(v, CharacterAppearance.MinHeight, CharacterAppearance.MaxHeight); Changed(); }
        public void SetBuild(float v) { Look.build = Mathf.Clamp(v, CharacterAppearance.MinBuild, CharacterAppearance.MaxBuild); Changed(); }

        public void SetEyes(int i)
        {
            EyeIndex = Wrap(i, RaceCatalog.EyeColors.Length + 1);
            Look.eyes = EyeIndex == 0 ? Color.clear : RaceCatalog.EyeColors[EyeIndex - 1];
            Changed();
        }

        public Color EyeSwatch(int i) => i == 0 ? Race.eyeColor : RaceCatalog.EyeColors[i - 1];

        private void Changed()
        {
            Customized = true;
            dirty = true;
        }

        private void ReadIndices()
        {
            SkinIndex = IndexOf(Race.skinTones, Look.skin);
            HairIndex = IndexOf(Race.hairColors, Look.hair);
            OutfitIndex = Mathf.Max(0, Array.IndexOf(RaceCatalog.OutfitColors, Look.outfit));
            PantsIndex = Mathf.Max(0, Array.IndexOf(RaceCatalog.PantsColors, Look.pants));
            EyeIndex = Look.eyes.a > 0f ? Array.IndexOf(RaceCatalog.EyeColors, Look.eyes) + 1 : 0; // 0 = couleur de la race
        }

        private static int IndexOf(List<Color> list, Color c)
        {
            int i = list.IndexOf(c);
            return i < 0 ? 0 : i;
        }

        private static int Wrap(int i, int count) => count <= 0 ? 0 : (i % count + count) % count;

        /// <summary>Tourner l'aperçu à la souris (glisser sur le personnage).</summary>
        public void AddYaw(float degrees)
        {
            AutoSpin = false;
            yaw += degrees;
        }

        // ================================================================== Aperçu 3D

        private void Update()
        {
            if (!IsOpen || player == null) return;
            UIState.MenuOpen = true;

            if (dirty && Race != null)
            {
                appearance.Rebuild(Look.ToLook(Race));
                dirty = false;
            }

            // Time.unscaledDeltaTime : le jeu est en pause, mais l'aperçu tourne quand même.
            if (Mathf.Abs(ManualSpin) > 0.01f)
            {
                AutoSpin = false;
                yaw += ManualSpin * manualSpinSpeed * Time.unscaledDeltaTime;
            }
            else if (AutoSpin) yaw += spinSpeed * Time.unscaledDeltaTime;
            player.transform.rotation = Quaternion.LookRotation(frameForward) * Quaternion.Euler(0f, yaw, 0f);
        }

        private void LateUpdate()
        {
            if (!IsOpen || cam == null || player == null) return;

            // Le personnage est filmé de face, au centre de l'écran (les panneaux sont à gauche et à droite).
            float height = Race != null ? Race.heightScale * Look.height : 1f;
            Vector3 target = player.transform.position + Vector3.up * (0.95f * height);
            Vector3 lookPoint = target;
            Vector3 direction = frameForward;

            float distance = cameraDistance;
            if (Physics.SphereCast(lookPoint, 0.25f, direction, out RaycastHit hit, distance,
                                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(1.2f, hit.distance - 0.05f);

            cam.transform.position = lookPoint + direction * distance + Vector3.up * 0.15f;
            cam.transform.rotation = Quaternion.LookRotation(lookPoint - cam.transform.position);
        }
    }
}
