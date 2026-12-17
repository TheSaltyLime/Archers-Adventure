using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ArchersAdventure;

public partial class MainWindow
{
    private PlayerSettings _settingsDraft = new();
    private InputAction? _rebindingAction;

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_purchaseTask is not null || _closingInProgress) return;
        _settingsDraft = _progress.Settings.Copy();
        _rebindingAction = null;
        SettingsFeedback.Text = "";
        SettingsOverlay.Visibility = Visibility.Visible;
        RefreshSettings();
    }

    private void RefreshSettings()
    {
        EffectsChoice.SelectedIndex = (int)_settingsDraft.Effects;
        ReducedMotionChoice.IsChecked = _settingsDraft.ReducedMotion;
        MenuScaleChoice.Value = _settingsDraft.MenuScale;
        BindingChoices.Items.Clear();
        foreach (var action in Enum.GetValues<InputAction>())
        {
            var button = new Button
            {
                Content = $"{action}: {_settingsDraft.Binding(action)}",
                Tag = action, Margin = new Thickness(3), Padding = new Thickness(8, 5, 8, 5)
            };
            button.Click += RebindButton_Click;
            BindingChoices.Items.Add(button);
        }
    }

    private void RebindButton_Click(object sender, RoutedEventArgs e)
    {
        if (_purchaseTask is not null || sender is not Button { Tag: InputAction action }) return;
        CaptureSettingsValues();
        _rebindingAction = action;
        SettingsFeedback.Text = $"Press a new key for {action}. Esc cancels key capture.";
    }

    private bool SettingsKeyDown(KeyEventArgs e)
    {
        if (SettingsOverlay.Visibility != Visibility.Visible) return false;
        if (e.IsRepeat) return true;
        if (_rebindingAction is { } action)
        {
            if (e.Key == Key.Escape)
            {
                _rebindingAction = null;
                SettingsFeedback.Text = "Key capture cancelled.";
            }
            else if (_settingsDraft.TryBind(action, e.Key.ToString(), out var error))
            {
                _rebindingAction = null;
                SettingsFeedback.Text = "Binding updated. Apply to save.";
                RefreshSettings();
            }
            else SettingsFeedback.Text = error;
            return true;
        }
        if (e.Key != Key.Escape) return false;
        CloseSettings();
        return true;
    }

    private void SettingsBack_Click(object sender, RoutedEventArgs e) => CloseSettings();
    private void CloseSettings()
    {
        if (_purchaseTask is not null || _closingInProgress) return;
        SettingsOverlay.Visibility = Visibility.Collapsed;
        _rebindingAction = null;
        PauseContinueButton.Focus();
    }

    private void SettingsDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (_purchaseTask is not null) return;
        _settingsDraft = new PlayerSettings();
        _rebindingAction = null;
        SettingsFeedback.Text = "Defaults restored in preview. Apply to save.";
        RefreshSettings();
    }

    private async void SettingsApply_Click(object sender, RoutedEventArgs e)
    {
        if (_purchaseTask is not null || _closingInProgress || _checkpoints is null) return;
        CaptureSettingsValues();
        if (!_settingsDraft.IsValid())
        {
            SettingsFeedback.Text = "Settings are invalid. Restore defaults or correct the bindings.";
            return;
        }
        var proposed = _progress.Copy();
        proposed.Settings = _settingsDraft.Copy();
        _purchaseTask = SaveSettingsAsync(proposed);
        SettingsForm.IsEnabled = false;
        DifficultyChoice.IsEnabled = false;
        await _purchaseTask;
        _purchaseTask = null;
        SettingsForm.IsEnabled = true;
        DifficultyChoice.IsEnabled = !_closingInProgress;
    }

    private void CaptureSettingsValues()
    {
        _settingsDraft.Effects = (EffectQuality)EffectsChoice.SelectedIndex;
        _settingsDraft.ReducedMotion = ReducedMotionChoice.IsChecked == true;
        _settingsDraft.MenuScale = Math.Round(MenuScaleChoice.Value, 2);
    }

    private async Task SaveSettingsAsync(GameProgress proposed)
    {
        if (await QueueSave(proposed))
        {
            _progress.CopyFrom(proposed);
            ApplySettings();
            SettingsFeedback.Text = "Settings saved.";
        }
        else SettingsFeedback.Text = "Could not save settings. No changes were applied.";
    }

    private void ApplySettings()
    {
        foreach (var overlay in new FrameworkElement[] { CheckpointOverlay, VictoryOverlay, ShopOverlay,
            CharacterOverlay, IntroOverlay, EquipmentOverlay, PauseOverlay, SettingsOverlay })
            overlay.LayoutTransform = new ScaleTransform(_progress.Settings.MenuScale, _progress.Settings.MenuScale);
        EquipmentButton.Content = $"Equipment ({_progress.Settings.Binding(InputAction.Equipment)})";
        MoveUpHint.Text = _progress.Settings.Binding(InputAction.MoveUp);
        MoveLeftHint.Text = _progress.Settings.Binding(InputAction.MoveLeft);
        MoveDownHint.Text = _progress.Settings.Binding(InputAction.MoveDown);
        MoveRightHint.Text = _progress.Settings.Binding(InputAction.MoveRight);
        ArmorCloseButton.Content = $"Back ({_progress.Settings.Binding(InputAction.Equipment)} / Esc)";
        ControlsHint.Text = $"{_progress.Settings.Binding(InputAction.Attack)} / click: attack | " +
            $"{_progress.Settings.Binding(InputAction.Skill)}: skill | " +
            $"{_progress.Settings.Binding(InputAction.Defense)}: defense | Esc: menu";
        Playfield.InvalidateVisual();
    }
}
