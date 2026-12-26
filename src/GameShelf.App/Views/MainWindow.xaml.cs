using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using GameShelf.App.Helpers;
using GameShelf.App.Services;
using GameShelf.App.Theme;
using GameShelf.App.ViewModels;

namespace GameShelf.App.Views;

/// <summary>
/// Application shell. Hosts the glass design system scoped to this window's
/// resources (see MainWindow.xaml), owns the Soft/Liquid theme toggle and
/// tray-minimize behaviour, and provides keyboard/controller focus shortcuts.
/// Persisted choices live in <see cref="MainViewModel"/> settings.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly TrayIconService _trayIconService;
    private GlassVariant _variant;

    public MainWindow(
        MainViewModel viewModel,
        GlassVariantOptions variantOptions,
        TrayIconService trayIconService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _trayIconService = trayIconService;
        DataContext = viewModel;

        _variant = variantOptions.InitialVariant;
        ThemeManager.Apply(_variant, Resources);
        ApplyVariantToUi();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _trayIconService.OpenRequested += OnTrayOpenRequested;
        _trayIconService.ExitRequested += OnTrayExitRequested;
        Loaded += OnLoaded;
        StateChanged += OnStateChanged;
        Closed += OnClosed;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        if (_variant != _viewModel.ThemeVariant)
        {
            _variant = _viewModel.ThemeVariant;
            ThemeManager.Apply(_variant, Resources);
            ApplyVariantToUi();
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowTheme.ApplyDarkTitleBar(this);
    }

    private async void OnThemeToggleClick(object sender, RoutedEventArgs e)
    {
        await _viewModel.SetThemeVariantAsync(_variant.Other());
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ThemeVariant) &&
            _variant != _viewModel.ThemeVariant)
        {
            _variant = _viewModel.ThemeVariant;
            ThemeManager.Apply(_variant, Resources);
            ApplyVariantToUi();
        }
    }

    private void ApplyVariantToUi()
    {
        VariantLabel.Text = _variant.DisplayName();
        ThemeToggleButton.Content = $"Switch to {_variant.Other().DisplayName()}";
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _viewModel.MinimizeToTray)
        {
            Hide();
            _trayIconService.Show();
        }
    }

    private void OnTrayOpenRequested(object? sender, EventArgs e)
    {
        _trayIconService.Hide();
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Focus();
    }

    private void OnTrayExitRequested(object? sender, EventArgs e)
    {
        _trayIconService.Hide();
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _trayIconService.OpenRequested -= OnTrayOpenRequested;
        _trayIconService.ExitRequested -= OnTrayExitRequested;
        _trayIconService.Dispose();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Controller/D-pad navigation rides on WPF directional keyboard
        // focus (arrow keys + Enter/Space on the focused card). Ctrl+F is
        // the one shortcut that needs code-behind because it moves focus.
        if (e.Key == Key.F &&
            (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            LibrarySearchBox.Focus();
            LibrarySearchBox.SelectAll();
            e.Handled = true;
        }
    }
}
