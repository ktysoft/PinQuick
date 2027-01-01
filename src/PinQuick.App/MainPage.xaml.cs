using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using PinQuick.App.Converters;
using PinQuick.App.Dialogs;
using PinQuick.App.Services;
using PinQuick.App.ViewModels;
using PinQuick.Core.Models;
using PinQuick.Core.Services;

namespace PinQuick.App;

public sealed partial class MainPage : Page
{
    public MainViewModel ViewModel { get; }

    public MainPage()
    {
        InitializeComponent();
        RootGrid.AllowDrop = true;

        _statusTimer = DispatcherQueue.CreateTimer();
        _statusTimer.Interval = TimeSpan.FromSeconds(6);
        _statusTimer.IsRepeating = false;

        ViewModel = new MainViewModel(App.Services.PinManager, App.Services.CollectionManager, App.Services.ProcessLauncher);
        // Mesaj da temizlenir; yoksa aynı mesaj ikinci kez geldiğinde değişiklik sayılmaz ve görünmez.
        _statusTimer.Tick += (_, _) => ViewModel.StatusMessage = string.Empty;
        StatusInfoBar.Closed += (_, args) =>
        {
            if (args.Reason == InfoBarCloseReason.CloseButton)
            {
                ViewModel.StatusMessage = string.Empty;
            }
        };
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.Pins.CollectionChanged += (_, _) => UpdateEmptyState();
        ViewModel.Collections.CollectionChanged += (_, _) => UpdateSelectionBar();
        Loaded += OnLoaded;
        RootGrid.ActualThemeChanged += (_, _) => UpdateThemeToggleGlyph();
    }

    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer _statusTimer;

    private bool _isDialogOpen;

    /// <summary>
    /// WinUI aynı anda tek ContentDialog'a izin verir, ikincisi hata fırlatır. Bir pencere
    /// açıkken gelen istek (ör. Ctrl + N) yok sayılır.
    /// </summary>
    private async Task<ContentDialogResult> ShowDialogAsync(ContentDialog dialog)
    {
        if (_isDialogOpen)
        {
            return ContentDialogResult.None;
        }

        _isDialogOpen = true;
        try
        {
            return await dialog.ShowAsync();
        }
        finally
        {
            _isDialogOpen = false;
        }
    }

    private bool _suppressStartupSearchFlyout;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadCommand.ExecuteAsync(null);
        UpdateEmptyState();
        UpdateSortButton();
        _suppressStartupSearchFlyout = true;
        SearchBox.Focus(FocusState.Programmatic);
        UpdateThemeToggleGlyph();

