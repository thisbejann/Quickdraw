using System.Windows;
using System.Windows.Media;
using Quickdraw.Core;

namespace Quickdraw.App;

/// <summary>
/// The plates: the only parts of the dimmed Backdrop left when the screen isn't darkened, one behind the Wheel and one
/// behind the Strip. The blades are see-through and the text is white, so neither can be read straight on a light Window.
/// </summary>
sealed partial class WheelView
{
    const double WheelPlateRadius = BladeShape.OuterRadius + 12;
    const double StripPlatePadding = 12;
    const double StripPlateCorner = 14;

    readonly RectangleGeometry _stripPlate = new(Rect.Empty, StripPlateCorner, StripPlateCorner);
    readonly GeometryGroup _plates = new()
    {
        Children = { new EllipseGeometry(new System.Windows.Point(Center, Center), WheelPlateRadius, WheelPlateRadius) },
    };

    /// <summary>Puts the plates, drawn in Wheel coordinates, where the layout put the Wheel on this monitor.</summary>
    void AlignPlates()
    {
        if (DimmedBackdrop.Clip is null)
            return;

        // Only on a change, because changing the clip asks for another layout.
        if (Wheel.TransformToVisual(DimmedBackdrop) is MatrixTransform toBackdrop && toBackdrop.Matrix != _plates.Transform.Value)
            _plates.Transform = toBackdrop;
    }

    void FitStripPlate()
    {
        if (_cards.Count == 0)
        {
            _stripPlate.Rect = Rect.Empty;
            return;
        }

        var cards = Rect.Union(_cards[0].Picture, _cards[_cards.Count - 1].Picture);
        var captionsBottom = cards.Bottom + RingGap + 2 + CaptionHeight * 2;
        _stripPlate.Rect = new Rect(
            new System.Windows.Point(cards.Left - StripPlatePadding, StripTop - StripPlatePadding / 2),
            new System.Windows.Point(cards.Right + StripPlatePadding, captionsBottom + StripPlatePadding / 2));
    }
}
