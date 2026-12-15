using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Inventory;

public partial class DnDStore
{
    private const int PageSize = 14;
    private string[] Categories => ShopStock.Select(item => item.Category).Distinct().Order().ToArray();
    private static readonly string[] Rarities = ["Common", "Uncommon", "Rare", "Very Rare", "Legendary", "Artifact", "Varies", "Standard"];

    [Parameter, EditorRequired] public SavedCharacter Character { get; set; } = default!;
    [Parameter, EditorRequired] public Func<StorePurchase, Task<GroupInventoryState>> OnPurchase { get; set; } = default!;

    private GroupInventoryState? group;
    private StoreItem? selected;
    private string shop = "";
    private string search = "", category = "", rarity = "", attunement = "", basis = "";
    private string itemConfiguration = "";
    private string[] bases = [];
    private int page, quantity = 1;
    private decimal? maxPrice, overridePrice;
    private decimal discount;
    private string groupPaysSelection = "personal", toGroupSelection = "personal";
    private bool groupPays => groupPaysSelection == "group";
    private bool toGroup => toGroupSelection == "group";
    private bool busy;
    private string? feedback, error;

    private StoreItem[] ShopStock = [];
    private StoreItem[] Filtered => ShopStock.Where(item =>
        (search.Trim().Length == 0 || item.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
            item.Category == "Spell reagent" && item.Description.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)) &&
        (category.Length == 0 || item.Category == category) &&
        (rarity.Length == 0 || item.Rarity == rarity) &&
        (attunement.Length == 0 || item.Attunement == (attunement == "required")) &&
        (maxPrice is null || item.Price <= maxPrice)).ToArray();

    private StorePurchase? Purchase => selected is null ? null : new(selected, basis, quantity, discount, overridePrice, groupPays, toGroup, itemConfiguration);
    private decimal AvailableGold => groupPays ? group?.Coins.TotalGold ?? 0 : Character.Sheet.Equipment.Wallet.TotalGold;
    private bool CanBuy => !busy && (!groupPays && !toGroup || group is not null) &&
        quantity is >= 1 and <= 999 && discount is >= 0 and <= 100 &&
        (bases.Length == 0 || basis.Length > 0) &&
        selected is not null && (selected.Configuration is not { } choice || choice.Accepts(itemConfiguration.Trim())) &&
        Purchase?.Total is { } total && total >= 0 && total <= AvailableGold;

    protected override void OnParametersSet() => LoadShopStock();

    protected override async Task OnInitializedAsync() => await RefreshGroup();

    private void LoadShopStock() => ShopStock = StoreCatalog.For(Character.Sheet.Advanced, shop, PlayRules.Books(Character.Sheet));

    private async Task RefreshGroup()
    {
        try
        {
            (group, _) = await Store.LoadGroupInventoryAsync(Character.Sheet.Party);
        }
        catch (Exception exception) when (exception is JSException or System.Text.Json.JsonException)
        {
            error = "The group inventory couldn’t be loaded.";
        }
    }

    private void ResetPage() => page = 0;

    private void ChangeShop()
    {
        LoadShopStock();
        search = category = rarity = attunement = "";
        maxPrice = null;
        selected = null;
        feedback = error = null;
        ResetPage();
    }

    private StoreItem[] Variants(StoreItem item) => item.EnhancementTier == 0 ? [item] :
        ShopStock.Where(variant => variant.EnhancementTier > 0 && variant.VariantFamily == item.VariantFamily &&
            variant.Category == item.Category).OrderBy(variant => variant.EnhancementTier).ToArray();

    private void SelectVariant(StoreItem detail, ChangeEventArgs e)
    {
        if (Variants(detail).FirstOrDefault(item => item.Name == e.Value?.ToString()) is not { } variant)
            return;

        var previousBasis = basis;
        var previousQuantity = quantity;
        Select(variant);
        if (bases.Contains(previousBasis))
            basis = previousBasis;
        quantity = previousQuantity;
    }

    private void Select(StoreItem item)
    {
        selected = item;
        bases = item.Bases(Character.Sheet.Advanced);
        basis = bases.Length == 1 ? bases[0] : "";
        itemConfiguration = "";
        quantity = 1;
        overridePrice = null;
        feedback = error = null;
    }

    private async Task Buy()
    {
        if (!CanBuy || Purchase is not { } purchase)
            return;
        busy = true;
        feedback = error = null;
        try
        {
            group = await OnPurchase(purchase);
            feedback = $"Bought {purchase.Quantity} × {purchase.Item.InventoryName(purchase.Basis)} for {CoinPurse.FormatPrice(purchase.Total!.Value)} and added it to the {(purchase.ToGroup ? "group" : "personal")} inventory.";
        }
        catch (InvalidOperationException exception)
        {
            error = exception.Message;
            await RefreshGroup();
        }
        catch (Exception exception) when (exception is JSException or System.Text.Json.JsonException)
        {
            error = "The purchase couldn’t be saved. Check browser storage and try again.";
        }
        finally
        {
            busy = false;
        }
    }
}