        if (!AppSettings.Current.IsOnboardingCompleted)
        {
            AppSettings.Current.IsOnboardingCompleted = true;
            AppSettings.Current.Save();
            ShowTour();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.RequestedTheme))
        {
            (App.Window as MainWindow)?.ApplyTheme(ViewModel.RequestedTheme);
        }
        else if (e.PropertyName == nameof(MainViewModel.StatusMessage))
        {
            UpdateStatusBar();
        }
    }

    private void UpdateEmptyState()
    {
        // Pin var ama filtre ya da arama sonuç vermediyse "ilk pini oluştur" önerilmez.
        EmptyStatePanel.Visibility = ViewModel.Pins.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyStateTitle.Text = Loc.T(ViewModel.HasAnyPins ? "MsgNoPinsFound" : "EmptyNoPins");
        EmptyStateHint.Visibility = ViewModel.HasAnyPins ? Visibility.Collapsed : Visibility.Visible;
        UpdatePinCount();
    }

    private void UpdatePinCount()
        => PinCountText.Text = string.Format(Loc.T("CountPins"), ViewModel.Pins.Count);

    private void UpdateStatusBar()
    {
        _statusTimer.Stop();

        var hasMessage = !string.IsNullOrEmpty(ViewModel.StatusMessage);
        StatusInfoBar.Message = ViewModel.StatusMessage;
        StatusInfoBar.IsOpen = hasMessage;

        if (hasMessage)
        {
            _statusTimer.Start();
        }
    }

    private void SortFlyout_Opened(object? sender, object e)
    {
        var mode = ViewModel.SortMode;
        SortDefaultRadio.IsChecked = mode == PinSortMode.Default;
        SortNameAscRadio.IsChecked = mode == PinSortMode.NameAsc;
        SortNameDescRadio.IsChecked = mode == PinSortMode.NameDesc;
        SortRecentRadio.IsChecked = mode == PinSortMode.Recent;
        SortTypeRadio.IsChecked = mode == PinSortMode.Type;
    }

    private void SortRadio_Click(object sender, RoutedEventArgs e)
    {
        var mode = sender switch
        {
            { } item when ReferenceEquals(item, SortDefaultRadio) => (PinSortMode?)PinSortMode.Default,
            { } item when ReferenceEquals(item, SortNameAscRadio) => (PinSortMode?)PinSortMode.NameAsc,
            { } item when ReferenceEquals(item, SortNameDescRadio) => (PinSortMode?)PinSortMode.NameDesc,
            { } item when ReferenceEquals(item, SortRecentRadio) => (PinSortMode?)PinSortMode.Recent,
            { } item when ReferenceEquals(item, SortTypeRadio) => (PinSortMode?)PinSortMode.Type,
            _ => null,
        };

        if (!mode.HasValue || mode.Value == ViewModel.SortMode)
        {
            return;
        }

        ViewModel.SortMode = mode.Value;
        UpdateSortButton();
    }

    private void UpdateSortButton()
        => SortButtonText.Text = MainViewModel.GetSortDisplayName(ViewModel.SortMode);

    private async void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = ViewModel.RequestedTheme,
        };

        var result = await ShowDialogAsync(dialog);

        if (dialog.ShowTourRequested)
        {
            ShowTour();
            return;
        }

        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        var settings = AppSettings.Current;
        var languageChanged = !string.Equals(settings.Language, dialog.SelectedLanguage, StringComparison.Ordinal);

        ViewModel.SetThemeCommand.Execute(dialog.SelectedTheme);
        settings.Theme = dialog.SelectedTheme;
        settings.Language = dialog.SelectedLanguage;
        settings.MinimizeToTray = dialog.MinimizeToTrayEnabled;
        settings.GlobalHotkeyEnabled = dialog.GlobalHotkeyEnabled;
        settings.HotkeyModifiers = dialog.HotkeyModifiers;
        settings.HotkeyKey = dialog.HotkeyKey;
        settings.AutoBackupFrequency = dialog.SelectedAutoBackup;
        settings.Save();
        StartupManager.SetEnabled(dialog.StartupEnabled);
        settings.RunAtStartup = StartupManager.IsEnabled();

        var hotkeyApplied = (App.Window as MainWindow)?.ApplyNativeSettings() ?? true;
        if (!hotkeyApplied)
        {
            settings.GlobalHotkeyEnabled = false;
            settings.Save();
            (App.Window as MainWindow)?.ApplyNativeSettings();
            await ShowErrorAsync(Loc.T("HotkeyMsgInUse"));
        }

        if (languageChanged)
        {
            var confirm = new ContentDialog
            {
                Title = Loc.T("RestartButton"),
                Content = Loc.T("RestartRequiredMessage"),
                PrimaryButtonText = Loc.T("RestartButton"),
                CloseButtonText = Loc.T("CancelButton"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = RootGrid.XamlRoot,
            };

            if (await ShowDialogAsync(confirm) == ContentDialogResult.Primary)
            {
                App.Restart();
            }
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.RefreshCommand.ExecuteAsync(null);
    }

    private void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        _ = ViewModel.RefreshCommand.ExecuteAsync(null);
    }

    private void CardSizeFlyout_Opened(object? sender, object e)
    {
        var size = AppSettings.Current.CardSize;
        CardSizeSmallRadio.IsChecked = size == "Small";
        CardSizeMediumRadio.IsChecked = size == "Medium";
        CardSizeLargeRadio.IsChecked = size == "Large";
    }

    private void CardSizeRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: string size } || size == AppSettings.Current.CardSize)
        {
            return;
        }

        AppSettings.Current.CardSize = size;
        AppSettings.Current.Save();
        ViewModel.RecreatePins();
    }

    private async void NewPinButton_Click(object sender, RoutedEventArgs e)
    {
        await OpenPinDialogAsync(null);
    }

    private async Task OpenPinDialogAsync(Pin? existing)
    {
        var dialog = new PinDialog(existing, ViewModel.Collections.Select(c => c.Item).ToList())
        {
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = ViewModel.RequestedTheme,
        };

        var result = await ShowDialogAsync(dialog);
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        try
        {
            await ViewModel.AddOrUpdatePinAsync(dialog.Result);
        }
        catch (DuplicatePinException)
        {
        }
    }

    private async void NewCollectionButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CollectionDialog { XamlRoot = RootGrid.XamlRoot, RequestedTheme = ViewModel.RequestedTheme };
        var result = await ShowDialogAsync(dialog);
        if (result == ContentDialogResult.Primary && dialog.ResultName is not null)
        {
            await ViewModel.AddCollectionAsync(dialog.ResultName, dialog.ResultColor);
        }
    }

    private async Task DeleteCollectionAsync(Collection collection)
    {
        if (collection is null)
        {
            return;
        }

        var confirm = new ContentDialog
        {
            Title = Loc.T("DeleteCollectionTitle"),
            Content = $"{string.Format(Loc.T("DeleteCollectionPrompt"), collection.Name)} {Loc.T("DeleteCollectionPinsKept")}",
            PrimaryButtonText = Loc.T("SilButton"),
            CloseButtonText = Loc.T("CancelButton"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = RootGrid.XamlRoot,
        };

        if (await ShowDialogAsync(confirm) == ContentDialogResult.Primary)
        {
            await ViewModel.DeleteCollectionAsync(collection);
        }
    }

    private async Task EditCollectionAsync(Collection collection)
    {
        if (collection is null)
        {
            return;
        }

        var dialog = new CollectionDialog(collection.Name, collection.Color)
        {
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = ViewModel.RequestedTheme,
        };

        var result = await ShowDialogAsync(dialog);
        if (result == ContentDialogResult.Primary && dialog.ResultName is not null)
        {
            await ViewModel.UpdateCollectionAsync(collection, dialog.ResultName, dialog.ResultColor);
        }
    }

    private void CollectionItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement element
            || element.DataContext is not CollectionItemViewModel wrapper)
        {
            return;
        }

        ViewModel.SelectedCollectionItem = wrapper;

        var menu = new MenuFlyout();

        var rename = new MenuFlyoutItem
        {
            Text = Loc.T("ContextRenameCollection"),
            Icon = new FontIcon { Glyph = "\uE70F" },
        };
        rename.Click += (_, _) =>
        {
            wrapper.BeginRename();
            FocusCollectionRenameBox(wrapper);
        };
        menu.Items.Add(rename);

        var pickColor = new MenuFlyoutSubItem
        {
            Text = Loc.T("ContextPickColor"),
            Icon = new FontIcon { Glyph = "\uE790" },
        };
        foreach (var hex in CollectionDialog.PresetColors)
        {
            var color = HexToBrushConverter.ParseHexColor(hex);
            var colorItem = new ToggleMenuFlyoutItem
            {
                Text = hex,
                IsChecked = string.Equals(wrapper.Color, hex, StringComparison.OrdinalIgnoreCase),
                Icon = new PathIcon
                {
                    Data = new RectangleGeometry { Rect = new Rect(0, 0, 12, 12) },
                    Width = 12,
                    Height = 12,
                    Foreground = new SolidColorBrush(color),
                },
            };
            colorItem.Click += async (_, _) =>
            {
                if (!string.Equals(wrapper.Color, hex, StringComparison.OrdinalIgnoreCase))
                {
                    await ViewModel.UpdateCollectionAsync(wrapper.Item, wrapper.Name, hex);
                }
            };
            pickColor.Items.Add(colorItem);
        }
        menu.Items.Add(pickColor);

        var edit = new MenuFlyoutItem
        {
            Text = Loc.T("DetailEdit"),
            Icon = new FontIcon { Glyph = "\uE713" },
        };
        edit.Click += (_, _) => _ = EditCollectionAsync(wrapper.Item);
        menu.Items.Add(edit);

        var delete = new MenuFlyoutItem
        {
            Text = Loc.T("DetailDelete"),
            Icon = new FontIcon { Glyph = "\uE74D" },
        };
        delete.Click += (_, _) => _ = DeleteCollectionAsync(wrapper.Item);
        menu.Items.Add(delete);

        menu.ShowAt(element, e.GetPosition(element));
    }

    private void FocusCollectionRenameBox(CollectionItemViewModel wrapper)
    {
        if (CollectionsList.ContainerFromItem(wrapper) is ListViewItem container)
        {
            FindDescendant<TextBox>(container)?.Focus(FocusState.Programmatic);
        }
    }

    private static T? FindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is T nested)
            {
                return nested;
            }
        }

        return null;
    }

    private async void CollectionRenameBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (sender is not TextBox box || box.DataContext is not CollectionItemViewModel wrapper)
        {
            return;
        }

        if (e.Key == VirtualKey.Enter)
        {
            await CommitCollectionRenameAsync(wrapper);
        }
        else if (e.Key == VirtualKey.Escape)
        {
            wrapper.EndRename();
        }
    }

    private async void CollectionRenameBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box
            && box.DataContext is CollectionItemViewModel wrapper
            && wrapper.IsRenaming)
        {
            await CommitCollectionRenameAsync(wrapper);
        }
    }

    private async Task CommitCollectionRenameAsync(CollectionItemViewModel wrapper)
    {
        var name = wrapper.RenameText.Trim();
        wrapper.EndRename();

        if (string.IsNullOrEmpty(name) || name == wrapper.Name)
        {
            return;
        }

        await ViewModel.UpdateCollectionAsync(wrapper.Item, name, wrapper.Item.Color);
    }

    private void CollectionChip_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is Collection collection)
        {
            ViewModel.SelectCollection(collection);
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (PinGrid.SelectedItems.Count > 1)
        {
            await DeleteSelectedPinsAsync();
            return;
        }

        if (ViewModel.SelectedPin is null)
        {
            return;
        }

        var confirm = new ContentDialog
        {
            Title = Loc.T("DeletePinTitle"),
            Content = string.Format(Loc.T("DeletePinPrompt"), ViewModel.SelectedPin.Title),
            PrimaryButtonText = Loc.T("SilButton"),
            CloseButtonText = Loc.T("CancelButton"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = RootGrid.XamlRoot,
        };

        if (await ShowDialogAsync(confirm) == ContentDialogResult.Primary)
        {
            await ViewModel.DeleteSelectedCommand.ExecuteAsync(null);
        }
    }

    private void PinGrid_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not PinItemViewModel item)
        {
            return;
        }

        if (!IsMultiSelectModifierPressed())
        {
            ViewModel.SelectedPin = item;
        }
    }

    private static bool IsMultiSelectModifierPressed()
    {
        var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control);
        var shift = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift);
        return ctrl.HasFlag(CoreVirtualKeyStates.Down)
            || shift.HasFlag(CoreVirtualKeyStates.Down);
    }

    private void FiltersList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not SidebarFilterItemViewModel item)
        {
            return;
        }

        // Listedeki seçim de kalkmalı; yoksa aynı koleksiyona yeniden tıklamak seçim değişikliği sayılmaz.
        ViewModel.SelectedCollectionItem = null;
        ViewModel.SelectedFilterItem = item;
    }

    private void PinGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSelectionBar();
    }

    private void UpdateSelectionBar()
    {
        var count = PinGrid.SelectedItems.Count;
        if (count > 1)
        {
            SelectionCountText.Text = string.Format(Loc.T("SelBarCount"), count);
            SelectionAddButton.IsEnabled = ViewModel.Collections.Count > 0;
            SelectionBar.Visibility = Visibility.Visible;
        }
        else
        {
            SelectionBar.Visibility = Visibility.Collapsed;
        }
    }

    private void SelectionClearButton_Click(object sender, RoutedEventArgs e)
    {
        PinGrid.SelectedItem = null;
    }

    private async void SelectionDeleteButton_Click(object sender, RoutedEventArgs e)
        => await DeleteSelectedPinsAsync();

    private async void SelectionAddButton_Click(object sender, RoutedEventArgs e)
    {
        var ids = PinGrid.SelectedItems.OfType<PinItemViewModel>().Select(p => p.Id).ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var flyout = new MenuFlyout();
        foreach (var collection in ViewModel.Collections)
        {
            var item = new MenuFlyoutItem { Text = collection.Name };
            var collectionId = collection.Id;
            item.Click += async (_, _) => await ViewModel.AddSelectedToCollectionAsync(ids, collectionId);
            flyout.Items.Add(item);
        }

        if (flyout.Items.Count == 0)
        {
            return;
        }

        if (sender is FrameworkElement element)
        {
            flyout.ShowAt(element);
        }
    }

    private void BuildMultiSelectMenu(MenuFlyout menu)
    {
        var count = PinGrid.SelectedItems.Count;

        var targets = PinGrid.SelectedItems.OfType<PinItemViewModel>().ToList();
        menu.Items.Add(BuildAddToCollectionSubmenu(targets));

        var delete = new MenuFlyoutItem
        {
            Text = $"{Loc.T("DetailDelete")} ({count})",
            Icon = new FontIcon { Glyph = "\uE74D" },
        };
        delete.Click += async (_, _) => await DeleteSelectedPinsAsync();
        menu.Items.Add(delete);
    }

    private async Task DeleteSelectedPinsAsync()
    {
        var count = PinGrid.SelectedItems.Count;
        if (count == 0)
        {
            return;
        }

        var confirm = new ContentDialog
        {
            Title = Loc.T("DeletePinTitle"),
            Content = string.Format(Loc.T("DeleteSelectedPrompt"), count),
            PrimaryButtonText = Loc.T("SilButton"),
            CloseButtonText = Loc.T("CancelButton"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = RootGrid.XamlRoot,
        };

        if (await ShowDialogAsync(confirm) != ContentDialogResult.Primary)
        {
            return;
        }

        var ids = PinGrid.SelectedItems.OfType<PinItemViewModel>().Select(p => p.Id).ToList();
        await ViewModel.DeleteSelectedAsync(ids);
    }

    private void PinCard_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement element
            || element.DataContext is not PinItemViewModel item)
        {
            return;
        }

        if (PinGrid.SelectedItems.Count <= 1)
        {
            ViewModel.SelectedPin = item;
        }

        var menu = new MenuFlyout();

        if (PinGrid.SelectedItems.Count > 1)
        {
            BuildMultiSelectMenu(menu);
            menu.ShowAt(element, e.GetPosition(element));
            return;
        }

        var open = new MenuFlyoutItem { Text = Loc.T("DetailOpen"), Icon = new FontIcon { Glyph = "\uE768" } };
        open.Click += (_, _) => _ = ViewModel.LaunchCommand.ExecuteAsync(null);
        menu.Items.Add(open);

        if (item.Type is PinType.Application)
        {
            var admin = new MenuFlyoutItem { Text = Loc.T("DetailRunAsAdmin"), Icon = new FontIcon { Glyph = "\uE882" } };
            admin.Click += (_, _) => ViewModel.LaunchAsAdminCommand.Execute(null);
            menu.Items.Add(admin);
        }

        if (PinTarget.GetLocation(item.Pin) is not null)
        {
            var location = new MenuFlyoutItem { Text = Loc.T("DetailOpenLocation"), Icon = new FontIcon { Glyph = "\uE81D" } };
            location.Click += (_, _) => ViewModel.OpenLocationCommand.Execute(null);
            menu.Items.Add(location);
        }

        var favorite = new MenuFlyoutItem
        {
            Text = item.IsFavorite ? Loc.T("ContextRemoveFavorite") : Loc.T("ContextAddFavorite"),
            Icon = new FontIcon { Glyph = item.IsFavorite ? "\uE735" : "\uE734" },
        };
        favorite.Click += (_, _) => item.ToggleFavoriteCommand.Execute(null);
        menu.Items.Add(favorite);

        menu.Items.Add(BuildAddToCollectionSubmenu(new[] { item }));

        var edit = new MenuFlyoutItem { Text = Loc.T("DetailEdit"), Icon = new FontIcon { Glyph = "\uE70F" } };
        edit.Click += (_, _) => _ = OpenPinDialogAsync(item.Pin);
        menu.Items.Add(edit);

        var delete = new MenuFlyoutItem { Text = Loc.T("DetailDelete"), Icon = new FontIcon { Glyph = "\uE74D" } };
        delete.Click += (_, _) => DeleteButton_Click(this, new RoutedEventArgs());
        menu.Items.Add(delete);

        menu.ShowAt(element, e.GetPosition(element));
    }

    private MenuFlyoutSubItem BuildAddToCollectionSubmenu(IReadOnlyList<PinItemViewModel> targets)
    {
        var submenu = new MenuFlyoutSubItem
        {
            Text = Loc.T("ContextAddToCollection"),
            Icon = new FontIcon { Glyph = "\uE8B7" },
        };

        var newCollection = new MenuFlyoutItem
        {
            Text = Loc.T("ContextNewCollection"),
            Icon = new FontIcon { Glyph = "\uE710" },
        };
        newCollection.Click += async (_, _) => await CreateCollectionAndAddPinsAsync(targets);
        submenu.Items.Add(newCollection);

        foreach (var collection in ViewModel.Collections)
        {
            var allMembers = targets.All(t => t.Pin.CollectionIds.Contains(collection.Id));
            var collectionItem = new MenuFlyoutItem
            {
                Text = collection.Name,
                Icon = allMembers ? new FontIcon { Glyph = "\uE73E" } : null,
            };
            collectionItem.Click += async (_, _) =>
            {
                var ids = targets.Select(t => t.Id).ToList();
                if (allMembers)
                {
                    await ViewModel.RemoveSelectedFromCollectionAsync(ids, collection.Id);
                }
                else
                {
                    await ViewModel.AddSelectedToCollectionAsync(ids, collection.Id);
                }
            };
            submenu.Items.Add(collectionItem);
        }

        return submenu;
    }

    private async Task CreateCollectionAndAddPinsAsync(IReadOnlyList<PinItemViewModel> targets)
    {
        var dialog = new CollectionDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = ViewModel.RequestedTheme,
        };

        var result = await ShowDialogAsync(dialog);
        if (result != ContentDialogResult.Primary || dialog.ResultName is null)
        {
            return;
        }

        var collection = await ViewModel.AddCollectionAsync(dialog.ResultName, dialog.ResultColor);
        if (collection is null)
        {
            return;
        }

        await ViewModel.AddSelectedToCollectionAsync(targets.Select(t => t.Id).ToList(), collection.Id);
    }

    private void PinGrid_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is PinItemViewModel item)
        {
            ViewModel.SelectedPin = item;
            ViewModel.LaunchCommand.Execute(null);
        }
    }

    private void PinGrid_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        // Yalnız kartın kendisi odaktayken; kart içindeki favori düğmesinin Enter'ı ona kalır.
        if (e.Key == VirtualKey.Enter
            && !IsMultiSelectModifierPressed()
            && e.OriginalSource is GridViewItem { Content: PinItemViewModel item })
        {
            e.Handled = true;
            ViewModel.SelectedPin = item;
            ViewModel.LaunchCommand.Execute(null);
        }
    }

    private bool _isCollectionsExpanded = true;

    private void CollectionsToggleButton_Click(object sender, RoutedEventArgs e)
    {
        _isCollectionsExpanded = !_isCollectionsExpanded;
        CollectionsList.Visibility = _isCollectionsExpanded ? Visibility.Visible : Visibility.Collapsed;
        CollectionsRow.Height = _isCollectionsExpanded
            ? new GridLength(1, GridUnitType.Star)
            : GridLength.Auto;
        CollectionsChevron.Glyph = _isCollectionsExpanded ? "\uE70D" : "\uE76C";
    }

    private void ShowTourMenuItem_Click(object sender, RoutedEventArgs e)
        => ShowTour();

    private async Task ShowErrorAsync(string message)
    {
        var dialog = new ContentDialog
        {
            Title = Loc.T("ErrorTitle"),
            Content = message,
            CloseButtonText = Loc.T("CloseButton"),
            XamlRoot = RootGrid.XamlRoot,
        };
        await ShowDialogAsync(dialog);
    }

    private void SearchAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        SearchBox.Focus(FocusState.Programmatic);
        SearchBox.SelectAll();
        args.Handled = true;
    }

    private void ClearSearch_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.SearchQuery = string.Empty;
        args.Handled = true;
    }

    private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (_suppressStartupSearchFlyout)
        {
            _suppressStartupSearchFlyout = false;
            return;
        }

        if (!string.IsNullOrEmpty(ViewModel.SearchQuery))
        {
            return;
        }

        if (_searchHistoryFlyoutOpen)
        {
            return;
        }

        var history = AppSettings.Current.SearchHistory;
        if (history.Count == 0)
        {
            return;
        }

        var panel = new StackPanel { Spacing = 2, MinWidth = 320 };
        var header = new TextBlock
        {
            Text = Loc.T("SearchHistoryLabel"),
            FontSize = 12,
            Opacity = 0.6,
            Margin = new Thickness(4, 2, 4, 4),
        };
        panel.Children.Add(header);

        foreach (var query in history)
        {
            var item = new Button
            {
                Content = query,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
            };
            item.Click += (_, _) =>
            {
                ViewModel.SearchQuery = query;
                SearchBox.Text = query;
                FlyoutBase.GetAttachedFlyout(SearchBox)?.Hide();
            };
            panel.Children.Add(item);
        }

        var clear = new Button
        {
            Content = Loc.T("SearchHistoryClear"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0),
        };
        clear.Click += (_, _) =>
        {
            AppSettings.Current.SearchHistory.Clear();
            AppSettings.Current.Save();
            FlyoutBase.GetAttachedFlyout(SearchBox)?.Hide();
        };
        panel.Children.Add(clear);

        var flyout = new Flyout { Content = panel };
        FlyoutBase.SetAttachedFlyout(SearchBox, flyout);
        _searchHistoryFlyoutOpen = true;
        flyout.Closed += (_, _) => _searchHistoryFlyoutOpen = false;
        FlyoutBase.ShowAttachedFlyout(SearchBox);

        // Flyout odaklandığında yazılan tuş vuruşları TextBox'a değil flyout'a gidebilir;
        // odağı hemen kutuya geri vererek arama yazımının engellenmemesini sağla.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (SearchBox.FocusState == FocusState.Unfocused)
            {
                SearchBox.Focus(FocusState.Programmatic);
            }
        });
    }

    private bool _searchHistoryFlyoutOpen;

    private void EscapeAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (TourOverlay.Visibility == Visibility.Visible)
        {
            CloseTour();
            args.Handled = true;
        }
        else if (PinGrid.SelectedItems.Count > 1)
        {
            PinGrid.SelectedItem = null;
            args.Handled = true;
        }
    }

    private void NewPinAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        _ = OpenPinDialogAsync(null);
        args.Handled = true;
    }

    private void EditAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (ViewModel.SelectedPin is not null)
        {
            _ = OpenPinDialogAsync(ViewModel.SelectedPin.Pin);
        }

        args.Handled = true;
    }

    private void DeleteAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (ViewModel.SelectedPin is not null)
        {
            DeleteButton_Click(this, new RoutedEventArgs());
        }

        args.Handled = true;
    }

    private void ExportAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ExportMenuItem_Click(this, new RoutedEventArgs());
        args.Handled = true;
    }

    private void ImportAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ImportMenuItem_Click(this, new RoutedEventArgs());
        args.Handled = true;
    }

    private void UpdateThemeToggleGlyph()
    {
        ThemeToggleIcon.Glyph = RootGrid.ActualTheme == ElementTheme.Dark ? "\uE708" : "\uE706";
    }

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        var next = RootGrid.ActualTheme == ElementTheme.Dark ? "Light" : "Dark";

        AppSettings.Current.Theme = next;
        AppSettings.Current.Save();
        ViewModel.SetThemeCommand.Execute(next);
    }
}
