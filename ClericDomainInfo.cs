namespace DndCharacterSheet;

// Sourcebook flavor is paraphrased so these entries stay short enough to scan in the picker.
internal static class ClericDomainInfo
{
    private const string Handbook = "Player’s Handbook (2014)";
    private const string Tasha = "Tasha’s Cauldron of Everything";
    private const string Xanathar = "Xanathar’s Guide to Everything";
    private const string SwordCoast = "Sword Coast Adventurer’s Guide";
    private const string Advanced = "Level Up: Adventurer’s Guide";

    internal static ChoiceInfo? Find(string name) => Domains.GetValueOrDefault(name);

    private static ChoiceInfo Entry(string name, string book, string pages, string description, params string[] benefits) =>
        new(name, description, benefits, $"{book} · {pages}");

    private static readonly Dictionary<string, ChoiceInfo> Domains = new()
    {
        ["Knowledge Domain"] = Entry("Knowledge Domain", Handbook, "pp. 59–60",
            "Knowledge clerics consider learning a sacred pursuit. One might collect lost tomes for a public library or spread the practical arts of invention. Another might guard dangerous secrets or search ruined places for truths their god has deliberately hidden. Choose this domain if you want solving mysteries and deciding who deserves the answers to be part of your faith.",
            "Blessings of Knowledge grants two languages and doubled proficiency in two lore skills.",
            "Channel Divinity can supply a skill or tool proficiency on demand. Later features uncover thoughts and memories."),
        ["Life Domain"] = Entry("Life Domain", Handbook, "p. 60",
            "Life clerics draw on the positive energy that sustains living things. Their calling may grow from the worship of a healing deity, a harvest god, or a patron of hearth and community. They tend the sick, defend vulnerable people, and drive back undeath. A Life cleric can be as much a village caretaker as a battlefield medic.",
            "Heavy armor proficiency and improved healing from leveled spells.",
            "Preserve Life distributes healing among badly wounded creatures."),
        ["Light Domain"] = Entry("Light Domain", Handbook, "pp. 60–61",
            "For Light clerics, radiance can represent rebirth, truth, vigilance, or beauty. Some serve watchful gods who expose lies and hidden dangers. Others see art or the rising sun as a way to renew the spirit. In an adventuring party, their light both shields companions and burns away threats in the dark.",
            "Bonus Light cantrip and Warding Flare to hinder attacks.",
            "Fire and radiant offense, including Radiance of the Dawn and Fireball."),
        ["Nature Domain"] = Entry("Nature Domain", Handbook, "pp. 61–62",
            "Nature clerics champion the interests of a particular deity of the wild, whether that god keeps a quiet spring or rules a forbidding forest. A cleric might bless a harvest, hunt creatures despoiling the woods, or bring a blight down on those who offend their patron. The choice suits someone whose relationship to nature includes a specific divine duty.",
            "Heavy armor proficiency, a druid cantrip, and a choice of nature-related skill.",
            "Channel Divinity can charm animals and plants. Dampen Elements later helps protect against elemental damage."),
        ["Tempest Domain"] = Entry("Tempest Domain", Handbook, "p. 62",
            "Tempest clerics serve the powers of storm, sea, and sky. A coastal priest might protect sailors and teach respect for the ocean, while another cleric delivers a storm god’s swift judgment. Thunder and lightning are reminders of what their patron can do, whether the cleric means to inspire courage or fear.",
            "Heavy armor and martial weapon proficiency, plus a lightning or thunder retaliation.",
            "Destructive Wrath maximizes a lightning or thunder damage roll."),
        ["Trickery Domain"] = Entry("Trickery Domain", Handbook, "pp. 62–63",
            "Trickery clerics serve patrons of thieves, rebels, gamblers, and liberators. Their faith makes room for pranks and deception as ways to embarrass the powerful, free prisoners, or challenge traditions that have outlived their purpose. A Trickery cleric is at home when a disguise or diversion will accomplish more than a frontal assault.",
            "Blessing of the Trickster aids a companion’s Stealth.",
            "Domain spells support disguises, stealth, and escape. Invoke Duplicity creates an illusory double."),
        ["War Domain"] = Entry("War Domain", Handbook, "p. 63",
            "War clerics see battle as an expression of faith. Some serve gods of honor and protect those who fight for a just cause. Others answer to gods of conquest or glory, or follow patrons who honor warriors on every side. Decide what your cleric considers a worthy fight and what their god demands once it begins.",
            "Heavy armor and martial weapon proficiency, plus limited bonus-action weapon attacks.",
            "Guided Strike helps land a decisive hit. War God’s Blessing later does the same for an ally."),
        ["Arcana Domain"] = Entry("Arcana Domain", SwordCoast, "pp. 125–126",
            "Arcana clerics worship powers that understand magic as part of the fabric of reality. A devotee of Mystra might treat magical knowledge as a responsibility and protect others from its misuse. Another cleric may seek arcane power for its own sake. This domain suits a scholar-priest who wants to study spells, confront otherworldly beings, and draw on some of a wizard’s repertoire.",
            "Arcana proficiency and two Wizard cantrips that count as Cleric cantrips.",
            "Arcane Abjuration turns certain extraplanar creatures. Later features remove spells affecting allies and grant high-level Wizard spells."),
        ["Forge Domain"] = Entry("Forge Domain", Xanathar, "pp. 18–19",
            "Forge clerics honor the patience and skill that turn raw metal into tools, armor, and works of art. Their service might begin at a village smithy and lead them into a lost mine to recover rare materials or rescue an artisan’s work. They take pride in things made well and often carry their own craft into battle.",
            "Heavy armor and smith’s tools proficiency. Blessing of the Forge improves a weapon or suit of armor.",
            "Artisan’s Blessing fashions objects from metal. Later features improve protection against fire."),
        ["Grave Domain"] = Entry("Grave Domain", Xanathar, "pp. 19–20",
            "Grave clerics protect the boundary between life and death. They ease the suffering of the dying, lay wandering spirits to rest, and oppose undeath as a violation of that boundary. Their duty can also mean pulling someone back from death long enough to finish important work. The domain suits a compassionate caretaker, a solemn funeral priest, or an undead hunter.",
            "Circle of Mortality strengthens healing for creatures at 0 HP. Eyes of the Grave senses nearby undead.",
            "Path to the Grave sets up an ally’s powerful hit. Later, Sentinel at Death’s Door can cancel a critical hit."),
        ["Order Domain"] = Entry("Order Domain", Tasha, "pp. 31–32",
            "Order clerics believe that just laws give people obligations to one another and keep chaos at bay. They value discipline and legitimate authority, and expect leaders to be replaced when they fail their duties. Your cleric might be a magistrate, a military chaplain, or a reformer insisting that the powerful follow the same rules as everyone else.",
            "Heavy armor proficiency and a choice of Intimidation or Persuasion.",
            "Voice of Authority lets an ally make a reaction attack when you target them with a leveled spell. Order’s Demand can charm enemies."),
        ["Peace Domain"] = Entry("Peace Domain", Tasha, "pp. 32–33",
            "Peace clerics arbitrate disputes, witness treaties, and help communities rebuild trust. Their calling can also put them in harm’s way when others threaten that peace. Their blessings express a particular ideal: companions who share their burdens can withstand more together than they could alone.",
            "Choose Insight, Performance, or Persuasion proficiency. Emboldening Bond bolsters bonded allies’ rolls.",
            "Balm of Peace heals allies as you move past them. Protective Bond later lets allies take damage for one another."),
        ["Twilight Domain"] = Entry("Twilight Domain", Tasha, "pp. 34–35",
            "Twilight clerics keep watch at the threshold between daylight and night. They understand darkness as a place of rest and comfort as well as danger. Rather than banish every shadow, they venture into it to protect those who need to sleep, travel, or find their way home. This domain suits a night watchkeeper, a guide, or a guardian of safe places.",
            "Heavy armor and martial weapons. Eyes of Night shares darkvision, and Vigilant Blessing helps a creature act early.",
            "Twilight Sanctuary can grant temporary HP or end charm or frighten effects on allies."),
        ["Healer"] = Entry("Healer", Advanced, "pp. 159–160",
            "Healers devote themselves to preserving the spark of life. Some take vows of peace, while others keep their companions alive through dangerous work in service of a cause. Their power might come from prayer, communion with nature, or an oath made at a desperate moment. A Healer’s devotion is most visible when someone vulnerable needs protection.",
            "Add Wisdom to eligible healing spells and gain Spare the Dying as a bonus cantrip.",
            "Better Than Cure reacts to protect an ally. Healing Aura improves allies’ short-rest healing."),
        ["Oracle"] = Entry("Oracle", Advanced, "pp. 160–162",
            "Oracles receive glimpses beyond ordinary sight, from ancestral whispers and prophetic dreams to signs most people overlook. Some preserve knowledge already gathered by others. Some pursue discoveries or glimpse events that have yet to happen. An Oracle must decide when to share a revelation and when keeping it secret is the wiser course.",
            "Unfickle Fate gives a creature a premonition it can spend to reroll.",
            "Divination spells and Channel Divinity reveal information by letting you perceive through distant creatures."),
        ["Sun Priest"] = Entry("Sun Priest", Advanced, "pp. 162–163",
            "Sun Priests revere light in many forms, from the warmth of a household hearth to the first rays of sunrise or a flame fierce enough to cleanse. Some spread that warmth through celebrations and kindness. Others seek to illuminate hidden knowledge or wield fire against whatever threatens their community.",
            "Choose a bonus illumination cantrip. Flash Fight can expose an enemy or protect an ally.",
            "Radiant Burst disperses magical darkness and can blind enemies or deal radiant damage."),
        ["Warpriest"] = Entry("Warpriest", Advanced, "pp. 163–164",
            "Warpriests combine a warrior’s training with a cleric’s commitment to a cause. Some serve martial gods. Others earn a higher power’s attention through years of discipline or a courageous act of service. They bring their faith into the thick of a fight, answering attacks against companions with a blessed blade and sheltering them from the next blow.",
            "Proficiency with all armor and common weapons. Boon of the Protector can retaliate when a nearby foe strikes.",
            "Later features reward melee fighting with greater precision and divine weapon damage.")
    };
}
