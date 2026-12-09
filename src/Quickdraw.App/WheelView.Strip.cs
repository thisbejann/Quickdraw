using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Quickdraw.Core;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace Quickdraw.App;

/// <summary>The Strip: one card per Window of the selected App, under the Wheel.</summary>
sealed partial class WheelView
{
    const double StripTop = 566;
    const double CardWidth = 108;
    const double CardGap = 8;
    const double PictureHeight = 68;
    const double RingGap = 4;
    const double CountsHeight = 20;
    const double CaptionHeight = 16;
    const double StripIconSize = 40;

    static readonly Brush StripPicture = Solid(0xE6, 0x1A, 0x1D, 0x24);
    static readonly Brush StripRing = Solid(0xF2, 0x6A, 0xA5, 0xFF);

    readonly Canvas _stripLayer = new();
    string? _renderedStrip;

    // The App icon every card binds to, kept while the same App stays selected so moving the highlight doesn't look it up again.
    Image? _stripIcon;
    string? _stripIconApp;

    /// <summary>
    /// Where the picture of the card at <paramref name="position"/> of <paramref name="count"/> goes, in Wheel coordinates.
    /// The ring, caption and counts all sit outside this rectangle, since DWM draws a live thumbnail over it.
    /// </summary>
    static Rect PictureRect(int count, int position)
    {
        var rowWidth = count * CardWidth + (count - 1) * CardGap;
        var left = Center - rowWidth / 2 + position * (CardWidth + CardGap);
        return new Rect(left, StripTop + CountsHeight + RingGap + 2, CardWidth, PictureHeight);
    }

    void RenderStrip(WheelState state)
    {
        var strip = state.Strip;
        var key = strip is null
            ? null
            : string.Join(",", strip.Items.Select(i => $"{i.Window.Handle.Value}{(i.IsHighlighted ? "*" : "")}{i.IsPlaceholder}{i.Window.Title}"))
                + $"|{strip.HiddenBefore}|{strip.HiddenAfter}|{state.SelectedSlot?.AppId}";
        if (key == _renderedStrip)
            return;

        _renderedStrip = key;
        _stripLayer.Children.Clear();
        if (strip is null || state.SelectedSlot is not { } slot)
            return;

        if (strip.HiddenBefore > 0)
            AddCount($"‹ +{strip.HiddenBefore}", PictureRect(strip.Items.Count, 0).Left, TextAlignment.Left);
        if (strip.HiddenAfter > 0)
            AddCount($"+{strip.HiddenAfter} ›", PictureRect(strip.Items.Count, strip.Items.Count - 1).Left, TextAlignment.Right);

        // Every card shows the same App's icon, so look it up once per App (a hung Window can take 100 ms to answer).
        if (_stripIcon is null || _stripIconApp != slot.AppId)
        {
            _stripIcon = new Image();
            _stripIconApp = slot.AppId;
            AppIcons.Show(slot, _stripIcon);
        }

        for (var i = 0; i < strip.Items.Count; i++)
            AddCard(_stripIcon, strip.Items[i], PictureRect(strip.Items.Count, i));
    }

    void AddCount(string text, double left, TextAlignment alignment)
    {
        var label = new TextBlock
        {
            Text = text,
            Width = CardWidth,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = Muted,
            TextAlignment = alignment,
        };
        Canvas.SetLeft(label, left);
        Canvas.SetTop(label, StripTop);
        _stripLayer.Children.Add(label);
    }

    void AddCard(Image appIcon, StripItem item, Rect picture)
    {
        var picturePlate = new Rectangle
        {
            Width = picture.Width,
            Height = picture.Height,
            RadiusX = 6,
            RadiusY = 6,
            Fill = StripPicture,
            Opacity = item.IsPlaceholder ? .7 : 1,
        };
        Place(picturePlate, picture.Left, picture.Top);

        var icon = new Image { Width = StripIconSize, Height = StripIconSize, Opacity = item.IsPlaceholder ? .7 : 1 };
        icon.SetBinding(Image.SourceProperty, new Binding(nameof(Image.Source)) { Source = appIcon });
        Place(icon, picture.Left + (picture.Width - StripIconSize) / 2, picture.Top + (picture.Height - StripIconSize) / 2);

        if (item.IsHighlighted)
        {
            var ring = new Rectangle
            {
                Width = picture.Width + RingGap * 2,
                Height = picture.Height + RingGap * 2,
                RadiusX = 9,
                RadiusY = 9,
                Stroke = StripRing,
                StrokeThickness = 2,
            };
            Place(ring, picture.Left - RingGap, picture.Top - RingGap);
        }

        var below = picture.Bottom + RingGap + 2;
        AddCaption(item.Window.Title, picture.Left, below, item.IsHighlighted ? Brushes.White : Muted, FontWeights.SemiBold);
        if (item.IsPlaceholder)
            AddCaption("minimized", picture.Left, below + CaptionHeight, Faint, FontWeights.Normal);
    }

    void AddCaption(string text, double left, double top, Brush foreground, FontWeight weight)
    {
        var caption = new TextBlock
        {
            Text = text,
            Width = CardWidth,
            Height = CaptionHeight,
            FontSize = 10.5,
            FontWeight = weight,
            Foreground = foreground,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Place(caption, left, top);
    }

    void Place(UIElement element, double left, double top)
    {
        Canvas.SetLeft(element, left);
        Canvas.SetTop(element, top);
        _stripLayer.Children.Add(element);
    }
}
