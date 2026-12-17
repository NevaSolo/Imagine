using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>Une fiche du bestiaire (voir Bestiary).</summary>
    public class BestiaryEntry
    {
        public string id;
        public string name;
        public string zone;
        public string description;
        /// <summary>Le conseil de l'Ancien : comment s'en sortir.</summary>
        public string advice;
        public string loot;
        public bool unique;
    }

    /// <summary>
    /// LE BESTIAIRE du Livre de l'Ancien : la première fois qu'une espèce est abattue (par n'importe quel joueur),
    /// une page s'écrit dans le Livre, et la fiche (description, conseil de l'Ancien, butin) se lit dans l'onglet « Bestiaire ».
    /// Les monstres y sont rangés par leur MonsterAI.speciesId.
    /// </summary>
    public static class Bestiary
    {
        public static readonly BestiaryEntry[] Entries =
        {
            new BestiaryEntry
            {
                id = "loup", name = "Loup", zone = "Lisière de la forêt de l'est",
                description = "Chasse en meute : le premier qui vous voit hurle, les autres arrivent et vous encerclent. Il bondit de loin.",
                advice = "Adosse-toi à un arbre ou un rocher : ils ne pourront plus t'encercler. Recule quand il se ramasse : c'est qu'il va bondir.",
                loot = "Cuir, viande, crocs, quelques pièces",
            },
            new BestiaryEntry
            {
                id = "loup_rochers", name = "Loup des rochers", zone = "Carrière (nord-ouest)",
                description = "Un loup des pierres, en meute lui aussi. Sa morsure empoisonne.",
                advice = "Bois l'antidote d'Ysolde avant d'y aller. Et ne te bats jamais au milieu de la carrière : ils viennent de partout.",
                loot = "Cuir, viande, crocs",
            },
            new BestiaryEntry
            {
                id = "sanglier", name = "Sanglier", zone = "Forêt de l'est",
                description = "Il fouille la terre et ne cherche pas la bagarre. Approchez-vous trop, ou frappez-le, et il CHARGE en ligne droite.",
                advice = "Quand il gratte le sol, saute de côté. S'il percute un arbre, il reste sonné : c'est le moment de frapper.",
                loot = "Viande, cuir, défense de sanglier",
            },
            new BestiaryEntry
            {
                id = "ours", name = "Ours", zone = "Tanière, au fond de la forêt de l'est",
                description = "Il garde son territoire. Il se dresse et grogne pour prévenir ; celui qui reste, ou s'approche, est attaqué. Son coup au sol renverse tout autour de lui.",
                advice = "Quand il se dresse, recule doucement : il te laissera partir. S'il lève les pattes, éloigne-toi de lui, vite.",
                loot = "Beaucoup de viande, peau d'ours, griffes",
            },
            new BestiaryEntry
            {
                id = "araignee", name = "Araignée géante", zone = "La grotte de la carrière",
                description = "Embusquée dans l'ombre, plus active la nuit. Elle crache des toiles qui collent aux jambes ; sa morsure empoisonne.",
                advice = "Ne reste pas à distance : c'est là qu'elle t'englue. Fonce sur elle, et prends un antidote.",
                loot = "Soie, glande à venin",
            },
            new BestiaryEntry
            {
                id = "gobelin", name = "Gobelin pillard", zone = "Camp, à l'ouest de la route de la carrière",
                description = "Petits, rusés, toujours en bande. Ils tendent des embuscades aux marchands et rapportent leur butin au camp. Ils s'enfuient quand le combat tourne mal.",
                advice = "Leur coffre, au camp, est plein de ce qu'ils ont volé. Rends aux marchands ce qui leur appartient : ils s'en souviendront.",
                loot = "Pièces, gourdins, objets volés",
            },
            new BestiaryEntry
            {
                id = "squelette", name = "Squelette gardien", zone = "Ruines du nord, la nuit",
                description = "Ils sortent du sol autour des ruines quand la nuit tombe, et y retournent à l'aube. Abattu, un squelette se relève une fois.",
                advice = "Quand il s'effondre, frappe-le encore, tout de suite : sinon il se relève.",
                loot = "Os, vieilles pièces, parfois un éclat de cristal",
            },
            new BestiaryEntry
            {
                id = "golem", name = "Golem ancien", zone = "Ruines du nord",
                description = "Un géant de pierre qui garde les cristaux. Il ne fuit jamais. Quand il lève les bras, il frappe le sol : tout ce qui est près de lui est touché.",
                advice = "Tourne autour de lui, et éloigne-toi dès qu'il lève les bras.",
                loot = "Cristaux anciens, pièces, lingots",
            },
            new BestiaryEntry
            {
                id = "fenrir", name = "Fenrir, le Loup d'Ombre", zone = "Forêt de l'est, certaines nuits", unique = true,
                description = "Un loup immense aux yeux violets. Il ne sort que la nuit et s'évanouit à l'aube.",
                advice = "Ne l'affronte pas seul, et jamais sans potions.",
                loot = "Le Croc de Fenrir (unique)",
            },
            new BestiaryEntry
            {
                id = "gardien", name = "Le Gardien de Cristal", zone = "L'autel oublié (sud-ouest)", unique = true,
                description = "Il dort sous l'autel ; trois cristaux le réveillent. Ses coups au sol font trembler la terre.",
                advice = "Reste mobile, et frappe quand il retombe.",
                loot = "La Lame du Gardien (unique)",
            },
            new BestiaryEntry
            {
                id = "grondefer", name = "Grondefer, le Roi Sanglier", zone = "Forêt de l'est (après cinq sangliers abattus)", unique = true,
                description = "Le père de tous les sangliers. Ses charges brisent les arbres ; sa peau arrête presque tous les coups.",
                advice = "Attends sa charge devant un gros arbre, et saute de côté au dernier moment. Sonné, il ne se défend plus.",
                loot = "La Défense de Grondefer (unique)",
            },
            new BestiaryEntry
            {
                id = "reine_tisseuse", name = "La Reine Tisseuse", zone = "Au fond de la grotte de la carrière, derrière un mur de toiles", unique = true,
                description = "Elle tisse le plafond et retombe sur sa proie. Ses petites accourent quand elle appelle.",
                advice = "Il faut une torche pour brûler son mur. Ne reste jamais immobile : elle tombe là où tu es.",
                loot = "Croc-Venin (unique)",
            },
        };

        public static BestiaryEntry Find(string id)
        {
            foreach (var e in Entries)
                if (e.id == id) return e;
            return null;
        }

        private static string Key(string speciesId) => "bestiaire:" + speciesId;

        /// <summary>Cette espèce a-t-elle déjà été abattue (sa fiche est-elle écrite dans le Livre) ?</summary>
        public static bool Known(string speciesId) => !string.IsNullOrEmpty(speciesId) && WorldState.HasChronicle(Key(speciesId));

        public static int KnownCount()
        {
            int n = 0;
            foreach (var e in Entries)
                if (Known(e.id)) n++;
            return n;
        }

        /// <summary>Appelé à chaque mort de monstre : la première de chaque espèce s'écrit dans le Livre.</summary>
        public static void RecordKill(MonsterAI monster, GameObject killer)
        {
            if (monster == null || string.IsNullOrEmpty(monster.speciesId) || Known(monster.speciesId)) return;
            BestiaryEntry entry = Find(monster.speciesId);
            if (entry == null) return;
            bool byPlayer = killer != null && killer.CompareTag("Player");
            string who = byPlayer ? PlayerIdentity.NameOf(killer) : "un habitant de la vallée";
            VillageChronicle.Record(ChronicleKind.Bestiary,
                                    $"Première rencontre : {entry.name} ({entry.zone}), abattu par {who}. Sa fiche est écrite au bestiaire.",
                                    byPlayer ? killer : null, Key(monster.speciesId));
        }
    }
}
