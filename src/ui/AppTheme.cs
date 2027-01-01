using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace Rectify11Neo
{
    public static class AppTheme
    {
        public static readonly SolidColorBrush BgWhite       = Freeze("#FFFFFF");
        public static readonly SolidColorBrush BgChrome      = Freeze("#F9FAFB");
        public static readonly SolidColorBrush BgInfo        = Freeze("#F0F6FE");
        public static readonly SolidColorBrush BorderInfo    = Freeze("#B8D4F5");
        public static readonly SolidColorBrush BorderSubtle  = Freeze("#E6E8EC");
        public static readonly SolidColorBrush TextPrimary   = Freeze("#111418");
        public static readonly SolidColorBrush TextSecondary = Freeze("#636B76");
        public static readonly SolidColorBrush TextMuted     = Freeze("#8B93A0");
        public static readonly SolidColorBrush AccentBlue    = Freeze("#0067C0");
        public static readonly SolidColorBrush SegInactive   = Freeze("#E4E7EC");
        public static readonly SolidColorBrush WarnBg        = Freeze("#FFF4E5");
        public static readonly SolidColorBrush WarnFg        = Freeze("#9D5D00");
        public static readonly SolidColorBrush DangerBg      = Freeze("#FDECEC");
        public static readonly SolidColorBrush DangerFg      = Freeze("#C42B1C");

        // Use embedded WPF pack:// Manrope resources so deleting C:\Windows\Fonts\Manrope-*.ttf
        // during Uninstall can never cause blank SemiBold/Regular text on the Complete screen.
        public static readonly FontFamily UiFont = new FontFamily(
            new Uri("pack://application:,,,/"), "./Rectify11-Neo-Stub;component/fonts/#Manrope, Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily InterPreviewFont = new FontFamily(
            new Uri("pack://application:,,,/"), "./Rectify11-Neo-Stub;component/fonts/#Inter, Segoe UI");

        private static SolidColorBrush Freeze(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static ResourceDictionary Create()
        {
            const string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

    <Style x:Key='CaptionBtn' TargetType='Button'>
        <Setter Property='Width' Value='42'/>
        <Setter Property='Height' Value='38'/>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Foreground' Value='#4A5260'/>
        <Setter Property='FontFamily' Value='Segoe MDL2 Assets, Segoe UI Symbol'/>
        <Setter Property='FontSize' Value='10'/>
        <Setter Property='BorderThickness' Value='0'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#ECEFF3'/>
                            <Setter Property='Foreground' Value='#111418'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#E1E5EB'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='CaptionCloseBtn' TargetType='Button'>
        <Setter Property='Width' Value='44'/>
        <Setter Property='Height' Value='38'/>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Foreground' Value='#4A5260'/>
        <Setter Property='FontFamily' Value='Segoe MDL2 Assets, Segoe UI Symbol'/>
        <Setter Property='FontSize' Value='10'/>
        <Setter Property='BorderThickness' Value='0'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#C42B1C'/>
                            <Setter Property='Foreground' Value='#FFFFFF'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#A82215'/>
                            <Setter Property='Foreground' Value='#FFFFFF'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Native Windows 11 Blue Rounded-Rect Primary Button -->
    <Style x:Key='PrimaryPillBtn' TargetType='Button'>
        <Setter Property='Background' Value='#0067C0'/>
        <Setter Property='Foreground' Value='#FFFFFF'/>
        <Setter Property='FontFamily' Value='{DynamicResource AppUiFont}'/>
        <Setter Property='FontSize' Value='13.5'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='Padding' Value='24,0'/>
        <Setter Property='MinWidth' Value='94'/>
        <Setter Property='Height' Value='36'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'
                            BorderBrush='#005AA8' BorderThickness='1' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#1474C9'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#0055A0'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='bd' Property='Background' Value='#D5D9E0'/>
                            <Setter TargetName='bd' Property='BorderBrush' Value='#CFD4DC'/>
                            <Setter Property='Foreground' Value='#8B93A0'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Native Windows 11 Rounded-Rect Secondary Button -->
    <Style x:Key='SecondaryPillBtn' TargetType='Button'>
        <Setter Property='Background' Value='#FFFFFF'/>
        <Setter Property='Foreground' Value='#111418'/>
        <Setter Property='FontFamily' Value='{DynamicResource AppUiFont}'/>
        <Setter Property='FontSize' Value='13.5'/>
        <Setter Property='Padding' Value='20,0'/>
        <Setter Property='MinWidth' Value='86'/>
        <Setter Property='Height' Value='36'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'
                            BorderBrush='#D9DDE4' BorderThickness='1' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#F3F5F8'/>
                            <Setter TargetName='bd' Property='BorderBrush' Value='#C4CAD4'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#EAECEF'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='bd' Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Native Windows 11 Rounded-Rect Danger Button -->
    <Style x:Key='DangerPillBtn' TargetType='Button'>
        <Setter Property='Background' Value='#C42B1C'/>
        <Setter Property='Foreground' Value='#FFFFFF'/>
        <Setter Property='FontFamily' Value='{DynamicResource AppUiFont}'/>
        <Setter Property='FontSize' Value='13.5'/>
        <Setter Property='FontWeight' Value='SemiBold'/>
        <Setter Property='Padding' Value='24,0'/>
        <Setter Property='MinWidth' Value='98'/>
        <Setter Property='Height' Value='36'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'
                            BorderBrush='#A52216' BorderThickness='1' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#D83B2C'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='#A42014'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='LinkBtn' TargetType='Button'>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Foreground' Value='#0067C0'/>
        <Setter Property='FontFamily' Value='{DynamicResource AppUiFont}'/>
        <Setter Property='FontSize' Value='12'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='BorderThickness' Value='0'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <TextBlock x:Name='tb' Text='{TemplateBinding Content}' Foreground='{TemplateBinding Foreground}'/>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='tb' Property='TextDecorations' Value='Underline'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Clean Right-Check Selection Card (exact style from mockups 2 & 3) -->
    <Style x:Key='CleanSelectCard' TargetType='RadioButton'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Foreground' Value='#111418'/>
        <Setter Property='FontFamily' Value='{DynamicResource AppUiFont}'/>
        <Setter Property='Margin' Value='0,0,0,12'/>
        <Setter Property='Padding' Value='18,16'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='RadioButton'>
                    <Border x:Name='card' Background='#FFFFFF' BorderBrush='#E1E4EA' BorderThickness='1'
                            CornerRadius='9' Padding='{TemplateBinding Padding}'>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <ContentPresenter Grid.Column='0' VerticalAlignment='Center'/>
                            <!-- Right-side check circle indicator -->
                            <Border x:Name='chkRing' Grid.Column='1' Width='20' Height='20' CornerRadius='10'
                                    BorderBrush='#D0D5DD' BorderThickness='1.3' Background='Transparent'
                                    VerticalAlignment='Center' Margin='14,0,2,0'>
                                <Path x:Name='chkMark' Data='M 4.5,9.5 L 7.8,12.8 L 14,6.2'
                                      Stroke='#0067C0' StrokeThickness='1.9' StrokeStartLineCap='Round'
                                      StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
                            </Border>
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='card' Property='Background' Value='#F8FAFD'/>
                            <Setter TargetName='card' Property='BorderBrush' Value='#B6D1EE'/>
                        </Trigger>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='card' Property='Background' Value='#F3F8FE'/>
                            <Setter TargetName='card' Property='BorderBrush' Value='#0067C0'/>
                            <Setter TargetName='card' Property='BorderThickness' Value='1.4'/>
                            <Setter TargetName='chkRing' Property='BorderBrush' Value='#0067C0'/>
                            <Setter TargetName='chkMark' Property='Visibility' Value='Visible'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Windows 11 Blue Toggle Switch (exact style from mockup 4) -->
    <Style x:Key='WinToggleSwitch' TargetType='CheckBox'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='VerticalAlignment' Value='Center'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='CheckBox'>
                    <Border x:Name='track' Width='42' Height='22' CornerRadius='11'
                            Background='#D5D9E1' BorderBrush='#C6CBD4' BorderThickness='1'>
                        <Ellipse x:Name='knob' Width='16' Height='16' Fill='#FFFFFF'
                                 HorizontalAlignment='Left' VerticalAlignment='Center' Margin='2,0,0,0'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='track' Property='Background' Value='#C6CBD4'/>
                        </Trigger>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='track' Property='Background' Value='#0067C0'/>
                            <Setter TargetName='track' Property='BorderBrush' Value='#0067C0'/>
                            <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
                            <Setter TargetName='knob' Property='Margin' Value='0,0,2,0'/>
                        </Trigger>
                        <MultiTrigger>
                            <MultiTrigger.Conditions>
                                <Condition Property='IsChecked' Value='True'/>
                                <Condition Property='IsMouseOver' Value='True'/>
                            </MultiTrigger.Conditions>
                            <Setter TargetName='track' Property='Background' Value='#1474C9'/>
                        </MultiTrigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Compact Segmented Choice Pill (Context Menu Size & Layout) -->
    <Style x:Key='SegmentedPill' TargetType='RadioButton'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Foreground' Value='#3A4250'/>
        <Setter Property='FontFamily' Value='{DynamicResource AppUiFont}'/>
        <Setter Property='FontSize' Value='11.8'/>
        <Setter Property='FontWeight' Value='Medium'/>
        <Setter Property='Margin' Value='0,0,6,0'/>
        <Setter Property='Padding' Value='10,5'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='RadioButton'>
                    <Border x:Name='pill' Background='#FFFFFF' BorderBrush='#D9DDE4' BorderThickness='1'
                            CornerRadius='6' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='pill' Property='Background' Value='#F3F7FC'/>
                            <Setter TargetName='pill' Property='BorderBrush' Value='#A9C9EC'/>
                        </Trigger>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='pill' Property='Background' Value='#EBF4FD'/>
                            <Setter TargetName='pill' Property='BorderBrush' Value='#0067C0'/>
                            <Setter Property='Foreground' Value='#005AA8'/>
                            <Setter Property='FontWeight' Value='SemiBold'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType='ScrollBar'>
        <Setter Property='Width' Value='5'/>
        <Setter Property='MinWidth' Value='5'/>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='ScrollBar'>
                    <Track x:Name='PART_Track' IsDirectionReversed='True'>
                        <Track.Thumb>
                            <Thumb>
                                <Thumb.Template>
                                    <ControlTemplate TargetType='Thumb'>
                                        <Border Background='#CBD1DC' CornerRadius='2.5' Margin='1,0'/>
                                    </ControlTemplate>
                                </Thumb.Template>
                            </Thumb>
                        </Track.Thumb>
                    </Track>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

</ResourceDictionary>";
            var dict = (ResourceDictionary)XamlReader.Parse(xaml);
            dict["AppUiFont"] = UiFont;
            return dict;
        }
    }
}
