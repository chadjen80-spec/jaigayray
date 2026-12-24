using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    /// <summary>Balancing tables for generated ScriptableObjects. Text lives in Localization/strings.txt.</summary>
    static class GameData
    {
        public static void Fill(ContentDatabase db)
        {
            Abilities(db);
            var p = Profiles();
            Incidents(db, p);
            Progression(db);
        }

        static void Abilities(ContentDatabase db)
        {
            AbilityDefinition A(AbilityType t, int lvl, int cost, float cd, float dur, float power, Color c)
            {
                var a = ScriptableObject.CreateInstance<AbilityDefinition>();
                a.type = t; a.unlockLevel = lvl; a.unlockCost = cost; a.cooldown = cd; a.duration = dur; a.power = power; a.color = c;
                return Paths.Save(a, Paths.Data + "Abilities/" + t + ".asset");
            }
            db.abilities = new List<AbilityDefinition>
            {
                A(AbilityType.SprintBurst, 1, 0, 14, 3.2f, 1.3f, Palette.Orange),
                A(AbilityType.StopShout, 1, 120, 16, 1.6f, 9, Palette.Bad),
                A(AbilityType.CallBackup, 2, 180, 28, 9, 1, Palette.Good),
                A(AbilityType.EvidenceSense, 2, 150, 20, 8, 1, new Color32(0xC9, 0x9A, 0x00, 255)),
                A(AbilityType.FirmGrip, 3, 220, 22, 6, 2, Palette.Sky),
                A(AbilityType.Lawyer, 3, 240, 60, 0, 1, new Color32(0x8E, 0x4F, 0xE0, 255))
            };
        }

        static Dictionary<string, SuspectProfile> Profiles()
        {
            var d = new Dictionary<string, SuspectProfile>();
            void P(string id, bool boss, SuspectAbilityType ab, int composure, float flee, float burst, float cd, float dur, CharacterPose idle, int lines)
            {
                var s = ScriptableObject.CreateInstance<SuspectProfile>();
                s.id = id; s.isBoss = boss; s.ability = ab; s.composure = composure; s.fleeSpeed = flee; s.burstSpeed = burst;
                s.abilityCooldown = cd; s.abilityDuration = dur; s.idlePose = idle; s.lineCount = lines;
                d[id] = Paths.Save(s, Paths.Data + "Suspects/" + id + ".asset");
            }
            P("rookie", false, SuspectAbilityType.None, 1, 4.9f, 6.4f, 99, 0, CharacterPose.Type, 3);
            P("runner", false, SuspectAbilityType.None, 2, 6.5f, 9.0f, 99, 0, CharacterPose.Talk, 4);
            P("clip", true, SuspectAbilityType.AccountSwitch, 3, 6.3f, 8.9f, 11, 6, CharacterPose.Type, 4);
            P("lowcam", true, SuspectAbilityType.CrowdCamouflage, 3, 6.3f, 8.9f, 12, 7, CharacterPose.Photo, 4);
            P("shadow", true, SuspectAbilityType.ConventionShortcut, 3, 6.5f, 9.0f, 10, 9, CharacterPose.Sneak, 4);
            return d;
        }

        static EvidenceEntry E(string id, EvidenceType t, ZoneId z, TraitKind r = TraitKind.None, bool relevant = true) =>
            new EvidenceEntry { id = id, type = t, zone = z, reveals = r, relevant = relevant };

        static void Incidents(ContentDatabase db, Dictionary<string, SuspectProfile> p)
        {
            IncidentDefinition I(string id, IncidentCategory c, string suspect, int diff, int level, ZoneId reporter, ZoneId at, int coins, int xp, string[] excuses, params EvidenceEntry[] ev)
            {
                var i = ScriptableObject.CreateInstance<IncidentDefinition>();
                i.id = id; i.category = c; i.suspect = p[suspect]; i.difficulty = diff; i.unlockLevel = level;
                i.reporterZone = reporter; i.suspectZone = at; i.rewardCoins = coins; i.rewardXp = xp; i.excuseIds = excuses;
                i.timeLimit = 300 + diff * 20; i.chaseTimeLimit = 100;
                i.evidence = new List<EvidenceEntry>(ev);
                i.candidateCount = 4;
                i.misleadingReport = c == IncidentCategory.FalseAccusation;
                if (id == "first_dm")
                {
                    i.isTutorial = true; i.minEvidence = 3; i.candidateCount = 3; i.timeLimit = 240; i.chaseTimeLimit = 90; i.reputationGain = 3; i.reputationLoss = 0;
                }
                return Paths.Save(i, Paths.Data + "Incidents/" + id + ".asset");
            }

            db.tutorial = I("first_dm", IncidentCategory.UnsolicitedMessages, "rookie", 1, 1, ZoneId.Registration, ZoneId.Merch, 120, 125, new[] { "wrong_chat" },
                E("t_chat", EvidenceType.ChatLog, ZoneId.Registration, TraitKind.Hair),
                E("t_image", EvidenceType.CensoredImage, ZoneId.Registration, TraitKind.Top),
                E("t_cctv", EvidenceType.CctvStill, ZoneId.Merch, TraitKind.Accessory));

            db.incidents = new List<IncidentDefinition>
            {
                I("clip_spree", IncidentCategory.UnsolicitedMessages, "clip", 1, 1, ZoneId.ArtistAlley, ZoneId.Merch, 110, 110, new[] { "wrong_chat", "friend_phone", "no_idea", "cat" },
                    E("clip_chat", EvidenceType.ChatLog, ZoneId.ArtistAlley, TraitKind.Hair), E("clip_image", EvidenceType.CensoredImage, ZoneId.Merch, TraitKind.Top),
                    E("clip_wit", EvidenceType.WitnessStatement, ZoneId.FoodCourt, TraitKind.Accessory), E("clip_acc", EvidenceType.AccountRecord, ZoneId.Registration),
                    E("x_receipt", EvidenceType.DroppedItem, ZoneId.FoodCourt, TraitKind.None, false), E("x_ticket", EvidenceType.DroppedItem, ZoneId.Registration, TraitKind.None, false)),
                I("low_angle", IncidentCategory.UnauthorizedPhotography, "lowcam", 2, 1, ZoneId.Photo, ZoneId.Stage, 130, 120, new[] { "art", "camera_fell", "testing_lens", "didnt_know" },
                    E("low_cctv", EvidenceType.CctvStill, ZoneId.Photo, TraitKind.Top), E("low_wit", EvidenceType.WitnessStatement, ZoneId.Stage, TraitKind.Hair),
                    E("low_card", EvidenceType.DroppedItem, ZoneId.Photo), E("low_image", EvidenceType.CensoredImage, ZoneId.Merch, TraitKind.Accessory),
                    E("x_poster", EvidenceType.DroppedItem, ZoneId.Stage, TraitKind.None, false), E("x_selfie", EvidenceType.CctvStill, ZoneId.ArtistAlley, TraitKind.None, false)),
                I("shadow_fan", IncidentCategory.Stalking, "shadow", 2, 1, ZoneId.Stage, ZoneId.Gaming, 140, 130, new[] { "just_fan", "same_way", "destiny", "didnt_know" },
                    E("shadow_cctv", EvidenceType.CctvStill, ZoneId.Stage, TraitKind.Accessory), E("shadow_chat", EvidenceType.ChatLog, ZoneId.Gaming, TraitKind.Hair),
                    E("shadow_wit", EvidenceType.WitnessStatement, ZoneId.FoodCourt, TraitKind.Top), E("shadow_note", EvidenceType.DroppedItem, ZoneId.ArtistAlley),
                    E("x_map", EvidenceType.DroppedItem, ZoneId.Gaming, TraitKind.None, false), E("x_fanart", EvidenceType.DroppedItem, ZoneId.ArtistAlley, TraitKind.None, false)),
                I("free_hugs", IncidentCategory.InappropriateContact, "runner", 2, 2, ZoneId.FoodCourt, ZoneId.Stage, 130, 130, new[] { "just_kidding", "whose_son", "culture" },
                    E("hug_wit", EvidenceType.WitnessStatement, ZoneId.FoodCourt, TraitKind.Top), E("hug_cctv", EvidenceType.CctvStill, ZoneId.Stage, TraitKind.Accessory),
                    E("hug_sign", EvidenceType.DroppedItem, ZoneId.Merch, TraitKind.Hair), E("hug_chat", EvidenceType.ChatLog, ZoneId.Photo),
                    E("x_receipt", EvidenceType.DroppedItem, ZoneId.FoodCourt, TraitKind.None, false), E("x_balloon", EvidenceType.DroppedItem, ZoneId.Stage, TraitKind.None, false)),
                I("fake_admin", IncidentCategory.FakeAccounts, "clip", 3, 2, ZoneId.Registration, ZoneId.Gaming, 160, 150, new[] { "friend_phone", "hacked", "no_idea", "whose_son" },
                    E("admin_acc", EvidenceType.AccountRecord, ZoneId.Registration, TraitKind.Hair), E("admin_chat", EvidenceType.ChatLog, ZoneId.Gaming, TraitKind.Top),
                    E("admin_badge", EvidenceType.DroppedItem, ZoneId.Parking), E("admin_wit", EvidenceType.WitnessStatement, ZoneId.Merch, TraitKind.Accessory),
                    E("x_ticket", EvidenceType.DroppedItem, ZoneId.Parking, TraitKind.None, false), E("x_selfie", EvidenceType.CctvStill, ZoneId.Merch, TraitKind.None, false)),
                I("wrong_guy", IncidentCategory.FalseAccusation, "runner", 3, 3, ZoneId.Security, ZoneId.ArtistAlley, 180, 170, new[] { "just_kidding", "edited", "didnt_know", "cat" },
                    E("guy_image", EvidenceType.CensoredImage, ZoneId.Security, TraitKind.Top), E("guy_acc", EvidenceType.AccountRecord, ZoneId.Gaming, TraitKind.Hair),
                    E("guy_cctv", EvidenceType.CctvStill, ZoneId.Merch, TraitKind.Accessory), E("guy_wit", EvidenceType.WitnessStatement, ZoneId.Photo),
                    E("x_rumor", EvidenceType.ChatLog, ZoneId.FoodCourt, TraitKind.None, false), E("x_fanart", EvidenceType.DroppedItem, ZoneId.ArtistAlley, TraitKind.None, false)),
                I("mic_hijack", IncidentCategory.ConventionDisruption, "shadow", 3, 3, ZoneId.Stage, ZoneId.FoodCourt, 180, 170, new[] { "whose_son", "destiny", "culture", "testing_lens" },
                    E("mic_wit", EvidenceType.WitnessStatement, ZoneId.Stage, TraitKind.Hair), E("mic_cctv", EvidenceType.CctvStill, ZoneId.Stage, TraitKind.Top),
                    E("mic_item", EvidenceType.DroppedItem, ZoneId.Gaming, TraitKind.Accessory), E("mic_chat", EvidenceType.ChatLog, ZoneId.Parking),
                    E("x_poster", EvidenceType.DroppedItem, ZoneId.Stage, TraitKind.None, false), E("x_map", EvidenceType.DroppedItem, ZoneId.FoodCourt, TraitKind.None, false))
            };
        }

        static void Progression(ContentDatabase db)
        {
            CharacterDefinition C(string id, int skin, int hairStyle, TraitColor hair, float speed, float stamina, float dash) => new CharacterDefinition
            {
                id = id, speed = speed, stamina = stamina, dash = dash,
                look = new CharacterLook { skin = skin, hairStyle = hairStyle, hair = hair, top = TraitColor.Orange, bottom = TraitColor.Black, outfit = Outfit.RescueVest }
            };
            db.characters = new List<CharacterDefinition>
            {
                C("som", 1, 1, TraitColor.Orange, 1f, 1f, 1f),
                C("waen", 0, 0, TraitColor.Black, 0.97f, 1.3f, 0.95f),
                C("juk", 2, 4, TraitColor.Pink, 1.04f, 0.85f, 1.2f)
            };

            CostumeDefinition K(string id, int cost, Accessory a, bool hair = false, TraitColor h = TraitColor.Black) =>
                new CostumeDefinition { id = id, cost = cost, accessory = a, overrideHair = hair, hair = h };
            db.costumes = new List<CostumeDefinition>
            {
                K("standard", 0, Accessory.None), K("neko", 150, Accessory.CatEars), K("hero", 200, Accessory.Cape),
                K("dj", 220, Accessory.Headphones, true, TraitColor.Blue), K("wizard", 260, Accessory.WizardHat, true, TraitColor.Purple),
                K("idol", 300, Accessory.Scarf, true, TraitColor.Pink), K("gold", 500, Accessory.Cape, true, TraitColor.Yellow)
            };

            db.achievements = new List<AchievementDefinition>();
            foreach (var (id, coins) in new[] { ("first_case", 50), ("rank_s", 100), ("no_bump", 80), ("near_miss", 80), ("daily", 60), ("truth", 100), ("bosses", 200), ("ten_cases", 200), ("excuse_5", 80), ("excuse_all", 300), ("fashion", 100), ("famous", 150) })
                db.achievements.Add(new AchievementDefinition { id = id, coins = coins });

            db.excuses = new List<ExcuseDefinition>();
            foreach (var (id, lv) in new[] { ("wrong_chat", 1), ("friend_phone", 2), ("no_idea", 2), ("just_kidding", 1), ("didnt_know", 2), ("whose_son", 4), ("cat", 5), ("art", 3), ("camera_fell", 4), ("testing_lens", 3), ("just_fan", 1), ("same_way", 2), ("destiny", 5), ("culture", 4), ("hacked", 3), ("edited", 3) })
                db.excuses.Add(new ExcuseDefinition { id = id, absurdity = lv });
        }
    }
}
