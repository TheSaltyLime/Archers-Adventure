using System.Windows;
using System.Windows.Controls;

namespace ArchersAdventure;

public partial class MainWindow
{
    private bool _armorFromShop;
    private bool _updatingArmor;
    private string? _armorFeedback;

    private void EquipmentButton_Click(object sender, RoutedEventArgs e) => ShowEquipment();

    private void ShowEquipment()
    {
        if (!_roundStarted || _loadingTask is not null || _purchaseTask is not null || _closingInProgress ||
            IntroOverlay.Visibility == Visibility.Visible || EquipmentOverlay.Visibility == Visibility.Visible ||
            SettingsOverlay.Visibility == Visibility.Visible ||
            PauseOverlay.Visibility == Visibility.Visible)
            return;
        _armorFromShop = ShopOverlay.Visibility == Visibility.Visible;
        _armorFeedback = null;
        Playfield.Pause();
        if (_armorFromShop) _progress.PrepareArmorStock(Playfield.Level);
        EquipmentOverlay.Visibility = Visibility.Visible;
        UpdateEquipment();
        ArmorCloseButton.Focus();
    }

    private void ArmorClose_Click(object sender, RoutedEventArgs e) => CloseEquipment();

    private void ArmorSort_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && EquipmentOverlay.Visibility == Visibility.Visible) UpdateEquipment();
    }

    private void CloseEquipment()
    {
        if (_purchaseTask is not null || _closingInProgress) return;
        EquipmentOverlay.Visibility = Visibility.Collapsed;
        if (_armorFromShop)
        {
            UpdateShop();
            ShopArmorButton.Focus();
        }
        else Playfield.Resume();
    }

    private static Guid? SelectedArmor(ListBox list) =>
        list.SelectedItem is ListBoxItem { Tag: Guid id } ? id : null;

    private void UpdateEquipment()
    {
        _updatingArmor = true;
        var owned = SelectedArmor(ArmorInventoryList);
        var stock = SelectedArmor(ArmorStockList);
        ArmorInventoryList.Items.Clear();
        ArmorStockList.Items.Clear();
        var sorted = ArmorSortChoice.SelectedIndex switch
        {
            1 => _progress.ArmorInventory.OrderByDescending(item => item.Quality),
            2 => _progress.ArmorInventory.OrderByDescending(item => item.Level),
            3 => _progress.ArmorInventory.OrderByDescending(item => item.SellPrice),
            _ => _progress.ArmorInventory.OrderBy(item => item.Slot)
        };
        foreach (var item in sorted.ThenBy(item => item.Name))
        {
            var worn = _progress.EquippedArmorIds[(int)item.Slot] == item.Id ? "[WORN] " : "";
            var favorite = _progress.FavoriteArmorIds.Contains(item.Id) ? "[FAV] " : "";
            var row = ArmorRow(item, $"{worn}{favorite}{item.Name} (Lv {item.Level})");
            ArmorInventoryList.Items.Add(row);
            if (item.Id == owned) ArmorInventoryList.SelectedItem = row;
        }
        if (_armorFromShop)
            foreach (var item in _progress.ArmorStock)
            {
                var row = ArmorRow(item, $"{item.Name} - {item.BuyPrice}g");
                ArmorStockList.Items.Add(row);
                if (item.Id == stock) ArmorStockList.SelectedItem = row;
            }
        ArmorStatusText.Text = $"Inventory: {_progress.ArmorInventory.Count}/{GameProgress.InventoryCapacity}   Gold: {_progress.Gold}" +
            (_purchaseTask is not null ? "   Saving..." : _checkpoints is null ? "   Saving unavailable; changes disabled." : "") +
            (_armorFeedback is null ? "" : "\n" + _armorFeedback);
        ArmorPreview.Source = GameField.RenderCharacterIcon(_progress.Character, _progress);
        ArmorEquippedText.Text = string.Join("\n\n", Enum.GetValues<ArmorSlot>().Select(slot =>
            $"{slot}: {_progress.EquippedArmor(slot)?.Name ?? "Empty"}"));
        ArmorStatsText.Text = "ARMOR TOTALS\n" + _progress.ArmorBonuses.Summary;
        ArmorCloseButton.IsEnabled = _purchaseTask is null && !_closingInProgress;
        _updatingArmor = false;
        UpdateArmorSelection();
    }

    private void ArmorSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_updatingArmor && IsLoaded) UpdateArmorSelection();
    }

    private static ListBoxItem ArmorRow(ArmorItem item, string label) => new()
    {
        Tag = item.Id, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, FontSize = 12 }
    };

    private void UpdateArmorSelection()
    {
        var item = _progress.ArmorInventory.Find(armor => armor.Id == SelectedArmor(ArmorInventoryList));
        var stock = _progress.ArmorStock.Find(armor => armor.Id == SelectedArmor(ArmorStockList));
        var enabled = _checkpoints is not null && _purchaseTask is null && !_closingInProgress;
        var worn = item is not null && _progress.EquippedArmorIds[(int)item.Slot] == item.Id;
        ArmorItemText.Text = item is null ? "Select armor to see bonuses and drawbacks." :
            $"{item.Name}\n{item.Slot} / Creature level {item.Level}\n{item.Effects.Summary}\nSell value: {item.SellPrice} gold\n" +
            _progress.ArmorComparison(item);
        ArmorStockText.Text = !_armorFromShop ? "Visit a shopkeeper to buy or sell armor." :
            stock is null ? "Select a shop item to inspect it." :
            $"{stock.Name}\n{stock.Slot} / Level {stock.Level}\n{stock.Effects.Summary}\nPrice: {stock.BuyPrice} gold\n" +
            _progress.ArmorComparison(stock);
        ArmorEquipButton.IsEnabled = enabled && item is not null && !worn;
        ArmorUnequipButton.IsEnabled = enabled && worn;
        ArmorSellButton.IsEnabled = enabled && _armorFromShop && item is not null && !worn &&
            !_progress.FavoriteArmorIds.Contains(item.Id);
        ArmorFavoriteButton.IsEnabled = enabled && item is not null;
        ArmorSellAllButton.IsEnabled = enabled && _armorFromShop && _progress.ArmorInventory.Any(owned =>
            !_progress.FavoriteArmorIds.Contains(owned.Id) && !_progress.EquippedArmorIds.Contains(owned.Id));
        ArmorBuyButton.IsEnabled = enabled && _armorFromShop && stock is not null &&
            _progress.Gold >= stock.BuyPrice && _progress.ArmorInventory.Count < GameProgress.InventoryCapacity;
    }

    private async void ArmorAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string action } || _purchaseTask is not null ||
            _closingInProgress || _checkpoints is null || EquipmentOverlay.Visibility != Visibility.Visible)
            return;
        var id = SelectedArmor(action == "buy" ? ArmorStockList : ArmorInventoryList);
        if (id is null && action != "sell-all") return;
        _armorFeedback = null;
        _purchaseTask = ChangeArmorAsync(action, id ?? Guid.Empty);
        UpdateEquipment();
        await _purchaseTask;
        _purchaseTask = null;
        UpdateEquipment();
    }

    private async Task ChangeArmorAsync(string action, Guid id)
    {
        var proposed = _progress.Copy();
        var trading = _armorFromShop && Playfield.InShop && Playfield.NearShopkeeper;
        var changed = action switch
        {
            "equip" => proposed.TryEquipArmor(id),
            "unequip" => proposed.TryUnequipArmor(id),
            "buy" when trading => proposed.TryBuyArmor(id),
            "sell" when trading => proposed.TrySellArmor(id),
            "favorite" => proposed.TryToggleFavorite(id),
            "sell-all" when trading => proposed.SellUnwantedArmor() > 0,
            _ => false
        };
        if (!changed)
        {
            _armorFeedback = "That action is unavailable. Check your gold, inventory space, and equipped items.";
            return;
        }
        if (await QueueSave(proposed))
        {
            _progress.CopyFrom(proposed);
            Playfield.InvalidateVisual();
        }
    }
}
