using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;

namespace ArchersAdventure;

public partial class MainWindow : Window
{
    private CheckpointStore? _checkpoints;
    private int _savedLevel = 1;
    private GameProgress _progress = new();
    private ProgressSaveQueue? _saveQueue;
    private Task<bool> _lastSave = Task.FromResult(true);
    private Task? _purchaseTask;
    private Task? _loadingTask;
    private bool _closingInProgress;
    private bool _closingApproved;
    private bool _difficultyReady;
    private bool _roundStarted;

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            var path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ArchersAdventure", "checkpoint.txt");
            _checkpoints = new CheckpointStore(path);
            _progress = _checkpoints.Load();
            _progress.ResetUpgrades();
            var store = _checkpoints;
            _saveQueue = new ProgressSaveQueue(snapshot => Task.Run(() => store.Save(snapshot)));
            _savedLevel = _progress.UnlockedLevel;
            if (_savedLevel > 1 || _progress.Round is not null)
            {
                Playfield.Pause();
                CheckpointTitle.Text = $"Resume level {_progress.Round?.Level ?? _savedLevel}?\n{_progress.Round?.Character ?? _progress.Character}";
                CheckpointOverlay.Visibility = Visibility.Visible;
                Loaded += (_, _) => ResumeButton.Focus();
            }
        }
        catch (Exception ex) when (ex is System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException)
        {
            _checkpoints = null;
            MessageBox.Show($"Could not load the checkpoint. Saving is disabled for this session.\n\n{ex.Message}",
                "Checkpoint error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        Playfield.SetProgress(_progress);
        ApplySettings();
        _roundStarted = false;
        if (_savedLevel <= 1 && _progress.Round is null)
        {
            Playfield.Pause();
            Loaded += (_, _) => ShowCharacterSelection();
        }
        DifficultyChoice.SelectedIndex = (int)_progress.Difficulty;
        _difficultyReady = true;
        Playfield.ProgressChanged += (_, _) => QueueSave(_progress);
        Playfield.AutosaveRequested += (_, _) => QueueSave(_progress);
        Activated += (_, _) =>
        {
            FocusPauseOverlay.Visibility = Visibility.Collapsed;
            Playfield.SetWindowActive(true);
        };
        Deactivated += (_, _) =>
        {
            if (!Playfield.IsPaused) FocusPauseOverlay.Visibility = Visibility.Visible;
            Playfield.SetWindowActive(false);
        };
        Loaded += (_, _) => Playfield.SetWindowActive(IsActive);
        Playfield.FlagCollected += (_, _) => UpdateObjective();
        Playfield.FlagLost += (_, _) =>
        {
            if (Playfield.InCastle) UpdateObjective();
            else ObjectiveText.Text = "CAUGHT! THE PRINCESS RETURNED TO HER CAVE - FIND HER AGAIN";
        };
        Playfield.LocationChanged += (_, _) => UpdateObjective();
        Playfield.ShopRequested += (_, _) =>
        {
            Playfield.Pause();
            UpdateShop();
            ShopOverlay.Visibility = Visibility.Visible;
            ShopLeaveButton.Focus();
        };
        Playfield.BossDefeated += (_, _) =>
        {
            if (Playfield.InCastle) UpdateObjective();
            else if (Playfield.HasFlag) ObjectiveText.Text = "BOSS DEFEATED - ESCORT THE PRINCESS HOME";
        };
        Playfield.RoundWon += (_, _) =>
        {
            _roundStarted = false;
            var next = Playfield.Level + 1;
            _savedLevel = Math.Max(_savedLevel, _progress.UnlockedLevel);
            ObjectiveText.Text = "PRINCESS HOME SAFE";
            VictoryTitle.Text = $"Level {Playfield.Level} complete!";
            VictoryDetail.Text = $"Level {next}: +1 enemy, enemies 2% faster, you get +3% speed and fire rate." +
                (next >= 2 ? " Walls now block the way." : string.Empty);
            VictoryOverlay.Visibility = Visibility.Visible;
            NewRoundButton.Focus();
            Keyboard.Focus(NewRoundButton);
        };
    }

    private void UpdateObjective()
    {
        if (Playfield.InCastle)
            ObjectiveText.Text = Playfield.CastleGuardsRemaining > 0
                ? $"CASTLE - DEFEAT {Playfield.CastleGuardsRemaining} GUARDS TO OPEN THE BOSS ROOM"
                : Playfield.CastleBossAlive
                ? "CASTLE BOSS - DODGE ITS ATTACKS AND FIGHT FOR GOLD"
                : "CASTLE CLEARED - LEAVE THROUGH THE SOUTH DOOR";
        else if (Playfield.InShop)
            ObjectiveText.Text = "SAFE ZONE - TRADE WITH THE SHOPKEEPER (E), THEN LEAVE BY THE DOOR";
        else if (Playfield.HasFlag)
            ObjectiveText.Text = Playfield.InCave ? "PRINCESS FOLLOWING - LEAD HER TO THE CAVE EXIT" :
                Playfield.BossAlive ? "DEFEAT THE BOSS, THEN ESCORT THE PRINCESS" : "ESCORT THE PRINCESS TO THE BLUE HOME";
        else
            ObjectiveText.Text = Playfield.InCave ? "FIND THE PRINCESS - THE EXIT IS AT THE LIGHT" :
                $"LEVEL {Playfield.Level}: FIND THE PRINCESS'S CAVE";
    }

    private async void ResumeButton_Click(object sender, RoutedEventArgs e) =>
        await StartLevelAsync(_savedLevel, false, _progress.Round);

    private void DifficultyChoice_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_difficultyReady || DifficultyChoice.SelectedIndex is < 0 or > 2) return;
        _progress.Difficulty = (Difficulty)DifficultyChoice.SelectedIndex;
        _ = QueueSave(_progress);
        Playfield.Focus();
    }

    private void StartFreshButton_Click(object sender, RoutedEventArgs e)
    {
        if (_loadingTask is null && !_closingInProgress) ShowCharacterSelection();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (SettingsKeyDown(e))
        {
            e.Handled = true;
            return;
        }
        var equipmentKey = _progress.Settings.Matches(InputAction.Equipment, e.Key.ToString());
        if (!equipmentKey && e.Key != Key.Escape) return;
        e.Handled = true;
        if (e.IsRepeat) return;
        if (EquipmentOverlay.Visibility == Visibility.Visible)
            CloseEquipment();
        else if (equipmentKey)
            ShowEquipment();
        else if (PauseOverlay.Visibility == Visibility.Visible)
            ContinueGame_Click(sender, e);
        else if (_roundStarted && _loadingTask is null && _purchaseTask is null && !_closingInProgress &&
                 IntroOverlay.Visibility != Visibility.Visible)
        {
            Playfield.Pause();
            PauseOverlay.Visibility = Visibility.Visible;
            PauseContinueButton.Focus();
        }
    }

    private void ContinueGame_Click(object sender, RoutedEventArgs e)
    {
        if (_loadingTask is not null || _closingInProgress || SettingsOverlay.Visibility == Visibility.Visible) return;
        PauseOverlay.Visibility = Visibility.Collapsed;
        if (ShopOverlay.Visibility == Visibility.Visible)
            ShopLeaveButton.Focus();
        else
            Playfield.Resume();
    }

    private async void RestartGame_Click(object sender, RoutedEventArgs e)
    {
        if (_purchaseTask is null) await StartLevelAsync(1, false);
    }

    private void ShowCharacterSelection()
    {
        Playfield.Pause();
        _roundStarted = false;
        CheckpointOverlay.Visibility = Visibility.Collapsed;
        IntroOverlay.Visibility = Visibility.Collapsed;
        CharacterChoices.Items.Clear();
        foreach (var character in Enum.GetValues<CharacterClass>())
        {
            var content = new StackPanel { Width = 156 };
            content.Children.Add(new Image { Source = GameField.RenderCharacterIcon(character), Height = 160 });
            content.Children.Add(new TextBlock
            {
                Text = character.ToString(), FontWeight = FontWeights.Bold, FontSize = 19,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 6)
            });
            content.Children.Add(new TextBlock
            {
                Text = character switch
                {
                    CharacterClass.Swordsman => "Sword and shield\nCleave nearby enemies\nFlurry / Whirlwind / Frost blade",
                    CharacterClass.Wizard => "Crystal staff\nFireballs with splash damage\nQuick cast / Nova / Frost magic",
                    _ => "Longbow and quiver\nFast ranged arrows\nRapid fire / Burst / Frost arrows"
                },
                TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, FontSize = 12
            });
            var button = new Button
            {
                Content = content, Tag = character, Padding = new Thickness(12), Margin = new Thickness(6),
                Background = System.Windows.Media.Brushes.LightSlateGray
            };
            System.Windows.Automation.AutomationProperties.SetName(button, $"Choose {character}");
            button.Click += CharacterChoice_Click;
            CharacterChoices.Items.Add(button);
        }
        CharacterOverlay.Visibility = Visibility.Visible;
        ((Button)CharacterChoices.Items[0]).Focus();
    }

    private async void CharacterChoice_Click(object sender, RoutedEventArgs e)
    {
        if (CharacterOverlay.Visibility != Visibility.Visible || _roundStarted ||
            _loadingTask is not null || _closingInProgress || sender is not Button { Tag: CharacterClass character })
            return;
        var previous = _progress.Character;
        _progress.Character = character;
        await StartLevelAsync(1, false);
        if (CharacterOverlay.Visibility == Visibility.Visible) _progress.Character = previous;
    }

    private async Task StartLevelAsync(int level, bool nextRound, RoundState? resume = null)
    {
        if (_loadingTask is not null || _closingInProgress) return;
        _loadingTask = LoadLevelAsync(level, nextRound, resume);
        await _loadingTask;
        _loadingTask = null;
    }

    private async Task LoadLevelAsync(int level, bool nextRound, RoundState? resume)
    {
        LoadingOverlay.Visibility = Visibility.Visible;
        try
        {
            if (resume is not null)
                await Playfield.ResumeRoundAsync(resume);
            else if (nextRound)
                await Playfield.StartNewRoundAsync();
            else
                await Playfield.StartAtLevelAsync(level);
            CheckpointOverlay.Visibility = Visibility.Collapsed;
            VictoryOverlay.Visibility = Visibility.Collapsed;
            CharacterOverlay.Visibility = Visibility.Collapsed;
            PauseOverlay.Visibility = Visibility.Collapsed;
            ShopOverlay.Visibility = Visibility.Collapsed;
            UpdateObjective();
            _roundStarted = true;
            _ = QueueSave(_progress);
            ShowIntro();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not prepare the level.\n\n{ex.Message}",
                "Level error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowIntro()
    {
        Playfield.Pause();
        IntroTitle.Text = $"Level {Playfield.Level} - {_progress.Character}";
        IntroEnemies.Items.Clear();
        foreach (var enemy in Playfield.EnemyKinds)
        {
            var tile = new StackPanel { Margin = new Thickness(8, 0, 8, 6), Width = 110 };
            tile.Children.Add(new System.Windows.Controls.Image
            {
                Source = GameField.RenderEnemyIcon(enemy), Height = 84, Stretch = System.Windows.Media.Stretch.Uniform
            });
            tile.Children.Add(new TextBlock
            {
                Text = GameField.EnemyName(enemy), TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.WhiteSmoke, FontSize = 12
            });
            IntroEnemies.Items.Add(tile);
        }
        IntroOverlay.Visibility = Visibility.Visible;
        IntroStartButton.Focus();
    }

    private void IntroStartButton_Click(object sender, RoutedEventArgs e)
    {
        IntroOverlay.Visibility = Visibility.Collapsed;
        Playfield.Resume();
    }

    private Task<bool> QueueSave(GameProgress progress, bool resetUpgrades = false)
    {
        if (_roundStarted)
        {
            _progress.Round = Playfield.CaptureRound();
            progress.Round = _progress.Round;
        }
        if (resetUpgrades) progress.ResetUpgrades();
        return _lastSave = SaveProgressAsync(progress);
    }

    private async Task<bool> SaveProgressAsync(GameProgress progress)
    {
        if (_saveQueue is null || _checkpoints is null) return false;
        try
        {
            await _saveQueue.Enqueue(progress);
            return true;
        }
        catch (Exception ex)
        {
            if (_checkpoints is not null)
            {
                _checkpoints = null;
                MessageBox.Show($"Could not save progress. Saving and purchases are disabled for this session.\n\n{ex.Message}",
                    "Checkpoint error", MessageBoxButton.OK, MessageBoxImage.Warning);
                UpdateShop();
            }
            return false;
        }
    }

    private async void PurchaseButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !Enum.TryParse<UpgradeKind>(tag, out var kind) ||
            _checkpoints is null || _purchaseTask is not null || _closingInProgress)
        {
            return;
        }

        _purchaseTask = PurchaseAsync(kind);
        UpdateShop();
        await _purchaseTask;
        _purchaseTask = null;
        UpdateShop();
    }

    private async Task PurchaseAsync(UpgradeKind kind)
    {
        var proposed = _progress.Copy();
        if (!proposed.TryPurchase(kind))
        {
            return;
        }

        if (await QueueSave(proposed))
        {
            _progress.CopyFrom(proposed);
        }
    }

    private async void ShopClassButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !Enum.TryParse<CharacterClass>(tag, out var character) ||
            !Playfield.InShop || ShopOverlay.Visibility != Visibility.Visible ||
            _checkpoints is null || _purchaseTask is not null || _closingInProgress)
            return;

        _purchaseTask = ChangeClassAsync(character);
        UpdateShop();
        await _purchaseTask;
        _purchaseTask = null;
        UpdateShop();
    }

    private async Task ChangeClassAsync(CharacterClass character)
    {
        var proposed = _progress.Copy();
        proposed.Round = Playfield.CaptureRound();
        if (!proposed.TryChangeClass(character)) return;
        _lastSave = SaveProgressAsync(proposed);
        if (await _lastSave)
        {
            _progress.CopyFrom(proposed);
            Playfield.ApplyShopClassChange();
        }
    }

    private void UpdateShop()
    {
        ShopGoldText.Text = $"GOLD: {_progress.Gold}" + (_purchaseTask is null ? "" : "  (saving...)");
        ShopLeaveButton.IsEnabled = _purchaseTask is null && !_closingInProgress;
        ShopArmorButton.IsEnabled = _purchaseTask is null && !_closingInProgress;
        UpdateButton(DamageButton, UpgradeKind.Damage, GameWorld.AttackName(_progress.Character));
        UpdateButton(MovementButton, UpgradeKind.Movement, "Movement speed (+5%)");
        UpdateButton(FireRateButton, UpgradeKind.FireRate, "Attack rate (+5%)");
        UpdateButton(ShieldButton, UpgradeKind.Shield, "Shield charges (+1)");
        UpdateButton(SkillButton, UpgradeKind.Skill, $"{GameWorld.SkillName(_progress.Character)} (Q)");
        SkillDescriptionText.Text = $"{GameWorld.SkillDescription(_progress.Character)} " +
            $"{GameWorld.SkillCooldownSeconds / ArmorEffects.Multiplier(_progress.ArmorBonuses.Skill):0.0}-second cooldown with armor.";
        foreach (var button in new[] { SkillFirstButton, SkillSecondButton })
        {
            var path = Enum.Parse<SkillPath>((string)button.Tag);
            button.Content = new TextBlock
            {
                Text = $"{GameWorld.PathName(_progress.Character, path)} - {GameProgress.SpecializationCost}g\n" +
                    GameWorld.PathDescription(_progress.Character, path) +
                    (_progress.Specialization == path ? "\nCHOSEN" : ""),
                TextWrapping = TextWrapping.Wrap, FontSize = 11
            };
            button.IsEnabled = _checkpoints is not null && _purchaseTask is null && !_closingInProgress &&
                _progress.SkillUnlocked && _progress.Specialization == SkillPath.None &&
                _progress.Gold >= GameProgress.SpecializationCost;
        }
        ClassRefundText.Text = $"Current: {_progress.Character}. Switching removes all purchased upgrades " +
            $"and your skill, refunding 50% of their cost: {_progress.ClassChangeRefund} gold.";
        foreach (var button in new[] { ShopArcherButton, ShopSwordsmanButton, ShopWizardButton })
            button.IsEnabled = _checkpoints is not null && _purchaseTask is null && !_closingInProgress &&
                button.Tag is string tag && tag != _progress.Character.ToString();
    }

    private async void SpecializeButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !Enum.TryParse<SkillPath>(tag, out var path) ||
            _purchaseTask is not null || _closingInProgress || _checkpoints is null ||
            !Playfield.InShop || ShopOverlay.Visibility != Visibility.Visible) return;
        _purchaseTask = SpecializeAsync(path);
        UpdateShop();
        await _purchaseTask;
        _purchaseTask = null;
        UpdateShop();
    }

    private async Task SpecializeAsync(SkillPath path)
    {
        var proposed = _progress.Copy();
        if (proposed.TrySpecialize(path) && await QueueSave(proposed))
            _progress.CopyFrom(proposed);
    }

    private void UpdateButton(Button button, UpgradeKind kind, string label)
    {
        var level = _progress.UpgradeLevel(kind);
        var cost = _progress.UpgradeCost(kind);
        button.Content = kind == UpgradeKind.Skill && _progress.SkillUnlocked
            ? $"{label}  -  unlocked"
            : kind == UpgradeKind.Skill ? $"{label}  -  {cost} gold" : $"{label}  Lv {level}  -  {cost} gold";
        button.IsEnabled = _checkpoints is not null && _purchaseTask is null && !_closingInProgress &&
            _progress.Gold >= cost && (kind != UpgradeKind.Skill || !_progress.SkillUnlocked);
    }

    private void ShopLeaveButton_Click(object sender, RoutedEventArgs e)
    {
        ShopOverlay.Visibility = Visibility.Collapsed;
        Playfield.Resume();
    }

    private async void NewRoundButton_Click(object sender, RoutedEventArgs e)
    {
        if (_purchaseTask is null) await StartLevelAsync(Playfield.Level + 1, true);
    }

    private void QuitButton_Click(object sender, RoutedEventArgs e) => Close();

    protected override async void OnClosing(CancelEventArgs e)
    {
        if (_closingApproved)
        {
            base.OnClosing(e);
            return;
        }

        e.Cancel = true;
        base.OnClosing(e);
        if (_closingInProgress) return;
        _closingInProgress = true;
        DifficultyChoice.IsEnabled = false;
        Playfield.Pause();
        UpdateShop();
        if (_loadingTask is not null) await _loadingTask;
        Playfield.Pause();
        if (_purchaseTask is not null) await _purchaseTask;
        await _lastSave;
        await QueueSave(_progress, resetUpgrades: true);
        _closingApproved = true;
        Close();
    }
}
