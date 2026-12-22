using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Quickdraw.Core;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using FontFamily = System.Windows.Media.FontFamily;

namespace Quickdraw.App;

/// <summary>The Hub's text: the App's name on the exact center of the Wheel, and one line under it.</summary>
sealed partial class WheelView
{
    const double HubTextWidth = 204;
    const double NameSize = 26.7;
    const double NameLineHeight = 27.8;

    /// <summary>Archivo's capitals, as a share of the font size, as tools/make-fonts.py prints it. Half of it below the center puts them on the center.</summary>
    const double NameCapHeight = .686;

    const double HubLineSize = 17;

    /// <summary>From the baseline of the name's last line to the baseline of the line under it.</summary>
    const double HubLineDrop = 33;

    /// <summary>The fonts packed in the .exe, made by tools/make-fonts.py. Characters they lack come from Segoe UI, then from what Windows falls back to.</summary>
    static readonly FontFamily NameFont = PackedFont("Quickdraw Name");
    static readonly FontFamily TextFont = PackedFont("Quickdraw Text");
    static readonly FontWeight NameWeight = FontWeights.ExtraBold;
    static readonly Typeface NameTypeface = new(NameFont, FontStyles.Normal, NameWeight, FontStretches.Normal);

    readonly TextBlock _name = HubText(NameFont, NameSize, NameWeight, Brushes.White);
    readonly TextBlock _nameSecond = HubText(NameFont, NameSize, NameWeight, Brushes.White);
    readonly TextBlock _hubLine = HubText(TextFont, HubLineSize, FontWeights.Medium, Muted);

    // The name the two lines above were last split from.
    string? _splitName;
    IReadOnlyList<string> _nameLines = [];

    void ShowHubText(WheelState state)
    {
        if (_splitName != state.HubName)
        {
            _splitName = state.HubName;
            _nameLines = NameLines.Split(_splitName, FitsHub);
        }

        // One line or two, the name's capitals are centered on the Hub as a block. The line below doesn't move it.
        var firstBaseline = Center + NameSize * NameCapHeight / 2 - (_nameLines.Count - 1) * NameLineHeight / 2;
        var lastBaseline = firstBaseline + (_nameLines.Count - 1) * NameLineHeight;
        PlaceOnBaseline(_name, _nameLines[0], firstBaseline);
        PlaceOnBaseline(_nameSecond, _nameLines.Count > 1 ? _nameLines[1] : "", lastBaseline);
        PlaceOnBaseline(_hubLine, state.HubLine, lastBaseline + HubLineDrop);
    }

    bool FitsHub(string line) =>
        new FormattedText(
            line, CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, NameTypeface, NameSize,
            Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip).WidthIncludingTrailingWhitespace <= HubTextWidth;

    /// <summary>Puts the text's baseline at <paramref name="baseline"/>, wherever a fallback font would put it in the box.</summary>
    static void PlaceOnBaseline(TextBlock block, string text, double baseline)
    {
        block.Text = text;
        block.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetTop(block, baseline - block.BaselineOffset);
    }

    static TextBlock HubText(FontFamily font, double size, FontWeight weight, Brush foreground)
    {
        var text = new TextBlock
        {
            Width = HubTextWidth,
            FontFamily = font,
            FontSize = size,
            FontWeight = weight,
            Foreground = foreground,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Canvas.SetLeft(text, Center - HubTextWidth / 2);
        return text;
    }

    static FontFamily PackedFont(string family) => new(new Uri("pack://application:,,,/"), $"./Fonts/#{family}, Segoe UI");
}
