using System.Windows.Media;
using System.Windows.Shapes;
using Quickdraw.Core;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace Quickdraw.App;

/// <summary>The ring: one curved blade per Slot, around the open Hub.</summary>
sealed partial class WheelView
{
    /// <summary>A Slot's blade in both looks, one over the other. They share one outline, so a selected blade never reaches a neighbour.</summary>
    sealed class Blade
    {
        public Blade(double slotAngle)
        {
            var turn = Frozen(new RotateTransform(slotAngle, Center, Center));
            Resting = new Path { RenderTransform = turn };
            Selected = new Path { RenderTransform = turn, Fill = NearBlack, Stroke = SelectionEdge, StrokeThickness = 2 };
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

    /// <summary>Gives every blade one outline, the first Slot's, which each blade turns to its own place. Does nothing once the shape stops changing.</summary>
    void ShapeBlades(BladeShape shape)
    {
        if (shape == _drawnShape)
            return;

        _drawnShape = shape;
        var outline = BladeOutline(shape);
        foreach (var blade in _blades)
            blade.Resting.Data = blade.Selected.Data = outline;
    }

    /// <summary>The whole ring at rest as one shape, for Quickdraw's mark.</summary>
    internal static Geometry RingOutline()
    {
        var ring = new GeometryGroup();
        for (var slot = 0; slot < WheelSession.SlotCount; slot++)
        {
            var blade = BladeOutline(BladeShape.Resting).Clone();
            blade.Transform = new RotateTransform(slot * BladeShape.SlotAngle, Center, Center);
            ring.Children.Add(blade);
        }

        return Frozen(ring);
    }

    static Geometry BladeOutline(BladeShape shape)
    {
        static Point Corner(Polar corner) => At(corner.Radius, corner.Degrees);

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            void ArcTo(Polar corner, double radius, SweepDirection direction) =>
                context.ArcTo(Corner(corner), new Size(radius, radius), 0, false, direction, true, false);

            context.BeginFigure(Corner(shape.InnerStart), isFilled: true, isClosed: true);
            ArcTo(shape.OuterStart, BladeShape.SideRadius, SweepDirection.Clockwise);
            ArcTo(shape.OuterEnd, BladeShape.OuterRadius, SweepDirection.Clockwise);
            ArcTo(shape.InnerEnd, BladeShape.SideRadius, SweepDirection.Counterclockwise);
            ArcTo(shape.InnerStart, shape.InnerRadius, SweepDirection.Counterclockwise);
        }

        return Frozen(geometry);
    }
}
