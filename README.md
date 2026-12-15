# D&D Character Sheet

A Blazor WebAssembly app for creating and playing 2014 5e and Advanced 5e characters. The browser runs the rules. The portable Windows launcher can also host a shared repository for the group.

## Run locally

From the folder containing `DndCharacterSheet.csproj`, use a .NET SDK that supports .NET 10.

```powershell
dotnet run --project DndCharacterSheet.csproj
```

Open the address printed in the terminal. Stop the development server with Ctrl+C. Use a test character when changing game rules. The development server and portable launcher can have different saved characters.

## Where to edit

| Goal | Start here |
| --- | --- |
| Change navigation or the overall layout | `Layout/`, `App.razor`, `wwwroot/css/app.css` |
| Change character creation steps | `Pages/Creation/NewCharacterPage.razor` and its C# file |
| Change which classes or subclasses appear | `Rules/CharacterCreation/CharacterOptions.cs` |
| Change level-up choices or previews | `Pages/Leveling/LevelUpForm.razor.cs` and `Rules/Progression/` |
| Change the character sheet | `Pages/Sheet/CharacterReview.razor` |
| Change AC, skill or attack calculations | `Rules/Play/CharacterStats.cs` |
| Change an item's bonuses or equipment requirements | `Rules/Equipment/EquipmentItems.cs` and `ItemEffectRules.cs` |
| Change prices, purchase choices or stock | `Rules/Store/` and `Pages/Inventory/DnDStore.razor.cs` |
| Change spells offered during play | `Pages/Play/PlayControls.Spellcasting.razor.cs`, `Rules/Spells/` and `Rules/Equipment/ItemSpellRules.cs` |
| Change status effects | `Rules/Play/Conditions.cs`, `Rules/Spells/SpellStatusRules.cs` and `Pages/Play/ConditionEditor.razor` |
| Change the printable sheet | `Pages/Sheet/CharacterPrint.razor` and its CSS |
| Change saving or backups | `Models/SavedCharacter.cs`, `Storage/CharacterStore.cs`, `wwwroot/characterStorage.js` and `tools/portable/PortableLauncher.cs` |

For larger components, `.razor` contains markup, `.razor.cs` contains event handlers and state, and `.razor.css` styles that component. Smaller components keep short handlers in an `@code` block. The files named `PlayControls.*.razor.cs` are parts of one class. Start with `Actions` for action availability, `Combat` for turns, `Health` for damage and healing, and `Rest` for recovery.

## Editing reference text

The **Rules** button opens an offline search without navigating away. It follows the current wizard or saved sheet. Elsewhere, expand **Browse** to pick books for the reference alone. Search by name or words in the description and use the category menu to narrow results. The reference covers the app’s catalogs and selected combat rules, not full book text.

To index a new category, add its source-filtered entries to `Rules/Reference/RuleIndex.cs`. Book IDs and titles live in `Rules/Reference/ReferenceScope.cs`. Test both an enabled and a disabled book in `tools/ProgressionChecks/Program.cs`.

Open the appropriate file in `Data/` and use VS Code's search to find the exact feature, item or spell. Save as UTF-8 and rebuild the app. The JSON files are embedded at build time.

| File | What it controls |
| --- | --- |
| `SpellDetails.json` | Spell descriptions, facts and class lists. Check the book when two spells have the same name. |
| `ClassFeatureDetails.json` | Class-specific explanations. Look for keys such as `Rogue` and `A5E Rogue`. |
| `LegacyLevelFeatures.json`, `AdvancedLevelFeatures.json` | Base class gains. The first row is level 1 and the last is level 20. Keep blank levels in place. |
| `SubclassProgression.json` | Subclass milestones, descriptions and references. Some subclasses also have dedicated rules under `Rules/Classes/`. |
| `FeatDetails.json` | Feat descriptions and prerequisites. Choices and mechanical effects live in `Rules/Feats/`. |
| `StoreItems.json` | Store catalog. The store rules also generate variants, mundane gear and spell supplies. |
| `CreatureForms.json` | Transformation presets. |
| `CharacterNames.json` | Name suggestion pools. |

For example, to update a spell's wording, find its name and book in `SpellDetails.json` and edit `Description`. Preserve the name and class access unless those are part of the change. Check the spell in both the spellbook and action menu. Some attack and damage reminders read the description.

Names can also be lookup keys in saved characters. Before renaming one, search the project for its existing spelling and test an older save. Changing a description alone does not implement a new mechanical effect.

## How a change reaches a saved character

1. The sheet reads permanent choices from `CharacterReviewData`, equipment from `GearState` and session state from `PlayState`.
2. `EquipmentItems.EffectiveSheet` derives equipped bonuses without writing them into permanent scores. This keeps equipment from changing ASI eligibility.
3. During play, `PlayControls.Commit` reconciles dependent effects and sends the updated character to the parent sheet. `SavedCharacterPage.SavePlay` coordinates the save through `CharacterStore`.
4. The JavaScript storage adapter handles browser storage and communication with the shared host. Test changes to serialization with an exported copy and two browser sessions. Preserve conflict checks to avoid overwriting someone else's changes.

## Check your work

```powershell
dotnet build -c Release
dotnet run --project tools/ProgressionChecks
```

The checks load the embedded catalogs, exercise condition and AC examples, scan single-class progression through level 20 and check level totals for two-class splits. They do not simulate every decision or verify every rule against the books.

For UI changes, try a narrow phone, tablet and laptop width. Open a character, check the changed control, reload, and verify that the expected state survived. For portable builds, also test a second device against a disposable repository. Keep personal saves and source PDFs out of the published app.

## Saves, history and synchronization

Run `node tools/StorageChecks.mjs` with a recent Node.js to exercise the storage
module using an in-memory host and local storage. No player saves are required.

The browser stages a complete transaction before committing it. History records
use the separate `dnd-character-sheet:history:` prefix and store pre-change
snapshots (up to 20 entries, targeting 500,000 serialized characters per sheet).
Character-only exports omit the history. The Windows host also rotates the
previous complete repository file on write. Manual off-device backups remain
important because these files share the same disk.

Open, visible pages check the repository revision every six seconds and when
the page wakes up. The host checks If-Match on writes. A pending patch lives in
the browser for this origin and replays only when every affected record still
matches its original state. This supports interrupted sessions after the app
loads. It does not provide offline startup or automatic conflict merging.
Unsaved text in an editor is only protected once its Save action runs.
