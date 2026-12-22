using System.Windows.Media;
using System.Windows.Shapes;
using Quickdraw.Core;
using Size = System.Windows.Size;

namespace Quickdraw.App;

/// <summary>The ring: one curved blade per Slot, around the open Hub.</summary>
sealed partial class WheelView
{
    const double BladeSideRadius = 195;

    /// <summary>How far each side of a blade turns, in opposite directions at its inner and outer end.</summary>
    const double BladeTwist = 9.74;

    /// <summary>Turns the blade so the icon sits in its middle while keeping the Slot's true compass angle.</summary>
    const double BladeTurn = 1.70;

    const double InnerHalfAngle = SlotAngle / 2 - 2.58;
    const double OuterHalfAngle = SlotAngle / 2 - 1.375;

    /// <summary>A Slot's blade in both looks, one over the other. They share one outline, so a selected blade never reaches a neighbour.</summary>
    sealed class Blade
    {
        public Blade(double slotAngle)
        {
            var outline = BladeOutline(slotAngle);
            Resting = new Path { Data = outline };
            Selected = new Path { Data = outline, Fill = SelectedBlade, Stroke = SelectionEdge, StrokeThickness = 2 };
        }

        public Path Resting { get; }

        public Path Selected { get; }

        public ScaleTransform IconScale { get; } = new();

        public Fade Fade { get; set; }

        public void Draw(TimeSpan now)
        {
            var selected = Fade.At(now);
            Resting.Opacity = 1 - selected;
            Selected.Opacity = selected;
            IconScale.ScaleX = IconScale.ScaleY = 1 + (SelectedIconScale - 1) * selected;
        }
    }

    static Geometry BladeOutline(double slotAngle)
    {
        var middle = slotAngle + BladeTurn;
        var side = new Size(BladeSideRadius, BladeSideRadius);
        var start = At(InnerRadius, middle - InnerHalfAngle - BladeTwist);
        var figure = new PathFigure { StartPoint = start, IsClosed = true };
        void ArcTo(double radius, double degrees, Size size, SweepDirection direction) =>
            figure.Segments.Add(new ArcSegment(At(radius, degrees), size, 0, false, direction, true));

        ArcTo(OuterRadius, middle - OuterHalfAngle + BladeTwist, side, SweepDirection.Clockwise);
        ArcTo(OuterRadius, middle + OuterHalfAngle + BladeTwist, new Size(OuterRadius, OuterRadius), SweepDirection.Clockwise);
        ArcTo(InnerRadius, middle + InnerHalfAngle - BladeTwist, side, SweepDirection.Counterclockwise);
        ArcTo(InnerRadius, middle - InnerHalfAngle - BladeTwist, new Size(InnerRadius, InnerRadius), SweepDirection.Counterclockwise);
        return Frozen(new PathGeometry([figure]));
    }
}
