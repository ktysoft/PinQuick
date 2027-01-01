using Windows.Foundation;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using PinQuick.App.Services;

namespace PinQuick.App;

/// <content>
/// İlk açılış turu.
/// </content>
public sealed partial class MainPage
{
    private int _tourIndex = -1;
    private FrameworkElement? _tourTarget;
    private (FrameworkElement Target, string TitleKey, string SubtitleKey)[] _tourSteps = null!;

    private void EnsureTourSteps()
    {
        if (_tourSteps is not null)
        {
            return;
        }

        _tourSteps =
        [
            (SearchBox, "TourStep1Title", "TourStep1Subtitle"),
            (NewPinButton, "TourStep2Title", "TourStep2Subtitle"),
            (FiltersList, "TourStep3Title", "TourStep3Subtitle"),
            (CollectionsList, "TourStep4Title", "TourStep4Subtitle"),
            (PinGrid, "TourStep5Title", "TourStep5Subtitle"),
            (SettingsButton, "TourStep6Title", "TourStep6Subtitle"),
            (MenuButton, "TourStep7Title", "TourStep7Subtitle"),
        ];
    }

    private void ShowTour()
    {
        EnsureTourSteps();

        if (TourOverlay.Visibility == Visibility.Visible)
        {
            return;
        }

        _tourIndex = 0;
        TourOverlay.Visibility = Visibility.Visible;
        ShowTourStep();
    }

    private void ShowTourStep()
    {
        var (target, titleKey, subtitleKey) = _tourSteps[_tourIndex];

        if (ReferenceEquals(target, CollectionsList) && CollectionsList.Visibility != Visibility.Visible)
        {
            _isCollectionsExpanded = true;
            CollectionsList.Visibility = Visibility.Visible;
            CollectionsRow.Height = new GridLength(1, GridUnitType.Star);
            CollectionsChevron.Glyph = "\uE70D";
        }

        TourStepTitle.Text = Loc.T(titleKey);
        TourStepSubtitle.Text = Loc.T(subtitleKey);
        TourStepNumber.Text = string.Format(Loc.T("TourProgress"), _tourIndex + 1, _tourSteps.Length);
        TourNextButton.Content = _tourIndex == _tourSteps.Length - 1
            ? Loc.T("TourFinish")
            : Loc.T("TourNext");

        _tourTarget = target;
        PositionTourHighlight();
    }

    private void PositionTourHighlight()
    {
        if (_tourTarget is null || TourOverlay.Visibility != Visibility.Visible)
        {
            return;
        }

        const double padding = 8;

        _tourTarget.UpdateLayout();
        TourOverlay.UpdateLayout();

        var topLeft = _tourTarget.TransformToVisual(TourOverlay).TransformPoint(new Point(0, 0));
        TourHighlight.Width = Math.Max(_tourTarget.ActualWidth, 1) + padding * 2;
        TourHighlight.Height = Math.Max(_tourTarget.ActualHeight, 1) + padding * 2;
        TourHighlight.RenderTransform = new TranslateTransform
        {
            X = topLeft.X - padding,
            Y = topLeft.Y - padding,
        };
    }

    private void TourOverlay_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (TourOverlay.Visibility == Visibility.Visible)
        {
            PositionTourHighlight();
        }
    }

    private void TourNextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_tourIndex + 1 < _tourSteps.Length)
        {
            _tourIndex++;
            ShowTourStep();
        }
        else
        {
            CloseTour();
        }
    }

    private void TourSkipButton_Click(object sender, RoutedEventArgs e)
        => CloseTour();

    private void CloseTour()
    {
        _tourIndex = -1;
        _tourTarget = null;
        TourOverlay.Visibility = Visibility.Collapsed;
    }
}
