namespace DndCharacterSheet;

internal static class SpecialtySuggestions
{
    internal static string[] For(string skill) => skill switch
    {
        "Acrobatics" => ["Balancing", "Escaping restraints", "Rope swinging", "Tumbling"],
        "Animal Handling" => ["Calming animals", "Driving teams", "Riding", "Training animals"],
        "Arcana" => ["Construct lore", "Dragon lore", "Elemental magic", "Fey magic", "Planar lore"],
        "Athletics" => ["Climbing", "Distance running", "Jumping", "Lifting", "Swimming"],
        "Culture" => ["Court etiquette", "Local laws", "Regional trade", "Streetwise"],
        "Deception" => ["Ciphers", "Hiding emotions", "Impersonation", "Mimicry"],
        "Engineering" => ["Architecture", "Gadgetry", "Mechanical traps", "Siege engines"],
        "History" => ["Ancient empires", "Genealogy", "Legends", "Military history"],
        "Insight" => ["Detecting lies", "Reading emotions", "Sensing motives"],
        "Intimidation" => ["Displays of authority", "Interrogation", "Subtle threats", "Weapon displays"],
        "Investigation" => ["Appraisal", "Deciphering clues", "Forensics", "Research", "Trapfinding"],
        "Medicine" => ["Diagnosing disease", "Herbal remedies", "Poisons", "Veterinary care"],
        "Nature" => ["Astronomy", "Beast lore", "Plant lore", "Weather"],
        "Perception" => ["Listening", "Scent tracking", "Spotting distant details", "Spotting invisible objects"],
        "Performance" => ["Acting", "Dancing", "Public speaking", "Singing", "Writing"],
        "Persuasion" => ["Bribery", "Diplomacy", "Flattery", "Leadership", "Negotiation"],
        "Religion" => ["Celestial lore", "Cults", "Holy symbols", "Prophecy", "Undead lore"],
        "Sleight of Hand" => ["Concealing objects", "Misdirection", "Pickpocketing"],
        "Stealth" => ["Blending into crowds", "Camouflage", "Scouting a location"],
        "Survival" => ["Dungeon navigation", "Foraging", "Hunting", "Tracking", "Wayfinding"],
        _ => []
    };
}
