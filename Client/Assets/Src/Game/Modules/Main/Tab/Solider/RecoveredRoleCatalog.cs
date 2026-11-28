using System;

public static class RecoveredRoleCatalog
{
    public static string GetDetailPrefabAddress(int roleType)
    {
        switch (roleType)
        {
            case 1001: return "Recovered/Prefab/Knight Anims";
            case 1002: return "Recovered/Prefab/Paladin Animation";
            case 1003: return "Recovered/Prefab/Archer Anims";
            case 1004: return "Recovered/Prefab/Knight 2 Animation";
            case 1005: return "Recovered/Prefab/Cleric Animation";
            case 1006: return "Recovered/Prefab/Magician Anims";
            case 1007: return "Recovered/Prefab/General Novak Animation";
            case 1008: return "Recovered/Prefab/Sentinel Animation";
            case 1009: return "Recovered/Prefab/Berserker Animation";
            case 1010: return "Recovered/Prefab/Assassin Animation";
            case 1011: return "Recovered/Prefab/Helix Guard Animation";
            case 1012: return "Recovered/Prefab/Berserker 2 Animation";
            case 1013: return "Recovered/Prefab/Bandit Animation";
            case 1014: return "Recovered/Prefab/Hunter Animation";
            case 1015: return "Recovered/Prefab/Maglem Animation";
            case 1016: return "Recovered/Prefab/Wizard Animation";
            case 1017: return "Recovered/Prefab/Rogue Anims";
            case 1018: return "Recovered/Prefab/Morguk Fighter Animation";
            case 1019: return "Recovered/Prefab/Troll Warlord Animation";
            case 1020: return "Recovered/Prefab/Darkwalker Animation";
            case 1021: return "Recovered/Prefab/Worzul Minion Animation";
            case 1022: return "Recovered/Prefab/Hunter 2 Animation";
            case 1023: return "Recovered/Prefab/Creepy Cannonballer Animation";
            case 1024: return "Recovered/Prefab/Rogue 2 Animation";
            case 1025: return "Recovered/Prefab/Alpha Dire Wolf Animation";
            case 1026: return "Recovered/Prefab/Bandit Chief Animation";
            default: return null;
        }
    }

    public static string GetCardAddress(int roleType, int level)
    {
        string card;
        switch (roleType)
        {
            case 1001: card = "Knight"; break;
            case 1002: card = "Paladin"; break;
            case 1003: card = "Archer"; break;
            case 1004: card = "Knight2"; break;
            case 1005: card = "Cleric"; break;
            case 1006: card = "Magician"; break;
            case 1007: card = "Paladin"; break;
            case 1008: card = "Sentinel"; break;
            case 1009: card = "Berserker"; break;
            case 1010: card = "Assassin"; break;
            case 1011: card = "Knight2"; break;
            case 1012: card = "Berserker2"; break;
            case 1013: card = "Knight"; break;
            case 1014: card = "Hunter"; break;
            case 1015: card = "Paladin"; break;
            case 1016: card = "Wizard"; break;
            case 1017: card = "Rogue"; break;
            case 1018: card = "Knight2"; break;
            case 1019: card = "Berserker2"; break;
            case 1020: card = "Berserker"; break;
            case 1021: card = "Archer2"; break;
            case 1022: card = "Hunter2"; break;
            case 1023: card = "Sentinel"; break;
            case 1024: card = "Rogue2"; break;
            case 1025: card = "Paladin"; break;
            case 1026: card = "Knight2"; break;
            default: return null;
        }
        int tier = Math.Max(0, Math.Min(2, level - 1));
        // Reserve source artwork variants for roles that share a character family.
        switch (roleType)
        {
            case 1002: tier = 1; break;
            case 1004: tier = 0; break;
            case 1007: tier = 0; break;
            case 1009: tier = 4; break;
            case 1011: tier = 2; break;
            case 1012: tier = 0; break;
            case 1013: tier = 3; break;
            case 1015: tier = 2; break;
            case 1018: tier = 1; break;
            case 1019: tier = 3; break;
            case 1023: tier = 3; break;
            case 1025: tier = 3; break;
            case 1026: tier = 3; break;
        }
        return $"Recovered/Card/card_{card}_{tier}_HD";
    }

    internal static bool HasPrintedCardName(string address)
    {
        switch (address)
        {
            case "Recovered/Card/card_Archer2_0_HD":
            case "Recovered/Card/card_Archer2_1_HD":
            case "Recovered/Card/card_Archer2_2_HD":
            case "Recovered/Card/card_Archer_0_HD":
            case "Recovered/Card/card_Archer_1_HD":
            case "Recovered/Card/card_Archer_2_HD":
            case "Recovered/Card/card_Assassin_0_HD":
            case "Recovered/Card/card_Assassin_1_HD":
            case "Recovered/Card/card_Assassin_2_HD":
            case "Recovered/Card/card_Berserker2_0_HD":
            case "Recovered/Card/card_Berserker2_3_HD":
            case "Recovered/Card/card_Berserker_0_HD":
            case "Recovered/Card/card_Berserker_1_HD":
            case "Recovered/Card/card_Berserker_2_HD":
            case "Recovered/Card/card_Berserker_4_HD":
            case "Recovered/Card/card_Cleric_0_HD":
            case "Recovered/Card/card_Cleric_1_HD":
            case "Recovered/Card/card_Cleric_2_HD":
            case "Recovered/Card/card_Hunter2_0_HD":
            case "Recovered/Card/card_Hunter2_1_HD":
            case "Recovered/Card/card_Hunter2_2_HD":
            case "Recovered/Card/card_Hunter_0_HD":
            case "Recovered/Card/card_Hunter_1_HD":
            case "Recovered/Card/card_Hunter_2_HD":
            case "Recovered/Card/card_Knight2_0_HD":
            case "Recovered/Card/card_Knight2_1_HD":
            case "Recovered/Card/card_Knight2_2_HD":
            case "Recovered/Card/card_Knight2_3_HD":
            case "Recovered/Card/card_Knight_0_HD":
            case "Recovered/Card/card_Knight_1_HD":
            case "Recovered/Card/card_Knight_2_HD":
            case "Recovered/Card/card_Knight_3_HD":
            case "Recovered/Card/card_Magician_0_HD":
            case "Recovered/Card/card_Magician_1_HD":
            case "Recovered/Card/card_Magician_2_HD":
            case "Recovered/Card/card_Paladin_0_HD":
            case "Recovered/Card/card_Paladin_1_HD":
            case "Recovered/Card/card_Paladin_2_HD":
            case "Recovered/Card/card_Paladin_3_HD":
            case "Recovered/Card/card_Rogue2_0_HD":
            case "Recovered/Card/card_Rogue2_1_HD":
            case "Recovered/Card/card_Rogue2_2_HD":
            case "Recovered/Card/card_Rogue_0_HD":
            case "Recovered/Card/card_Rogue_1_HD":
            case "Recovered/Card/card_Rogue_2_HD":
            case "Recovered/Card/card_Sentinel_0_HD":
            case "Recovered/Card/card_Sentinel_1_HD":
            case "Recovered/Card/card_Sentinel_2_HD":
            case "Recovered/Card/card_Sentinel_3_HD":
            case "Recovered/Card/card_Wizard_0_HD":
            case "Recovered/Card/card_Wizard_1_HD":
            case "Recovered/Card/card_Wizard_2_HD":
                return true;
            default:
                return false;
        }
    }
}
