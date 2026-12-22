using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AudioGateway;

/// <summary>Icon of a device type, in the colour of the surrounding text.</summary>
public sealed class DeviceIcon : Grid
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(DeviceKind), typeof(DeviceIcon),
        new PropertyMetadata(DeviceKind.Speaker, (d, _) => ((DeviceIcon)d).Draw()));

    // The icon font has no desk microphone.
    private static readonly Geometry DeskMicrophone = Geometry.Parse(
        "M10.29,1.97 A3,3 0 0 1 14.53,6.21 L11.71,9.03 A3,3 0 0 1 7.47,4.79 Z M7.47,9.03 L5.5,11 V16.5 M2,16.5 H9");

    private readonly TextBlock glyph = new() { FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 18 };
    private readonly Path shape = new()
    {
        Width = 18, Height = 18, StrokeThickness = 1.3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
    };

    public DeviceIcon()
    {
        Width = Height = 18;
        shape.SetBinding(Shape.StrokeProperty, new Binding { Source = this, Path = new PropertyPath(TextElement.ForegroundProperty) });
        Children.Add(glyph);
        Children.Add(shape);
        Draw();
    }

    public DeviceKind Kind
    {
        get => (DeviceKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private void Draw()
    {
        shape.Data = Kind == DeviceKind.DeskMicrophone ? DeskMicrophone : null;
        glyph.Text = Kind switch
        {
            DeviceKind.Speaker => "\uE7F5",
            DeviceKind.Volume => "\uE767",
            DeviceKind.Headphones => "\uE7F6",
            DeviceKind.Headset => "\uE95B",
            DeviceKind.Microphone => "\uE720",
            DeviceKind.Laptop => "\uE7F8",
            DeviceKind.Display => "\uE7F4",
            DeviceKind.Webcam => "\uE714",
            DeviceKind.Phone => "\uE8EA",
            DeviceKind.Bluetooth => "\uE702",
            DeviceKind.Game => "\uE7FC",
            DeviceKind.Car => "\uE804",
            DeviceKind.Music => "\uE8D6",
            _ => "",
        };
    }
}
