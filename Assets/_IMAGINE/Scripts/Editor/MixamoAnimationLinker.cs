using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Imagine.EditorTools
{
    /// <summary>
    /// IMAGINE > 7. Relier les animations Mixamo
    ///
    /// 1. Règle l'import des clips Mixamo rangés dans Art/Characters/Mixamo/Animations/ :
    ///    rig Humanoid, un seul clip nommé comme le fichier, en boucle ou non, sans déplacement du corps
    ///    par l'animation (c'est le jeu qui déplace les personnages : CharacterController, PNJ...).
    /// 2. Fabrique l'Animator Controller « ImagineHumanoid » (repos, marche, course, saut, chute,
    ///    réception, coups reçus, morts, relevé) piloté par AnimatorBridge (Speed, Grounded, Dead, Hurt, Jump...).
    /// 3. Le relie à la bibliothèque des personnages (CharacterModelLibrary) : les personnages Mixamo
    ///    sont alors animés par ces clips au lieu de l'animation « à la main » (HumanoidAnimator).
    ///
    /// Le dossier Mixamo n'est pas versionné (licence) : relance ce menu sur un autre PC après avoir copié les fichiers.
    /// Voir docs/05_ANIMATIONS.md.
    /// </summary>
    public static class MixamoAnimationLinker
    {
        public const string Folder = "Assets/_IMAGINE/Art/Characters/Mixamo/Animations/";
        private const string ControllerPath = Folder + "ImagineHumanoid.controller";
        private const string MaskPath = Folder + "HautDuCorps.mask";

        // Les clips attendus. Un clip manquant : l'état correspondant est simplement absent (ou remplacé).
        private const string Idle = "Breathing Idle", StartWalk = "Start Walking", Walk = "Walking", Run = "Running";
        /// <summary>Vitesse (m/s) au-dessus de laquelle on retombe directement dans la course, sans réception.</summary>
        private const float RunningLanding = 2.5f;
        /// <summary>Vitesse (m/s) sous laquelle un coup se joue sur tout le corps (pieds compris).</summary>
        private const float StillSpeed = 0.5f;
        private const string Jump = "Jump", Fall = "Falling Idle", Land = "Falling To Landing", StandUp = "Standing Up";
        private static readonly string[] Hurts = { "Standing React Large From Left", "Standing React Large From Right", "Standing React Large From Left 2" };
        private static readonly string[] Deaths = { "Falling Back Death", "Sword And Shield Death", "Sword And Shield Death 2" };

        // Priorité 2 : les actions.
        private static readonly string[] Punches = { "Punching", "Hook", "Hook Punch" };
        private static readonly string[] Slashes = { "Sword And Shield Slash", "Sword And Shield Slash 2", "Sword And Shield Slash 3" };
        private static readonly string[] SwordAttacks = { "Sword And Shield Attack 1", "Sword And Shield Attack 2", "Sword And Shield Attack 3", "Sword And Shield Attack 4" };
        private static readonly string[] Blocks = { "Sword And Shield Block 1", "Sword And Shield Block 2" };
        private const string ArmedIdle = "Sword And Shield Idle", ArmedRun = "Sword And Shield Run", ArmedRun2 = "Sword And Shield Run 2";
        // La garde (clic droit) : bouclier levé, pas de côté (Strafe : vers la gauche, Strafe 2 : vers la droite),
        // pivots sur place (Turn : vers la droite, Turn 2 : vers la gauche, ~100° en 0,93 s).
        private const string BlockIdle = "Sword And Shield Block Idle", StrafeLeft = "Sword And Shield Strafe", StrafeRight = "Sword And Shield Strafe 2";
        private const string TurnRight = "Sword And Shield Turn", TurnLeft = "Sword And Shield Turn 2";
        /// <summary>Rotation (degrés/s) à partir de laquelle on pivote sur place, et sous laquelle on s'arrête.</summary>
        private const float TurnStart = 70f, TurnStop = 25f;
        /// <summary>Les pivots : la rotation du clip ne reste pas dans la pose (c'est le jeu qui tourne le personnage).</summary>
        private static readonly HashSet<string> FreeRotation = new HashSet<string> { TurnRight, TurnLeft };
        private const string Draw = "Draw Sword", Sheath = "Sheath Sword";
        private const string PickUp = "Picking Up", PickFruit = "Pick Fruit", Drinking = "Drinking", Kneeling = "Kneeling", SittingDrinking = "Sitting Drinking";

        // Priorité 3 : la vie du village.
        private const string SittingIdle = "Sitting Idle", Sleeping = "Sleeping Idle", Lifting = "Lifting Object", PickObject = "Picking Up Object";
        private const string LookAround = "Looking Around", Terrified = "Terrified", Arguing = "Standing Arguing", Waving = "Waving", Pointing = "Pointing";
        private static readonly string[] Talks = { "Talking", "Talking 2", "Talking 3" };
        private static readonly string[] Sits = { SittingIdle, SittingDrinking };

        /// <summary>Les gestes du haut du corps pendant qu'on parle (on peut marcher en même temps) : clip(s) et actions.</summary>
        private static readonly (string label, string[] clips, ActionType[] actions)[] Gestures =
        {
            ("Parler", Talks, new[] { ActionType.Talk, ActionType.Trade, ActionType.TellStory }),
            ("Interpeller", new[] { Arguing }, new[] { ActionType.CallOut, ActionType.Announce, ActionType.CallForHelp }),
            ("Saluer", new[] { Waving }, new[] { ActionType.Greet, ActionType.Wave, ActionType.Cheer }),
            ("Montrer", new[] { Pointing }, new[] { ActionType.Point }),
        };

        /// <summary>Les actions du corps entier : un clip, et les actions du jeu (triggers) qui le jouent.</summary>
        /// <summary>Le minutage des clips trop lents pour le jeu : où commencer (0..1), à quelle vitesse, quand rendre la main (0..1).
        /// « Picking Up » dure 9,5 s et la main n'atteint le sol qu'à 2,2 s : l'objet a disparu bien avant.</summary>
        private static readonly Dictionary<string, (float offset, float speed, float exit)> BodyTiming = new Dictionary<string, (float, float, float)>
        {
            { PickUp, (0.15f, 3.5f, 0.45f) },       // la main au sol en 0,3 s, debout en 0,9 s
            { PickObject, (0.4f, 2f, 0.85f) },
        };

        private static readonly (string state, string clip, ActionType[] actions)[] BodyActions =
        {
            ("Ramasser", PickUp, new[] { ActionType.Pickup, ActionType.FetchWater }),
            ("Prendre", PickObject, new[] { ActionType.Stock, ActionType.Serve, ActionType.CollectEggs }),
            ("Soulever", Lifting, new[] { ActionType.LoadCart, ActionType.UnloadCart, ActionType.CarryLoad, ActionType.OpenStall, ActionType.CloseStall, ActionType.HarnessAnimal }),
            ("Regarder autour", LookAround, new[] { ActionType.Worry, ActionType.Inspect, ActionType.Track }),
            ("Terreur", Terrified, new[] { ActionType.Flee }),
            ("Cueillir", PickFruit, new[] { ActionType.Harvest, ActionType.Gather }),
            ("Boire", Drinking, new[] { ActionType.Drink, ActionType.Eat, ActionType.Heal }),
            ("À genoux", Kneeling, new[] { ActionType.Cook, ActionType.OpenChest, ActionType.Offering, ActionType.Craft, ActionType.LightForge,
                                          ActionType.CoverFire, ActionType.Quench, ActionType.Treat, ActionType.SetTrap, ActionType.Skin, ActionType.Sow, ActionType.Milk, ActionType.Wash }),
        };
        /// <summary>Les gestes d'outil (haut du corps) : couper, miner, construire, marteler.</summary>
        private static readonly ActionType[] ToolActions = { ActionType.ChopTree, ActionType.Mine, ActionType.Build, ActionType.CraftWorkbench, ActionType.Smith, ActionType.Hammer };

        /// <summary>Les tirages au hasard : Variant va de 0 à VariantCount - 1 (AnimatorBridge).</summary>
        private const int VariantCount = AnimatorBridge.VariantCount;

        private static readonly HashSet<string> Loops = new HashSet<string> { Idle, Walk, Run, Fall, ArmedIdle, ArmedRun, ArmedRun2, SittingDrinking, SittingIdle, Sleeping,
                                                                             BlockIdle, StrafeLeft, StrafeRight, TurnRight, TurnLeft };
        // Les sauts : la hauteur vient du vrai saut (CharacterController), pas du clip.
        private static readonly HashSet<string> NoVerticalMotion = new HashSet<string> { Jump, Land, Fall };

        [MenuItem("IMAGINE/7. Relier les animations Mixamo", priority = 7)]
        public static void Link() => EditorUtility.DisplayDialog("IMAGINE", LinkSilently(), "OK");

        public static string LinkSilently()
        {
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                return "Dossier introuvable : " + Folder + "\nRange-y les FBX d'animation Mixamo (FBX for Unity).";

            // ---- 1. Import des clips
            var clips = new Dictionary<string, AnimationClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Folder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                ConfigureImport(path, name);
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                                                  .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                if (clip != null) clips[name] = clip;
            }
            if (!clips.ContainsKey(Idle) && !clips.ContainsKey(Walk))
                return "Il faut au moins « Breathing Idle » ou « Walking » dans " + Folder;

            // ---- 2. Le contrôleur
            var controller = BuildController(clips);

            // ---- 3. La bibliothèque
            const string libraryPath = "Assets/_IMAGINE/Resources/" + CharacterModelLibrary.ResourcePath + ".asset";
            var library = AssetDatabase.LoadAssetAtPath<CharacterModelLibrary>(libraryPath);
            if (library == null)
            {
                ImagineEditorMenu.LinkMixamoCharactersSilently();
                library = AssetDatabase.LoadAssetAtPath<CharacterModelLibrary>(libraryPath);
            }
            if (library != null)
            {
                library.controller = controller;
                // Des attaques en clips : HumanoidAnimator n'ajoute plus ses coups « à la main ».
                library.attackClips = Punches.Concat(Slashes).Concat(SwordAttacks).Any(n => clips.ContainsKey(n));
                EditorUtility.SetDirty(library);
            }
            AssetDatabase.SaveAssets();

            var missing = new List<string>();
            foreach (var n in new[] { Idle, StartWalk, Walk, Run, Jump, Fall, Land, StandUp, ArmedIdle, ArmedRun, ArmedRun2, Draw, Sheath, PickUp, PickFruit, Drinking, Kneeling, SittingDrinking,
                                     SittingIdle, Sleeping, Lifting, PickObject, LookAround, Terrified, Arguing, Waving, Pointing,
                                     BlockIdle, StrafeLeft, StrafeRight, TurnRight, TurnLeft }
                                  .Concat(Talks).Concat(Hurts).Concat(Deaths).Concat(Punches).Concat(Slashes).Concat(SwordAttacks).Concat(Blocks))
                if (!clips.ContainsKey(n)) missing.Add(n);
            return $"Animations Mixamo reliées : {clips.Count} clips, contrôleur « ImagineHumanoid »." +
                   (missing.Count > 0 ? "\nAbsents (états ignorés) : " + string.Join(", ", missing) : "") +
                   (library == null ? "\nBibliothèque des personnages introuvable : lance d'abord « 5. Relier les personnages Mixamo »." : "");
        }

        // ================================================================== Import

        private static void ConfigureImport(string path, string name)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None; // seuls les clips nous intéressent
            importer.importAnimation = true;

            ModelImporterClipAnimation source = importer.defaultClipAnimations.FirstOrDefault();
            if (source == null) { importer.SaveAndReimport(); return; }

            bool loop = Loops.Contains(name);
            source.name = name;
            source.loopTime = loop;
            source.loopPose = loop;
            // Le corps ne tourne pas tout seul…
            source.lockRootRotation = !FreeRotation.Contains(name);
            source.keepOriginalOrientation = true;
            // …ni n'avance : le déplacement horizontal du clip part dans le « root motion », que le jeu ignore.
            source.lockRootPositionXZ = false;
            // Hauteur : gardée dans la pose (on se couche en mourant), sauf pour les sauts (la hauteur vient du jeu).
            source.lockRootHeightY = !NoVerticalMotion.Contains(name);
            source.keepOriginalPositionY = true;
            source.heightFromFeet = false;
            importer.clipAnimations = new[] { source };
            importer.SaveAndReimport();
        }

        // ================================================================== Contrôleur

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            controller.AddParameter(AnimatorBridge.SpeedParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimatorBridge.MoveRateParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = AnimatorBridge.GroundedParam, type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter(AnimatorBridge.DeadParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AnimatorBridge.VariantParam, AnimatorControllerParameterType.Int);
            controller.AddParameter(AnimatorBridge.ArmedParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AnimatorBridge.HoldingItemParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AnimatorBridge.GuardingParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AnimatorBridge.MoveXParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimatorBridge.MoveZParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimatorBridge.TurnRateParam, AnimatorControllerParameterType.Float);
            var triggers = new HashSet<ActionType> { ActionType.Jump, ActionType.Hurt, ActionType.Attack, ActionType.Equip, ActionType.Unequip, ActionType.Sit, ActionType.Sleep, ActionType.WakeUp };
            foreach (var g in Gestures) foreach (var a in g.actions) triggers.Add(a);
            foreach (var group in BodyActions) foreach (var a in group.actions) triggers.Add(a);
            foreach (var a in ToolActions) triggers.Add(a);
            foreach (var a in triggers) controller.AddParameter(a.ToString(), AnimatorControllerParameterType.Trigger);

            AnimationClip C(string n) => clips.TryGetValue(n, out var c) ? c : null;
            var sm = controller.layers[0].stateMachine;

            // ---- Au sol
            AnimationClip idleClip = C(Idle) ?? C(Walk);
            var idle = sm.AddState("Repos", new Vector3(300, 0));
            idle.motion = idleClip;
            sm.defaultState = idle;

            var tree = new BlendTree { name = "Marche-Course", blendType = BlendTreeType.Simple1D, blendParameter = AnimatorBridge.SpeedParam, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            if (C(Idle) != null) tree.AddChild(C(Idle), 0f);
            if (C(Walk) != null) tree.AddChild(C(Walk), 1.5f);
            if (C(Run) != null) tree.AddChild(C(Run), 5.5f);
            var move = sm.AddState("Déplacement", new Vector3(600, 0));
            move.motion = tree;
            move.speedParameterActive = true;
            move.speedParameter = AnimatorBridge.MoveRateParam;

            Trans(idle, move, 0.15f).AddCondition(AnimatorConditionMode.Greater, 3f, AnimatorBridge.SpeedParam);
            AnimatorState start = null;
            if (C(StartWalk) != null)
            {
                // Se mettre en marche depuis l'arrêt : le premier pas, puis la marche.
                start = sm.AddState("Démarrage", new Vector3(450, 120));
                start.motion = C(StartWalk);
                Trans(idle, start, 0.1f).AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
                Trans(start, move, 0.15f).AddCondition(AnimatorConditionMode.Greater, 3f, AnimatorBridge.SpeedParam);
                Trans(start, idle, 0.2f).AddCondition(AnimatorConditionMode.Less, 0.1f, AnimatorBridge.SpeedParam);
                Trans(start, move, 0.25f, 0.45f);
            }
            else Trans(idle, move, 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
            Trans(move, idle, 0.2f).AddCondition(AnimatorConditionMode.Less, 0.15f, AnimatorBridge.SpeedParam);

            // ---- En l'air
            AnimatorState fall = null, land = null;
            if (C(Fall) != null)
            {
                fall = sm.AddState("Chute", new Vector3(600, 260));
                fall.motion = C(Fall);
                Trans(idle, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
                Trans(move, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
                if (start != null) Trans(start, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
            }
            if (C(Land) != null)
            {
                land = sm.AddState("Réception", new Vector3(300, 260));
                land.motion = C(Land);
                land.speed = 1.6f; // la réception de Mixamo est longue : on la joue plus vite
                if (fall != null)
                {
                    // En courant, on retombe directement dans la course (la réception accroupie casserait l'élan).
                    var runOn = Trans(fall, move, 0.15f);
                    runOn.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);
                    runOn.AddCondition(AnimatorConditionMode.Greater, RunningLanding, AnimatorBridge.SpeedParam);
                    Trans(fall, land, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);
                }
                Trans(land, move, 0.2f, 0.3f).AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
                Trans(land, idle, 0.25f, 0.6f);
            }
            else if (fall != null) Trans(fall, idle, 0.15f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);

            if (C(Jump) != null)
            {
                var jump = sm.AddState("Saut", new Vector3(450, 380));
                jump.motion = C(Jump);
                var any = sm.AddAnyStateTransition(jump);
                any.AddCondition(AnimatorConditionMode.If, 0f, nameof(ActionType.Jump));
                any.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
                any.duration = 0.05f;
                any.canTransitionToSelf = false;
                // Le saut n'utilise que « Jump », joué en entier : sa phase en l'air (~0,7 s) colle à celle du jeu
                // (hauteur 1,2 m, gravité 20). Pas de chute ni de réception, sauf si on tombe encore après le clip (falaise).
                var runOn = Trans(jump, move, 0.15f, 0.72f);
                runOn.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);
                runOn.AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
                Trans(jump, idle, 0.15f, 0.85f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);
                if (fall != null) Trans(jump, fall, 0.2f, 0.95f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
            }

            AnimatorState armedIdleState = null, armedMoveState = null;

            // ---- Arme en main : la garde et la course « épée et bouclier »
            if (C(ArmedIdle) != null)
            {
                var guard = sm.AddState("Garde", new Vector3(300, -140));
                guard.motion = C(ArmedIdle);
                var armedTree = new BlendTree { name = "Course armée", blendType = BlendTreeType.Simple1D, blendParameter = AnimatorBridge.SpeedParam, useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(armedTree, controller);
                armedTree.AddChild(C(ArmedIdle), 0f);
                if (C(Walk) != null) armedTree.AddChild(C(Walk), 1.5f);
                if (C(ArmedRun2) != null) armedTree.AddChild(C(ArmedRun2), 4.5f);
                if (C(ArmedRun) != null) armedTree.AddChild(C(ArmedRun), 6.5f);
                var armedMove = sm.AddState("Déplacement armé", new Vector3(600, -140));
                armedMove.motion = armedTree;
                armedMove.speedParameterActive = true;
                armedMove.speedParameter = AnimatorBridge.MoveRateParam;

                Trans(idle, guard, 0.25f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.ArmedParam);
                Trans(guard, idle, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.ArmedParam);
                Trans(move, armedMove, 0.25f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.ArmedParam);
                Trans(armedMove, move, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.ArmedParam);
                Trans(guard, armedMove, 0.15f).AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
                Trans(armedMove, guard, 0.2f).AddCondition(AnimatorConditionMode.Less, 0.15f, AnimatorBridge.SpeedParam);
                if (fall != null)
                {
                    Trans(guard, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
                    Trans(armedMove, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
                }
                armedIdleState = guard;
                armedMoveState = armedMove;
            }

            // ---- En garde (clic droit) : les jambes suivent le déplacement vu du personnage (pas de côté, recul) ;
            //      le bouclier levé est sur la couche du haut du corps.
            AnimatorState shield = null;
            if (C(BlockIdle) != null)
            {
                var guardTree = new BlendTree { name = "En garde", blendType = BlendTreeType.FreeformDirectional2D, blendParameter = AnimatorBridge.MoveXParam, blendParameterY = AnimatorBridge.MoveZParam };
                AssetDatabase.AddObjectToAsset(guardTree, controller);
                guardTree.AddChild(C(BlockIdle), Vector2.zero);
                if (C(StrafeLeft) != null) guardTree.AddChild(C(StrafeLeft), new Vector2(-3.4f, 0f));
                if (C(StrafeRight) != null) guardTree.AddChild(C(StrafeRight), new Vector2(3.3f, 0f));
                if (C(Walk) != null)
                {
                    guardTree.AddChild(C(Walk), new Vector2(0f, 1.5f));
                    guardTree.AddChild(C(Walk), new Vector2(0f, -1.5f));
                    var children = guardTree.children;
                    children[children.Length - 1].timeScale = -1f; // la marche à l'envers : on recule
                    guardTree.children = children;
                }
                shield = sm.AddState("En garde", new Vector3(450, -280));
                shield.motion = guardTree;

                foreach (var from in new[] { idle, move, start, armedIdleState, armedMoveState })
                    if (from != null) Trans(from, shield, 0.2f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GuardingParam);
                Trans(shield, idle, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GuardingParam);
                if (fall != null) Trans(shield, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
            }

            // ---- Pivots sur place (arme en main ou en garde) : on tourne sans avancer, les pieds suivent.
            foreach (var (clip, label, right) in new[] { (TurnRight, "Pivot droite", true), (TurnLeft, "Pivot gauche", false) })
            {
                if (C(clip) == null) continue;
                var turn = sm.AddState(label, new Vector3(right ? 750 : 150, -280));
                turn.motion = C(clip);
                turn.speed = 1.2f;
                foreach (var from in new[] { armedIdleState, shield })
                {
                    if (from == null) continue;
                    var t = Trans(from, turn, 0.15f);
                    t.AddCondition(AnimatorConditionMode.Less, 0.4f, AnimatorBridge.SpeedParam);
                    t.AddCondition(right ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, right ? TurnStart : -TurnStart, AnimatorBridge.TurnRateParam);
                }
                var stopMode = right ? AnimatorConditionMode.Less : AnimatorConditionMode.Greater;
                float stop = right ? TurnStop : -TurnStop;
                if (shield != null)
                {
                    var back = Trans(turn, shield, 0.2f);
                    back.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GuardingParam);
                    back.AddCondition(stopMode, stop, AnimatorBridge.TurnRateParam);
                    var walkOff = Trans(turn, shield, 0.2f);
                    walkOff.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GuardingParam);
                    walkOff.AddCondition(AnimatorConditionMode.Greater, 0.6f, AnimatorBridge.SpeedParam);
                }
                var rest = Trans(turn, armedIdleState ?? idle, 0.2f);
                rest.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GuardingParam);
                rest.AddCondition(stopMode, stop, AnimatorBridge.TurnRateParam);
                var run = Trans(turn, armedMoveState ?? move, 0.2f);
                run.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GuardingParam);
                run.AddCondition(AnimatorConditionMode.Greater, 0.6f, AnimatorBridge.SpeedParam);
                Trans(turn, idle, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.ArmedParam);
                if (fall != null) Trans(turn, fall, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GroundedParam);
            }

            // ---- Les actions du corps entier (ramasser, cueillir, boire, à genoux) : puis retour au repos.
            //      On les interrompt en se remettant à marcher vite.
            for (int g = 0; g < BodyActions.Length; g++)
            {
                var (stateName, clipName, actions) = BodyActions[g];
                if (C(clipName) == null) continue;
                var state = sm.AddState(stateName, new Vector3(-100, 60 + 80 * g));
                state.motion = C(clipName);
                var (offset, speed, exit) = BodyTiming.TryGetValue(clipName, out var timing) ? timing : (0f, 1.25f, 0.9f);
                state.speed = speed;
                foreach (var action in actions)
                {
                    var any = sm.AddAnyStateTransition(state);
                    any.AddCondition(AnimatorConditionMode.If, 0f, action.ToString());
                    any.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
                    any.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);
                    any.duration = 0.1f;
                    any.offset = offset;
                    any.canTransitionToSelf = false;
                }
                Trans(state, idle, 0.25f, exit);
                Trans(state, move, 0.2f).AddCondition(AnimatorConditionMode.Greater, 1.5f, AnimatorBridge.SpeedParam);
            }

            // ---- Assis (les villageois au repas, au feu du soir) : en boucle, jusqu'à ce qu'ils se relèvent et repartent.
            var sits = Sits.Where(n => C(n) != null).ToList();
            for (int i = 0; i < sits.Count; i++)
            {
                var sit = sm.AddState("Assis " + (i + 1), new Vector3(-100, 520 + 70 * i));
                sit.motion = C(sits[i]);
                var any = sm.AddAnyStateTransition(sit);
                any.AddCondition(AnimatorConditionMode.If, 0f, nameof(ActionType.Sit));
                any.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
                VariantRange(any, i, sits.Count);
                any.duration = 0.3f;
                any.canTransitionToSelf = false;
                Trans(sit, start ?? move, 0.3f).AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
            }

            // ---- Mort (Dead) et relevé (Dead repasse à faux : réapparition, chargement)
            AnimatorState standUp = null;
            if (C(StandUp) != null)
            {
                standUp = sm.AddState("Relevé", new Vector3(900, 260));
                standUp.motion = C(StandUp);
                standUp.speed = 1.3f;
                Trans(standUp, idle, 0.25f, 0.85f);
            }
            // ---- Dormir : couché en boucle ; au réveil (WakeUp), on se relève ; s'il repart sans réveil, on reprend la marche.
            if (C(Sleeping) != null)
            {
                var sleep = sm.AddState("Sommeil", new Vector3(-100, 700));
                sleep.motion = C(Sleeping);
                var any = sm.AddAnyStateTransition(sleep);
                any.AddCondition(AnimatorConditionMode.If, 0f, nameof(ActionType.Sleep));
                any.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
                any.duration = 0.4f;
                any.canTransitionToSelf = false;
                Trans(sleep, standUp ?? idle, 0.3f).AddCondition(AnimatorConditionMode.If, 0f, nameof(ActionType.WakeUp));
                Trans(sleep, start ?? move, 0.3f).AddCondition(AnimatorConditionMode.Greater, 0.25f, AnimatorBridge.SpeedParam);
            }

            var deaths = Deaths.Where(n => C(n) != null).ToList();
            for (int i = 0; i < deaths.Count; i++)
            {
                var death = sm.AddState("Mort " + (i + 1), new Vector3(900, 40 + 90 * i));
                death.motion = C(deaths[i]);
                var any = sm.AddAnyStateTransition(death);
                any.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.DeadParam);
                VariantRange(any, i, deaths.Count); // une mort au hasard
                any.duration = 0.12f;
                any.canTransitionToSelf = false;
                Trans(death, standUp ?? idle, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
            }

            // ---- Couche « Haut du corps » : coups reçus, attaques, gestes d'outil, dégainer.
            //      Les jambes gardent l'animation du dessous : on frappe en courant.
            var mask = BuildUpperBodyMask();
            controller.AddLayer("Haut du corps");
            var layers = controller.layers;
            layers[1].defaultWeight = 1f;
            layers[1].avatarMask = mask;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            controller.layers = layers;
            var upper = controller.layers[1].stateMachine;
            var empty = upper.AddState("Rien", new Vector3(300, 0));
            upper.defaultState = empty;
            int row = 0, baseRow = 0;

            // Ajoute un groupe de clips joués au hasard pour un trigger, avec des conditions communes.
            void Group(string label, IEnumerable<string> names, string trigger, float speed, params (AnimatorConditionMode mode, float value, string param)[] conditions)
                => GroupEx(label, names, trigger, speed, false, false, conditions);

            // Un coup porté à l'arrêt se joue sur TOUT le corps (les pieds suivent le pas du clip) ;
            // en marchant ou en courant, seulement sur le haut du corps (les jambes gardent la course).
            void Strike(string label, IEnumerable<string> names, string trigger, float speed, params (AnimatorConditionMode mode, float value, string param)[] conditions)
                => GroupEx(label, names, trigger, speed, false, true, conditions);

            void GroupEx(string label, IEnumerable<string> names, string trigger, float speed, bool cancelOnMove, bool wholeBodyWhenStill, params (AnimatorConditionMode mode, float value, string param)[] conditions)
            {
                var list = names.Where(n => C(n) != null).ToList();
                for (int i = 0; i < list.Count; i++)
                {
                    var state = upper.AddState($"{label} {i + 1}", new Vector3(650, 70 * row++));
                    state.motion = C(list[i]);
                    state.speed = speed;
                    var any = upper.AddAnyStateTransition(state);
                    any.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                    any.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
                    foreach (var c in conditions) any.AddCondition(c.mode, c.value, c.param);
                    VariantRange(any, i, list.Count);
                    if (wholeBodyWhenStill)
                    {
                        any.AddCondition(AnimatorConditionMode.Greater, StillSpeed, AnimatorBridge.SpeedParam);

                        var body = sm.AddState($"{label} {i + 1} (corps)", new Vector3(1200, 70 * i + 60 * baseRow));
                        body.motion = state.motion;
                        body.speed = speed;
                        // Le pas en avant du clip est rendu au joueur (StrikeRootMotion) ; les poings n'en ont pas : petite poussée.
                        if (trigger != nameof(ActionType.Hurt)) body.tag = label == "Poing" ? StrikeRootMotion.PunchTag : StrikeRootMotion.StrikeTag;
                        var bodyAny = sm.AddAnyStateTransition(body);
                        bodyAny.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                        bodyAny.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.DeadParam);
                        bodyAny.AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GroundedParam);
                        bodyAny.AddCondition(AnimatorConditionMode.Less, StillSpeed, AnimatorBridge.SpeedParam);
                        foreach (var c in conditions) bodyAny.AddCondition(c.mode, c.value, c.param);
                        VariantRange(bodyAny, i, list.Count);
                        bodyAny.duration = 0.08f;
                        bodyAny.canTransitionToSelf = false;
                        Trans(body, idle, 0.25f, 0.85f);
                        Trans(body, move, 0.2f).AddCondition(AnimatorConditionMode.Greater, 1.5f, AnimatorBridge.SpeedParam);
                    }
                    any.duration = 0.08f;
                    Trans(state, empty, 0.2f, 0.8f);
                    // Un geste de conversation s'arrête quand le PNJ repart d'un bon pas.
                    if (cancelOnMove) Trans(state, empty, 0.3f).AddCondition(AnimatorConditionMode.Greater, 2.5f, AnimatorBridge.SpeedParam);
                }
                if (wholeBodyWhenStill) baseRow++;
            }

            var armed = (AnimatorConditionMode.If, 0f, AnimatorBridge.ArmedParam);
            var unarmed = (AnimatorConditionMode.IfNot, 0f, AnimatorBridge.ArmedParam);
            var holding = (AnimatorConditionMode.If, 0f, AnimatorBridge.HoldingItemParam);
            var emptyHanded = (AnimatorConditionMode.IfNot, 0f, AnimatorBridge.HoldingItemParam);
            string hurt = nameof(ActionType.Hurt), attack = nameof(ActionType.Attack);

            // Coup reçu : une réaction (mains nues, outil) ou une parade au bouclier (arme en main).
            if (Blocks.Any(n => C(n) != null))
            {
                Strike("Coup", Hurts, hurt, 1.4f, unarmed);
                Strike("Parade", Blocks, hurt, 1.3f, armed);
            }
            else Strike("Coup", Hurts, hurt, 1.4f);

            // Attaque : poings (mains vides) ; avec n'importe quoi en main (épée, hache, bâton...), les 4 attaques
            // « épée et bouclier » et les 3 taillades, une au hasard.
            Strike("Poing", Punches, attack, 1.5f, emptyHanded);
            Strike("Attaque", SwordAttacks.Concat(Slashes), attack, 1.4f, holding);

            // Couper, miner, construire, forger : le geste d'outil.
            foreach (var action in ToolActions) Strike(action.ToString(), Slashes, action.ToString(), 1.4f);

            // Parler, interpeller, saluer, montrer du doigt.
            foreach (var g in Gestures)
                foreach (var action in g.actions)
                    GroupEx(g.label + " (" + action + ")", g.clips, action.ToString(), 1f, true, false);

            // Bouclier levé pendant la garde (les jambes, elles, font les pas de côté de la couche de base).
            if (C(BlockIdle) != null)
            {
                var raised = upper.AddState("Bouclier levé", new Vector3(650, 70 * row++));
                raised.motion = C(BlockIdle);
                Trans(empty, raised, 0.15f).AddCondition(AnimatorConditionMode.If, 0f, AnimatorBridge.GuardingParam);
                Trans(raised, empty, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, AnimatorBridge.GuardingParam);
            }

            // Dégainer, rengainer.
            Group("Dégainer", new[] { Draw }, nameof(ActionType.Equip), 1.4f);
            Group("Rengainer", new[] { Sheath }, nameof(ActionType.Unequip), 1.4f);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>
        /// Réserve au clip i (sur count) une part des valeurs de Variant (0 à VariantCount - 1) :
        /// chaque clip d'un groupe a la même chance d'être joué.
        /// </summary>
        private static void VariantRange(AnimatorStateTransition t, int i, int count)
        {
            if (count <= 1) return;
            int lo = i * VariantCount / count, hi = (i + 1) * VariantCount / count; // [lo, hi[
            if (lo > 0) t.AddCondition(AnimatorConditionMode.Greater, lo - 1, AnimatorBridge.VariantParam);
            if (hi < VariantCount) t.AddCondition(AnimatorConditionMode.Less, hi, AnimatorBridge.VariantParam);
        }

        private static AnimatorStateTransition Trans(AnimatorState from, AnimatorState to, float duration, float exitTime = -1f)
        {
            var t = from.AddTransition(to);
            t.duration = duration;
            t.hasExitTime = exitTime >= 0f;
            if (exitTime >= 0f) t.exitTime = exitTime;
            t.hasFixedDuration = true;
            return t;
        }

        private static AvatarMask BuildUpperBodyMask()
        {
            AssetDatabase.DeleteAsset(MaskPath);
            var mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                             part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                             part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            AssetDatabase.CreateAsset(mask, MaskPath);
            return mask;
        }
    }
}
