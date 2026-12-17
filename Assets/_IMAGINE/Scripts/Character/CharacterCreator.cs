using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// ÉCRAN DE CRÉATION DU PERSONNAGE (première partie uniquement), en 3 étapes :
    ///   1. Pseudo     — définitif, visible par tous ;
    ///   2. Race       — son histoire, son INSTINCT (pas de pouvoir) et ses apprentissages futurs ;
    ///   3. Apparence  — genre (Homme / Femme), un modèle par défaut comme point de départ,
    ///                   puis TOUT se personnalise (peau, yeux, cheveux, barbe, tenue, taille, carrure).
    ///
    /// Le vrai personnage du joueur sert d'aperçu : la caméra le filme de face et il tourne sur lui-même.
    /// Le jeu est en pause pendant la création (Time.timeScale = 0).
    ///
    /// Dessiné en IMGUI comme GameHUD : aucun Canvas à préparer.
    /// Pour recréer son personnage pendant les tests : menu IMAGINE > Sauvegarde > Recréer mon personnage.
    /// </summary>
    public class CharacterCreator : MonoBehaviour
    {
        /// <summary>Vrai tant que l'écran est affiché (GameHUD se cache pendant ce temps).</summary>
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        [Tooltip("L'interface est mise à l'échelle par rapport à cette hauteur d'écran.")]
        public float referenceHeight = 720f;
        [Tooltip("Distance de la caméra au personnage pendant la création.")]
        public float cameraDistance = 3.6f;
        [Tooltip("Vitesse de rotation automatique de l'aperçu (degrés par seconde).")]
        public float spinSpeed = 18f;

        private enum Step { Name, Race, Look }

        private static readonly string[] StepTitles = { "1. Pseudo", "2. Race", "3. Apparence" };
        private static readonly string[] HairStyleNames = { "Courts", "Longs", "Queue de cheval", "Rasés" };
        private static readonly string[] OutfitNames = { "Toile écrue", "Brun", "Vert mousse", "Bleu délavé", "Gris", "Rouge brique" };
        private static readonly string[] EyeNames = { "Noirs", "Bruns", "Noisette", "Verts", "Bleus", "Gris", "Ambre" };
        private static readonly string[] Genders = { "Homme", "Femme" };

        private Step step = Step.Name;
        private string nameInput = "";
        private RaceData race;
        private CharacterAppearance look;
        private int presetIndex, skinIndex, hairIndex, outfitIndex, pantsIndex, eyeIndex;
        private bool dirty, customized, focusName = true;

        private GameObject player;
        private PlayerAppearance appearance;
        private PlayerCamera playerCamera;
        private Camera cam;
        private Vector3 frameForward, frameRight;
        private float yaw;
        private bool autoSpin = true;

        private Vector2 raceScroll, lookScroll;
        private float scale = 1f, viewWidth, viewHeight;
        private GUIStyle titleStyle, subtitleStyle, textStyle, smallStyle, fieldStyle, bigButtonStyle, stepStyle;

        // ================================================================== Ouverture / fermeture

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag("Player");
            if (player == null || ProfileStore.Load() != null)
            {
                Destroy(gameObject); // pas de joueur, ou personnage déjà créé
                return;
            }
            Open();
        }

        private void Open()
        {
            IsOpen = true;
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
            Time.timeScale = 0f;      // le monde attend que le personnage soit prêt
            UIState.MenuOpen = true;
        }

        private void Close()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            if (playerCamera != null) playerCamera.enabled = true;
            if (player != null) player.transform.rotation = Quaternion.LookRotation(frameForward);

            UIState.MenuOpen = false;
            if (GameHUD.Instance != null) GameHUD.Instance.Open(GameHUD.Panel.None); // re-verrouille la souris
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // Sécurité : si l'objet disparaît pendant la création (arrêt du jeu), on enlève la pause.
            if (IsOpen)
            {
                IsOpen = false;
                Time.timeScale = 1f;
                UIState.MenuOpen = false;
            }
        }

        private void Confirm()
        {
            string pseudo = nameInput.Trim();
            if (NameRules.Validate(pseudo) != null) { step = Step.Name; return; }

            var profile = new PlayerProfile
            {
                playerName = pseudo,
                raceId = race.id,
                appearance = look.Clone(),
                createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            };
            ProfileStore.Save(profile);
            PlayerAppearance.ApplyProfile(player, profile);

            MessageLog.Add($"Bienvenue dans IMAGINE, {pseudo} !", MessageLog.Good);
            MessageLog.Add("Vous n'avez rien. Survivez, récoltez, apprenez.");
            Close();
        }

        // ================================================================== Choix

        private void SelectRace(RaceData newRace)
        {
            race = newRace;
            ApplyPreset(0);
        }

        private void ApplyPreset(int index)
        {
            presetIndex = Mathf.Clamp(index, 0, Mathf.Max(0, race.presets.Count - 1));
            look = race.presets.Count > 0 ? race.presets[presetIndex].Clone() : new CharacterAppearance();
            skinIndex = IndexOf(race.skinTones, look.skin);
            hairIndex = IndexOf(race.hairColors, look.hair);
            outfitIndex = Mathf.Max(0, Array.IndexOf(RaceCatalog.OutfitColors, look.outfit));
            pantsIndex = Mathf.Max(0, Array.IndexOf(RaceCatalog.PantsColors, look.pants));
            eyeIndex = look.eyes.a > 0f ? Array.IndexOf(RaceCatalog.EyeColors, look.eyes) + 1 : 0; // 0 = couleur de la race
            customized = false;
            dirty = true;
        }

        private static int IndexOf(List<Color> list, Color c)
        {
            int i = list.IndexOf(c);
            return i < 0 ? 0 : i;
        }

        // ================================================================== Aperçu 3D

        private void Update()
        {
            if (!IsOpen || player == null) return;

            // La souris doit rester libre (GameHUD la verrouille en temps normal).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UIState.MenuOpen = true;

            if (dirty && race != null)
            {
                appearance.Rebuild(look.ToLook(race));
                dirty = false;
            }

            // Time.unscaledDeltaTime : le jeu est en pause, mais l'aperçu tourne quand même.
            if (autoSpin) yaw += spinSpeed * Time.unscaledDeltaTime;
            player.transform.rotation = Quaternion.LookRotation(frameForward) * Quaternion.Euler(0f, yaw, 0f);
        }

        private void LateUpdate()
        {
            if (!IsOpen || cam == null || player == null) return;

            // Le personnage est filmé de face, décalé vers la droite de l'écran (le panneau est à gauche).
            float height = race != null ? race.heightScale * look.height : 1f;
            Vector3 target = player.transform.position + Vector3.up * (1f * height);
            Vector3 lookPoint = target + frameRight * 1f;
            Vector3 direction = frameForward;

            float distance = cameraDistance;
            if (Physics.SphereCast(lookPoint, 0.25f, direction, out RaycastHit hit, distance,
                                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(1.2f, hit.distance - 0.05f);

            cam.transform.position = lookPoint + direction * distance + Vector3.up * 0.1f;
            cam.transform.rotation = Quaternion.LookRotation(lookPoint - cam.transform.position);
        }

        // ================================================================== Interface

        private void OnGUI()
        {
            if (!IsOpen || race == null) return;
            EnsureStyles();

            scale = Screen.height / referenceHeight;
            viewWidth = Screen.width / scale;
            viewHeight = referenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // Entrée = étape suivante
            Event e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                if (CanGoNext()) Next();
                e.Use();
            }

            var panel = new Rect(20, 20, 440, viewHeight - 40);
            GUI.Box(panel, "");
            GUI.Box(panel, ""); // deux fois : fond plus opaque
            GUILayout.BeginArea(new Rect(panel.x + 16, panel.y + 12, panel.width - 32, panel.height - 24));

            GUILayout.Label("IMAGINE — Création du personnage", titleStyle);
            DrawSteps();
            GUILayout.Space(8);

            switch (step)
            {
                case Step.Name: DrawNameStep(); break;
                case Step.Race: DrawRaceStep(); break;
                case Step.Look: DrawLookStep(); break;
            }

            GUILayout.FlexibleSpace();
            DrawNavigation();
            GUILayout.EndArea();

            DrawRotateButtons();
        }

        private void DrawSteps()
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < StepTitles.Length; i++)
            {
                string t = StepTitles[i];
                if (i == (int)step) t = $"<color=#ffd54a><b>{t}</b></color>";
                else if (i < (int)step) t = $"<color=#9fd89f>{t}</color>";
                else t = $"<color=#999999>{t}</color>";
                // Largeur mesurée sur le texte : sinon IMGUI rétrécit l'étape en gras et « Pseudo » passe à la ligne (invisible).
                GUILayout.Label(t, stepStyle, GUILayout.Width(stepStyle.CalcSize(new GUIContent(t)).x + 6f));
                if (i < StepTitles.Length - 1) GUILayout.Label("›", stepStyle, GUILayout.Width(12));
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------ 1. Pseudo

        private void DrawNameStep()
        {
            GUILayout.Label("Choisissez votre pseudo", subtitleStyle);
            GUILayout.Label($"{NameRules.MinLength} à {NameRules.MaxLength} caractères : lettres, chiffres, « _ » et « - ». " +
                            "Il est <b>définitif</b> et sera visible par tous les joueurs.", textStyle);
            GUILayout.Space(6);

            GUI.SetNextControlName("Pseudo");
            nameInput = GUILayout.TextField(nameInput, NameRules.MaxLength, fieldStyle, GUILayout.Height(34));
            if (focusName)
            {
                GUI.FocusControl("Pseudo");
                focusName = false;
            }

            string error = NameRules.Validate(nameInput.Trim());
            if (nameInput.Length == 0) GUILayout.Label(" ", textStyle);
            else if (error != null) GUILayout.Label($"<color=#ff8a7a>✖ {error}</color>", textStyle);
            else GUILayout.Label("<color=#7dff7d>✔ Pseudo valide</color>", textStyle);

            GUILayout.Space(4);
            if (GUILayout.Button("Pseudo au hasard", GUILayout.Height(28), GUILayout.Width(170)))
            {
                nameInput = NameRules.RandomName(race);
                GUI.FocusControl(null);
            }

            GUILayout.Space(12);
            GUILayout.Label("<i>En ligne, le serveur vérifiera aussi que personne n'a déjà ce pseudo.</i>", smallStyle);
        }

        // ------------------------------------------------------------------ 2. Race

        private void DrawRaceStep()
        {
            GUILayout.Label("Choisissez votre race", subtitleStyle);

            string family = RaceCatalog.FamilyOf(race);
            int familyIndex = Array.IndexOf(RaceCatalog.FamilyOrder, family);
            int newFamily = GUILayout.SelectionGrid(familyIndex, RaceCatalog.FamilyOrder, 3, GUILayout.Height(60));
            if (newFamily != familyIndex && newFamily >= 0)
            {
                var members = RaceCatalog.InFamily(RaceCatalog.FamilyOrder[newFamily]);
                if (members.Count > 0) SelectRace(members[0]);
            }

            // Les Ferals choisissent leur animal totem.
            var totems = RaceCatalog.InFamily(RaceCatalog.FamilyOf(race));
            if (totems.Count > 1)
            {
                GUILayout.Space(4);
                GUILayout.Label("Animal totem :", textStyle);
                var names = new string[totems.Count];
                for (int i = 0; i < totems.Count; i++) names[i] = totems[i].displayName;
                int current = totems.IndexOf(race);
                int chosen = GUILayout.SelectionGrid(current, names, totems.Count, GUILayout.Height(28));
                if (chosen != current && chosen >= 0) SelectRace(totems[chosen]);
            }

            GUILayout.Space(6);
            raceScroll = GUILayout.BeginScrollView(raceScroll);
            GUILayout.Label(race.FullName, subtitleStyle);
            GUILayout.Label($"<i>{race.lore}</i>", textStyle);

            GUILayout.Space(6);
            GUILayout.Label($"<b>Instinct : {race.instinctName}</b>", textStyle);
            GUILayout.Label(race.instinctText, textStyle);
            foreach (var effect in race.instinct.Describe())
            {
                string color = effect.good ? "#7dff7d" : "#ff8a7a";
                string mark = effect.good ? "▲" : "▼";
                GUILayout.Label($"<color={color}>{mark} {effect.text}</color>", textStyle);
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Apprentissages de prédilection</b> <i>(à acquérir en jouant)</i>", textStyle);
            foreach (var a in race.affinities) GUILayout.Label($"  • {a}", textStyle);

            GUILayout.Space(6);
            GUILayout.Label("<i>Aucun pouvoir au départ : tout le monde commence avec rien. " +
                            "Les capacités s'obtiennent par l'apprentissage.</i>", smallStyle);
            GUILayout.EndScrollView();
        }

        // ------------------------------------------------------------------ 3. Apparence

        private void DrawLookStep()
        {
            GUILayout.Label("Choisissez votre apparence", subtitleStyle);

            // 1) Genre
            GUILayout.BeginHorizontal();
            GUILayout.Label("Genre", textStyle, GUILayout.Width(110));
            int gender = GUILayout.SelectionGrid(look.feminine ? 1 : 0, Genders, 2, GUILayout.Height(30));
            GUILayout.EndHorizontal();
            if (gender != (look.feminine ? 1 : 0)) ChangeGender(gender == 1);

            // 2) Modèles par défaut de ce genre (point de départ, ensuite tout se retouche)
            GUILayout.Space(4);
            GUILayout.Label($"Modèles par défaut — {race.FullName} ({look.GenderName})", textStyle);
            var indices = new List<int>();
            for (int i = 0; i < race.presets.Count; i++)
                if (race.presets[i].feminine == look.feminine) indices.Add(i);
            var names = new string[indices.Count];
            for (int i = 0; i < names.Length; i++) names[i] = race.presets[indices[i]].presetName;
            int selected = indices.IndexOf(presetIndex);
            int chosen = GUILayout.SelectionGrid(selected, names, 2, GUILayout.Height(30));
            if (chosen != selected && chosen >= 0) ApplyPreset(indices[chosen]);

            GUILayout.BeginHorizontal();
            string basis = selected >= 0 ? race.presets[presetIndex].presetName : "aucun";
            GUILayout.Label($"<i>Basé sur : {basis}{(customized ? " (retouché)" : "")}</i>", smallStyle);
            GUILayout.FlexibleSpace();
            GUI.enabled = customized && selected >= 0;
            if (GUILayout.Button("Annuler les retouches", GUILayout.Height(22), GUILayout.Width(160))) ApplyPreset(presetIndex);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            // 3) Retouches
            GUILayout.Space(6);
            GUILayout.Label("<b>Personnaliser</b>", textStyle);
            lookScroll = GUILayout.BeginScrollView(lookScroll);

            string skinLabel = race.scales ? "Écailles" : race.snout || race.tail != TailStyle.None ? "Fourrure" : "Peau";
            int s = Cycle(skinLabel, skinIndex, race.skinTones.Count, $"Teinte {skinIndex + 1}", race.skinTones[skinIndex]);
            if (s != skinIndex) { skinIndex = s; look.skin = race.skinTones[s]; Changed(); }

            Color eyeSwatch = eyeIndex == 0 ? race.eyeColor : RaceCatalog.EyeColors[eyeIndex - 1];
            int e = Cycle("Yeux", eyeIndex, RaceCatalog.EyeColors.Length + 1, eyeIndex == 0 ? "Couleur de la race" : EyeNames[eyeIndex - 1], eyeSwatch);
            if (e != eyeIndex) { eyeIndex = e; look.eyes = e == 0 ? Color.clear : RaceCatalog.EyeColors[e - 1]; Changed(); }

            if (race.hasHair)
            {
                int style = Cycle("Cheveux", (int)look.hairStyle, HairStyleNames.Length, HairStyleNames[(int)look.hairStyle], null);
                if (style != (int)look.hairStyle) { look.hairStyle = (HairStyle)style; Changed(); }

                int h = Cycle("Couleur", hairIndex, race.hairColors.Count, $"Teinte {hairIndex + 1}", race.hairColors[hairIndex]);
                if (h != hairIndex) { hairIndex = h; look.hair = race.hairColors[h]; Changed(); }
            }

            if (race.beardAllowed)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Barbe", textStyle, GUILayout.Width(110));
                bool beard = GUILayout.Toggle(look.beard, look.beard ? " Oui" : " Non", GUILayout.Height(24));
                GUILayout.EndHorizontal();
                if (beard != look.beard) { look.beard = beard; Changed(); }
            }

            int o = Cycle("Tunique", outfitIndex, RaceCatalog.OutfitColors.Length, OutfitNames[outfitIndex], RaceCatalog.OutfitColors[outfitIndex]);
            if (o != outfitIndex) { outfitIndex = o; look.outfit = RaceCatalog.OutfitColors[o]; Changed(); }

            int pi = Cycle("Pantalon", pantsIndex, RaceCatalog.PantsColors.Length, $"Teinte {pantsIndex + 1}", RaceCatalog.PantsColors[pantsIndex]);
            if (pi != pantsIndex) { pantsIndex = pi; look.pants = RaceCatalog.PantsColors[pi]; Changed(); }

            float height = Slider("Taille", look.height, CharacterAppearance.MinHeight, CharacterAppearance.MaxHeight);
            if (Mathf.Abs(height - look.height) > 0.001f) { look.height = height; Changed(); }

            float build = Slider("Carrure", look.build, CharacterAppearance.MinBuild, CharacterAppearance.MaxBuild);
            if (Mathf.Abs(build - look.build) > 0.001f) { look.build = build; Changed(); }

            GUILayout.EndScrollView();

            GUILayout.Space(6);
            GUILayout.Label($"<b>{nameInput.Trim()}</b> — {race.FullName}, {look.GenderName.ToLower()} — {race.instinctName}", textStyle);
        }

        private float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, textStyle, GUILayout.Width(110));
            float v = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(170), GUILayout.Height(24));
            GUILayout.Label($"{(v - 1f) * 100f:+0;-0;0} %", textStyle, GUILayout.Width(50));
            GUILayout.EndHorizontal();
            return v;
        }

        /// <summary>
        /// Change le genre en GARDANT les retouches (peau, yeux, tenue...).
        /// Seule la barbe est retirée en passant à Femme (on peut la remettre si la race le permet).
        /// </summary>
        private void ChangeGender(bool feminine)
        {
            look.feminine = feminine;
            if (feminine) look.beard = false;

            // Le modèle de départ devient le 1er modèle du nouveau genre (pour « Annuler les retouches »).
            for (int i = 0; i < race.presets.Count; i++)
                if (race.presets[i].feminine == feminine) { presetIndex = i; break; }
            Changed();
        }

        private void Changed()
        {
            customized = true;
            dirty = true;
        }

        /// <summary>Ligne « ◄ valeur ► » ; retourne le nouvel index.</summary>
        private int Cycle(string label, int index, int count, string value, Color? swatch)
        {
            if (count <= 0) return index;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, textStyle, GUILayout.Width(110));
            if (GUILayout.Button("◄", GUILayout.Width(30), GUILayout.Height(24))) index = (index - 1 + count) % count;

            if (swatch.HasValue)
            {
                Rect r = GUILayoutUtility.GetRect(22, 22, GUILayout.Width(22), GUILayout.Height(22));
                Color old = GUI.color;
                GUI.color = swatch.Value;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUILayout.Label(value, textStyle, GUILayout.Width(120));

            if (GUILayout.Button("►", GUILayout.Width(30), GUILayout.Height(24))) index = (index + 1) % count;
            GUILayout.EndHorizontal();
            return index;
        }

        // ------------------------------------------------------------------ Navigation

        private bool CanGoNext() => step != Step.Name || NameRules.Validate(nameInput.Trim()) == null;

        private void Next()
        {
            if (step == Step.Look) Confirm();
            else
            {
                if (step == Step.Name) nameInput = nameInput.Trim();
                step++;
            }
        }

        private void DrawNavigation()
        {
            GUILayout.BeginHorizontal();
            if (step > Step.Name && GUILayout.Button("◄ Retour", GUILayout.Height(36), GUILayout.Width(120))) step--;
            GUILayout.FlexibleSpace();

            GUI.enabled = CanGoNext();
            string label = step == Step.Look ? "Entrer dans le monde" : "Suivant ►";
            if (GUILayout.Button(label, bigButtonStyle, GUILayout.Height(36), GUILayout.Width(step == Step.Look ? 200 : 140))) Next();
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawRotateButtons()
        {
            float cx = viewWidth * 0.66f;
            var rect = new Rect(cx - 110, viewHeight - 60, 220, 36);
            GUILayout.BeginArea(rect);
            GUILayout.BeginHorizontal();
            if (GUILayout.RepeatButton("◄", GUILayout.Width(50), GUILayout.Height(32))) { autoSpin = false; yaw += 120f * Time.unscaledDeltaTime; }
            if (GUILayout.Button(autoSpin ? "Stop" : "Tourner", GUILayout.Width(100), GUILayout.Height(32))) autoSpin = !autoSpin;
            if (GUILayout.RepeatButton("►", GUILayout.Width(50), GUILayout.Height(32))) { autoSpin = false; yaw -= 120f * Time.unscaledDeltaTime; }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, richText = true };
            subtitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, richText = true };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true };
            smallStyle = new GUIStyle(textStyle) { fontSize = 11 };
            stepStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = false };
            fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            bigButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
        }
    }
}
