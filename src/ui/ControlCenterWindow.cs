using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace Rectify11Neo
{
    public sealed class ControlCenterWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;
        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        private const string PreferencesKey = @"Software\Rectify11Neo\ControlCenter";
        private const string ShellDir = @"C:\ProgramData\Rectify11Neo\Shell";
        private const string WhDir    = @"C:\ProgramData\Rectify11Neo\Windhawk";
        private const string StdWhExe = @"C:\Program Files\Windhawk\windhawk.exe";

        private bool _isDark;
        private bool _windowsDarkMode;
        private int _activeTab = 0;

        private readonly List<Button> _navButtons = new List<Button>();
        private readonly Grid _contentHost = new Grid();
        private TextBlock _statusIcon;
        private TextBlock _statusText;
        private Button _btnFooterApply;
        private Button _btnFooterReset;
        private ComboBox _appearanceMode;

        // Context Menu state
        private string _ctxPreset = "balanced";
        private int _ctxEffect = 3;
        private int _ctxOpacity = 88;
        private string _ctxView = "view.wide";
        private string _ctxTint = "auto";
        private int _ctxSepOpacity = 7;

        private ComboBox _cbCtxPreset;
        private ComboBox _cbCtxDensity;
        private ComboBox _cbCtxMaterial;
        private ComboBox _cbCtxTint;
        private Slider _slOpacity;
        private FrameworkElement _backdropOpacityRow;
        private FrameworkElement _backdropOpacityDivider;
        private Tuple<string, string, int, string, int, int> _savedContextSettings;
        private Slider _slSep;
        private TextBlock _lblOpacityVal;
        private TextBlock _lblSepVal;
        private bool _suppressCtxEvents = false;

        // Theme state
        private string _selectedThemeKey = "neo_dark";
        private string _savedThemeKey;
        private bool _applyingTheme;
        private RadioButton _stockThemeOption;
        private Border _thmWallpaper;
        private Border _thmWindow;
        private Border _thmSidebar;
        private Border _thmTitleBar;
        private Border _thmTaskbar;

        // Typography state
        private string _selectedFont = "Manrope";
        private string _resolvedSfProName = null;
        private TextBlock _fontPreviewBig;
        private TextBlock _fontPreviewNums;
        private TextBlock _fontPreviewBody;

        // Cursor state
        private string _selectedCursor = "dark";
        private System.Windows.Shapes.Path _curPreviewArrow;
        private System.Windows.Shapes.Path _curPreviewBeam;

        // Uninstall state
        private CheckBox _ccUninstallAppsToggle;

        private UIElement[] _tabPages;

        private static readonly FontFamily AppFont = new FontFamily(
            new Uri("pack://application:,,,/"), "./Rectify11-Neo-Stub;component/fonts/#Manrope");
        private static readonly FontFamily InterFont = new FontFamily(
            new Uri("pack://application:,,,/"), "./Rectify11-Neo-Stub;component/fonts/#Inter");
        private static readonly FontFamily FluentIconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        public ControlCenterWindow(int initialTab = 1)
        {
            Title = "Rectify11 Neo Control Center";
            Width = 880;
            Height = 738;
            MinWidth = 690;
            MinHeight = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.CanResize;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = AppFont;
            FontWeight = FontWeights.Normal;

            Icon = TryLoadEmbeddedLogo();

            _windowsDarkMode = DetectWindowsDarkMode();
            int appearanceMode = ReadAppearanceMode();
            _isDark = appearanceMode == 0 ? _windowsDarkMode : appearanceMode == 2;
            _resolvedSfProName = DetectInstalledSfPro();
            LoadCurrentContextMenuSettings();
            _savedContextSettings = GetContextSettings();

            InitDynamicResources();
            Resources["W11AppFont"] = AppFont;
            ApplyPalette(_isDark);
            BuildLayout(appearanceMode);

            SourceInitialized += (s, e) => ApplyDwmWindowChrome();
            SetStatus("Ready");
            SelectTab(initialTab >= 0 && initialTab < _tabPages.Length ? initialTab : 1);
            SystemEvents.UserPreferenceChanged += OnWindowsPreferenceChanged;
            Closed += (s, e) => SystemEvents.UserPreferenceChanged -= OnWindowsPreferenceChanged;
        }

        private void OnWindowsPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                bool windowsDarkMode = DetectWindowsDarkMode();
                if (windowsDarkMode != _windowsDarkMode)
                {
                    _windowsDarkMode = windowsDarkMode;
                    if (_appearanceMode.SelectedIndex == 0) ApplyPalette(windowsDarkMode);
                }
                if (_selectedThemeKey == "neo_color") UpdateThemePreview(false);
            }));
        }

        private static int ReadAppearanceMode()
        {
            using (var preferences = Registry.CurrentUser.OpenSubKey(PreferencesKey))
            {
                int mode = preferences == null ? 0 : (preferences.GetValue("AppearanceMode") as int? ?? 0);
                return mode >= 0 && mode <= 2 ? mode : 0;
            }
        }

        private static bool DetectWindowsDarkMode()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v != null && Convert.ToInt32(v) == 0) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static string DetectInstalledSfPro()
        {
            try
            {
                var names = Fonts.SystemFontFamilies.Select(f => f.Source).ToList();
                string[] preferred = { "SF Pro Text", "SF Pro Display", "SF Pro", "San Francisco" };
                foreach (string p in preferred)
                {
                    string match = names.FirstOrDefault(n => n.Equals(p, StringComparison.OrdinalIgnoreCase));
                    if (match != null) return match;
                }
            }
            catch { }
            return null;
        }

        private void ApplyDwmWindowChrome()
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                int dark = _isDark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int corner = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
                int captionColor = _isDark ? 0x262626 : 0xF9F9F9;
                int captionText = _isDark ? 0xFFFFFF : 0x1A1A1A;
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
                DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref captionText, sizeof(int));
            }
            catch { }
        }

        private void InitDynamicResources()
        {
            const string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

    <Style x:Key='W11AccentBtn' TargetType='Button'>
        <Setter Property='Background' Value='{DynamicResource W11Accent}'/>
        <Setter Property='Foreground' Value='{DynamicResource W11AccentOn}'/>
        <Setter Property='FontFamily' Value='{DynamicResource W11AppFont}'/>
        <Setter Property='FontSize' Value='14'/>
        <Setter Property='FontWeight' Value='Medium'/>
        <Setter Property='Padding' Value='18,0'/>
        <Setter Property='MinWidth' Value='112'/>
        <Setter Property='Height' Value='36'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'
                            Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='bd' Property='Background' Value='{DynamicResource W11BtnBg}'/>
                            <Setter Property='Foreground' Value='{DynamicResource W11TextSec}'/>
                        </Trigger>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Opacity' Value='0.9'/>
                        </Trigger>
                        <Trigger Property='IsPressed' Value='True'>
                            <Setter TargetName='bd' Property='Opacity' Value='0.8'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Exact WinUI 3 Standard Secondary Button -->
    <Style x:Key='W11StdBtn' TargetType='Button'>
        <Setter Property='Background' Value='{DynamicResource W11BtnBg}'/>
        <Setter Property='Foreground' Value='{DynamicResource W11Text}'/>
        <Setter Property='FontFamily' Value='{DynamicResource W11AppFont}'/>
        <Setter Property='FontSize' Value='14'/>
        <Setter Property='Padding' Value='16,0'/>
        <Setter Property='MinWidth' Value='100'/>
        <Setter Property='Height' Value='36'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'
                            BorderBrush='{DynamicResource W11BtnBorder}' BorderThickness='1'
                            Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='bd' Property='Background' Value='{DynamicResource W11BtnHover}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Exact WinUI 3 Settings Grouped Radio Row with Iconic Thick Accent Radio Ring on Right! -->
    <Style x:Key='W11GroupedRadioRow' TargetType='RadioButton'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Foreground' Value='{DynamicResource W11Text}'/>
        <Setter Property='FontFamily' Value='{DynamicResource W11AppFont}'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='RadioButton'>
                    <Border x:Name='row' Background='Transparent' Padding='16,13'>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <ContentPresenter Grid.Column='0' VerticalAlignment='Center'/>
                            <Grid Grid.Column='1' Width='20' Height='20' VerticalAlignment='Center' Margin='12,0,2,0'>
                                <Ellipse x:Name='outerRing' Width='19' Height='19'
                                         Stroke='{DynamicResource W11RadioStroke}' StrokeThickness='1.3'
                                         Fill='Transparent'/>
                                <Ellipse x:Name='innerDot' Width='9' Height='9'
                                         Fill='{DynamicResource W11RadioInner}' Visibility='Collapsed'/>
                            </Grid>
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='row' Property='Background' Value='{DynamicResource W11RowHover}'/>
                        </Trigger>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='outerRing' Property='Fill' Value='{DynamicResource W11Accent}'/>
                            <Setter TargetName='outerRing' Property='Stroke' Value='{DynamicResource W11Accent}'/>
                            <Setter TargetName='innerDot' Property='Visibility' Value='Visible'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- WinUI 3 Fluent Dropdown ComboBox with Acrylic-styled Flyout -->
    <Style x:Key='W11Disclosure' TargetType='ToggleButton'>
        <Setter Property='Foreground' Value='{DynamicResource W11Text}'/>
        <Setter Property='FontSize' Value='14'/>
        <Setter Property='FontWeight' Value='Medium'/>
        <Setter Property='AutomationProperties.Name' Value='{Binding Content, RelativeSource={RelativeSource Self}}'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='ToggleButton'>
                    <Border x:Name='row' Background='Transparent' Padding='16,0' MinHeight='44'>
                        <DockPanel>
                            <TextBlock x:Name='chevron' DockPanel.Dock='Right' Text='&#xE70D;'
                                       FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='10'
                                       Foreground='{DynamicResource W11TextSec}' VerticalAlignment='Center'/>
                            <ContentPresenter VerticalAlignment='Center'/>
                        </DockPanel>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='row' Property='Background' Value='{DynamicResource W11RowHover}'/>
                        </Trigger>
                        <Trigger Property='IsKeyboardFocused' Value='True'>
                            <Setter TargetName='row' Property='Background' Value='{DynamicResource W11NavSelected}'/>
                        </Trigger>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='chevron' Property='Text' Value='&#xE70E;'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='W11Combo' TargetType='ComboBox'>
        <Setter Property='Height' Value='34'/>
        <Setter Property='MinWidth' Value='150'/>
        <Setter Property='Foreground' Value='{DynamicResource W11Text}'/>
        <Setter Property='Background' Value='{DynamicResource W11ComboFill}'/>
        <Setter Property='FontFamily' Value='{DynamicResource W11AppFont}'/>
        <Setter Property='FontSize' Value='14'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='ComboBox'>
                    <Grid>
                        <ToggleButton Focusable='False'
                                      IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                                      ClickMode='Press'>
                            <ToggleButton.Template>
                                <ControlTemplate TargetType='ToggleButton'>
                                    <Border x:Name='bd' Background='{DynamicResource W11ComboFill}' BorderBrush='{DynamicResource W11BtnBorder}'
                                            BorderThickness='1' CornerRadius='6' Padding='12,0,10,0'>
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='Auto'/>
                                            </Grid.ColumnDefinitions>
                                            <TextBlock Grid.Column='1' Text='&#xE70D;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets'
                                                       FontSize='10' Foreground='{DynamicResource W11TextSec}'
                                                       VerticalAlignment='Center' Margin='8,1,0,0'/>
                                        </Grid>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='bd' Property='Background' Value='{DynamicResource W11ComboHover}'/>
                                        </Trigger>
                                        <Trigger Property='IsChecked' Value='True'>
                                            <Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource W11Accent}'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>
                        <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}'
                                          Margin='12,0,28,0' VerticalAlignment='Center' HorizontalAlignment='Left'/>
                        <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                               AllowsTransparency='True' Focusable='False'>
                            <Border MinWidth='{TemplateBinding ActualWidth}' MaxHeight='240' Margin='0,4,0,0'
                                    Background='{DynamicResource W11MenuFill}' BorderBrush='{DynamicResource W11CardBorder}'
                                    BorderThickness='1' CornerRadius='8' Padding='4'>
                                <Border.Effect>
                                    <DropShadowEffect Color='#000000' BlurRadius='10' ShadowDepth='2' Opacity='0.20'/>
                                </Border.Effect>
                                <ScrollViewer VerticalScrollBarVisibility='Auto'>
                                    <StackPanel IsItemsHost='True'/>
                                </ScrollViewer>
                            </Border>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Setter Property='ItemContainerStyle'>
            <Setter.Value>
                <Style TargetType='ComboBoxItem'>
                    <Setter Property='Foreground' Value='{DynamicResource W11Text}'/>
                    <Setter Property='FontFamily' Value='{DynamicResource W11AppFont}'/>
                    <Setter Property='FontSize' Value='14'/>
                    <Setter Property='Padding' Value='10,7'/>
                    <Setter Property='Cursor' Value='Hand'/>
                    <Setter Property='Template'>
                        <Setter.Value>
                            <ControlTemplate TargetType='ComboBoxItem'>
                                <Border x:Name='bd' Background='Transparent' CornerRadius='5' Padding='{TemplateBinding Padding}' Margin='0,1'>
                                    <DockPanel>
                                        <TextBlock x:Name='check' DockPanel.Dock='Right' Text='&#xE73E;'
                                                   FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='11'
                                                   Foreground='{DynamicResource W11Accent}' Margin='8,0,0,0'
                                                   VerticalAlignment='Center' Visibility='Hidden'/>
                                        <ContentPresenter VerticalAlignment='Center'/>
                                    </DockPanel>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property='IsHighlighted' Value='True'>
                                        <Setter TargetName='bd' Property='Background' Value='{DynamicResource W11NavHover}'/>
                                    </Trigger>
                                    <Trigger Property='IsSelected' Value='True'>
                                        <Setter TargetName='bd' Property='Background' Value='{DynamicResource W11NavSelected}'/>
                                        <Setter TargetName='check' Property='Visibility' Value='Visible'/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- WinUI 3 Fluent Pill Slider -->
    <Style x:Key='W11Slider' TargetType='Slider'>
        <Setter Property='Height' Value='22'/>
        <Setter Property='Width' Value='172'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Slider'>
                    <Grid VerticalAlignment='Center'>
                        <Border Height='4' CornerRadius='2' Background='{DynamicResource W11ToggleOff}' VerticalAlignment='Center'/>
                        <Track x:Name='PART_Track'>
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command='Slider.DecreaseLarge' Focusable='False'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='4' CornerRadius='2' Background='{DynamicResource W11Accent}'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.DecreaseRepeatButton>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command='Slider.IncreaseLarge' Focusable='False'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='4' Background='Transparent'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.IncreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType='Thumb'>
                                            <Border Width='18' Height='18' CornerRadius='9'
                                                    Background='{DynamicResource W11ThumbBg}'
                                                    BorderBrush='{DynamicResource W11BtnBorder}' BorderThickness='1'>
                                                <Ellipse x:Name='dot' Width='10' Height='10' Fill='{DynamicResource W11Accent}'/>
                                            </Border>
                                            <ControlTemplate.Triggers>
                                                <Trigger Property='IsMouseOver' Value='True'>
                                                    <Setter TargetName='dot' Property='Width' Value='12'/>
                                                    <Setter TargetName='dot' Property='Height' Value='12'/>
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- WinUI 3 Fluent Toggle Switch -->
    <Style x:Key='W11Toggle' TargetType='CheckBox'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='VerticalAlignment' Value='Center'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='CheckBox'>
                    <Border x:Name='track' Width='40' Height='20' CornerRadius='10'
                            Background='{DynamicResource W11ToggleOff}' BorderBrush='{DynamicResource W11RadioStroke}' BorderThickness='1'>
                        <Ellipse x:Name='knob' Width='12' Height='12' Fill='{DynamicResource W11TextSec}'
                                 HorizontalAlignment='Left' VerticalAlignment='Center' Margin='3,0,0,0'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='track' Property='Background' Value='{DynamicResource W11Accent}'/>
                            <Setter TargetName='track' Property='BorderBrush' Value='{DynamicResource W11Accent}'/>
                            <Setter TargetName='knob' Property='Fill' Value='{DynamicResource W11AccentOn}'/>
                            <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
                            <Setter TargetName='knob' Property='Margin' Value='0,0,3,0'/>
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
                                        <Border Background='{DynamicResource W11RadioStroke}' CornerRadius='2.5' Margin='1,0'/>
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
            Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(xaml));
        }

        private static SolidColorBrush Brush(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        private void ApplyPalette(bool dark)
        {
            _isDark = dark;
            if (dark)
            {
                Resources["W11Page"]          = Brush("#262626");
                Resources["W11Card"]          = Brush("#2D2D2D");
                Resources["W11ComboFill"] = Brush("#323232");
                Resources["W11ComboHover"] = Brush("#383838");
                Resources["W11MenuFill"] = Brush("#2D2D2D");
                Resources["W11CardBorder"]    = Brush("#18FFFFFF");
                Resources["W11Divider"]       = Brush("#16FFFFFF");
                Resources["W11NavHover"]      = Brush("#12FFFFFF");
                Resources["W11NavSelected"]   = Brush("#12FFFFFF");
                Resources["W11RowHover"]      = Brush("#10FFFFFF");
                Resources["W11BtnBg"]         = Brush("#0FFFFFFF");
                Resources["W11BtnHover"]      = Brush("#20FFFFFF");
                Resources["W11BtnBorder"]     = Brush("#22FFFFFF");
                Resources["W11ThumbBg"]       = Brush("#454545");
                Resources["W11Text"]          = Brush("#FFFFFF");
                Resources["W11TextSec"]       = Brush("#B2B2B2");
                Resources["W11Accent"]        = Brush("#60CDFF");
                Resources["W11AccentOn"]      = Brush("#000000");
                Resources["W11RadioStroke"]   = Brush("#909090");
                Resources["W11RadioInner"]    = Brush("#202020");
                Resources["W11ToggleOff"]     = Brush("#20FFFFFF");
            }
            else
            {
                Resources["W11Page"]          = Brush("#F9F9F9");
                Resources["W11Card"]          = Brush("#FFFFFF");
                Resources["W11ComboFill"] = Brush("#FCFCFC");
                Resources["W11ComboHover"] = Brush("#F3F3F3");
                Resources["W11MenuFill"] = Brush("#FFFFFF");
                Resources["W11CardBorder"]    = Brush("#14000000");
                Resources["W11Divider"]       = Brush("#10000000");
                Resources["W11NavHover"]      = Brush("#0A000000");
                Resources["W11NavSelected"]   = Brush("#0C000000");
                Resources["W11RowHover"]      = Brush("#08000000");
                Resources["W11BtnBg"]         = Brush("#D9FFFFFF");
                Resources["W11BtnHover"]      = Brush("#F2F2F2");
                Resources["W11BtnBorder"]     = Brush("#1F000000");
                Resources["W11ThumbBg"]       = Brush("#FFFFFF");
                Resources["W11Text"]          = Brush("#1A1A1A");
                Resources["W11TextSec"]       = Brush("#616161");
                Resources["W11Accent"]        = Brush("#0067C0");
                Resources["W11AccentOn"]      = Brush("#FFFFFF");
                Resources["W11RadioStroke"]   = Brush("#8A8A8A");
                Resources["W11RadioInner"]    = Brush("#FFFFFF");
                Resources["W11ToggleOff"]     = Brush("#26000000");
            }

            SetResourceReference(Window.BackgroundProperty, "W11Page");
            Resources["W11StatusSuccess"] = Brush(dark ? "#6CCB5F" : "#0F7B0F");
            Resources["W11StatusPending"] = Brush(dark ? "#F2B84B" : "#8A5700");
            Resources["W11StatusError"] = Brush(dark ? "#FF99A4" : "#C42B1C");
            ApplyDwmWindowChrome();
            UpdateNavVisuals();
        }

        private void BuildLayout(int appearanceMode)
        {
            var outer = new Border();
            outer.SetResourceReference(Border.BackgroundProperty, "W11Page");

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Sidebar + Inset Page
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) }); // Seamless Footer

            var body = new Grid { Margin = new Thickness(8, 14, 8, 0) };
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(184) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var navStack = new StackPanel { Margin = new Thickness(8, 0, 8, 0) };

            AddNavItem(navStack, 1, "\uE790", "Themes");
            AddNavItem(navStack, 0, "\uE8FD", "Context Menu");
            AddNavItem(navStack, 2, "\uE8D2", "Typography");
            AddNavItem(navStack, 3, "\uE8B0", "Cursors");
            AddNavItem(navStack, 4, "\uE90F", "Tweaks & Fixes");
            AddNavItem(navStack, 5, "\uE74D", "Uninstall");
            var settings = new StackPanel { Margin = new Thickness(8, 8, 8, 0) };
            var settingsLabel = new StackPanel { Orientation = Orientation.Horizontal };
            settingsLabel.Children.Add(new TextBlock
            {
                Text = "\uE713", FontFamily = FluentIconFont, FontSize = 14,
                Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center
            });
            settingsLabel.Children.Add(new TextBlock { Text = "Settings", VerticalAlignment = VerticalAlignment.Center });
            var settingsToggle = new System.Windows.Controls.Primitives.ToggleButton
            {
                Content = settingsLabel,
                Style = (Style)Resources["W11Disclosure"]
            };
            System.Windows.Automation.AutomationProperties.SetName(settingsToggle, "Settings");
            var appearance = new StackPanel
            {
                Margin = new Thickness(12, 4, 12, 8),
                Visibility = Visibility.Collapsed
            };
            var appearanceLabel = new TextBlock
            {
                Text = "App appearance",
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 6)
            };
            appearanceLabel.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            _appearanceMode = new ComboBox
            {
                Style = (Style)Resources["W11Combo"],
                MinWidth = 0,
                Height = 32
            };
            System.Windows.Automation.AutomationProperties.SetLabeledBy(_appearanceMode, appearanceLabel);
            _appearanceMode.Items.Add("System");
            _appearanceMode.Items.Add("Light");
            _appearanceMode.Items.Add("Dark");
            _appearanceMode.SelectedIndex = appearanceMode;
            _appearanceMode.SelectionChanged += (s, e) =>
            {
                int mode = _appearanceMode.SelectedIndex;
                if (mode < 0) return;
                ApplyPalette(mode == 0 ? _windowsDarkMode : mode == 2);
                try
                {
                    using (var preferences = Registry.CurrentUser.CreateSubKey(PreferencesKey))
                        preferences.SetValue("AppearanceMode", mode, RegistryValueKind.DWord);
                }
                catch (Exception)
                {
                    SetStatus("Could not save app appearance.", "error");
                }
            };
            appearance.Children.Add(appearanceLabel);
            appearance.Children.Add(_appearanceMode);

            settingsToggle.Checked += (s, e) => appearance.Visibility = Visibility.Visible;
            settingsToggle.Unchecked += (s, e) => appearance.Visibility = Visibility.Collapsed;
            settings.Children.Add(settingsToggle);
            settings.Children.Add(appearance);
            var sidebar = new DockPanel();
            DockPanel.SetDock(settings, Dock.Bottom);
            sidebar.Children.Add(settings);
            sidebar.Children.Add(navStack);
            body.Children.Add(sidebar);

            // WinUI 3 Inset Rounded Content Surface!
            var pageFrame = new Border
            {
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 12, 0),
                ClipToBounds = true
            };
            pageFrame.SetResourceReference(Border.BackgroundProperty, "W11Page");

            _tabPages = new UIElement[]
            {
                BuildContextMenuTab(),
                BuildThemesTab(),
                BuildTypographyTab(),
                BuildCursorsTab(),
                BuildTweaksTab(),
                BuildUninstallTab()
            };

            pageFrame.Child = _contentHost;
            Grid.SetColumn(pageFrame, 1);
            body.Children.Add(pageFrame);
            root.Children.Add(body);

            // === Seamless WinUI 3 Footer ===
            var footer = new Grid { Margin = new Thickness(8, 0, 16, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 12, 0) };
            _statusIcon = new TextBlock
            {
                Text = "\uE930", // Fluent Completed circle check
                FontFamily = FluentIconFont,
                FontSize = 14,
                Margin = new Thickness(0, 1, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _statusText = new TextBlock { FontSize = 12.5, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            _statusText.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            stPanel.Children.Add(_statusIcon);
            stPanel.Children.Add(_statusText);
            footer.Children.Add(stPanel);

            var fBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _btnFooterReset = new Button { Content = "Restore default", Style = (Style)Resources["W11StdBtn"], Margin = new Thickness(0, 0, 10, 0) };
            _btnFooterReset.Click += (s, e) => OnFooterResetClicked();
            _btnFooterApply = new Button { Content = "Apply changes", Style = (Style)Resources["W11AccentBtn"] };
            _btnFooterApply.Click += (s, e) => OnFooterApplyClicked();
            fBtns.Children.Add(_btnFooterReset);
            fBtns.Children.Add(_btnFooterApply);
            Grid.SetColumn(fBtns, 1);
            footer.Children.Add(fBtns);

            Grid.SetRow(footer, 1);
            root.Children.Add(footer);

            outer.Child = root;
            Content = outer;
        }

        private void AddNavItem(StackPanel parent, int idx, string glyph, string label)
        {
            var g = new Grid { Height = 36 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Iconic Windows 11 3x16 Accent Pill on left edge!
            var pill = new Border
            {
                Width = 3,
                Height = 16,
                CornerRadius = new CornerRadius(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            pill.SetResourceReference(Border.BackgroundProperty, "W11Accent");
            g.Children.Add(pill);

            var ic = new TextBlock
            {
                Text = glyph,
                FontFamily = FluentIconFont,
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            ic.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            Grid.SetColumn(ic, 1);
            g.Children.Add(ic);

            var tb = new TextBlock
            {
                Text = label,
                FontSize = 13,
                FontWeight = FontWeights.Normal,
                Margin = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            Grid.SetColumn(tb, 2);
            g.Children.Add(tb);

            var btn = new Button
            {
                Content = g,
                Tag = idx,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(4, 0, 10, 0),
                Margin = new Thickness(0, 0, 0, 2),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent
            };

            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            btn.MouseEnter += (s, e) =>
            {
                if (_activeTab != idx) btn.SetResourceReference(Control.BackgroundProperty, "W11NavHover");
            };
            btn.MouseLeave += (s, e) => UpdateNavVisuals();
            btn.Click += (s, e) => SelectTab(idx);
            _navButtons.Add(btn);
            parent.Children.Add(btn);
        }

        private void SelectTab(int idx)
        {
            int previousTab = _activeTab;
            _activeTab = idx;
            _contentHost.Children.Clear();
            _contentHost.Children.Add(_tabPages[idx]);
            if (_btnFooterApply != null && _btnFooterReset != null)
            {
                bool contextChanged = !_savedContextSettings.Equals(GetContextSettings());
                bool themeChanged = _selectedThemeKey != _savedThemeKey;
                _btnFooterApply.IsEnabled = idx == 0 ? contextChanged : idx != 1 || (themeChanged && !_applyingTheme);
                _btnFooterApply.Visibility = (idx == 4 || idx == 5) ? Visibility.Collapsed : Visibility.Visible;
                _btnFooterReset.IsEnabled = idx != 1 || !_applyingTheme;
                if (previousTab != idx)
                {
                    if (idx == 1 && _applyingTheme) SetStatus("Applying theme…", "pending");
                    else if (idx == 1 && themeChanged) SetStatus("Preview", "pending");
                    else if (idx == 0 && contextChanged) SetStatus("Unsaved changes", "pending");
                    else SetStatus("Ready");
                }
                if (idx == 4 || idx == 5)
                {
                    _btnFooterReset.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _btnFooterReset.Visibility = Visibility.Visible;
                    _btnFooterApply.Content = idx == 1 ? "Apply theme" : "Apply changes";
                }
            }
            UpdateNavVisuals();
        }

        private void UpdateNavVisuals()
        {
            for (int i = 0; i < _navButtons.Count; i++)
            {
                var btn = _navButtons[i];
                bool active = (int)btn.Tag == _activeTab;
                if (active) btn.SetResourceReference(Control.BackgroundProperty, "W11NavSelected");
                else btn.Background = Brushes.Transparent;

                var g = btn.Content as Grid;
                if (g != null && g.Children.Count >= 3)
                {
                    var pill = g.Children[0] as Border;
                    if (pill != null) pill.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        }

        private void SetStatus(string msg, string state = "ok")
        {
            Dispatcher.Invoke(() =>
            {
                var visibility = msg == "Ready" ? Visibility.Collapsed : Visibility.Visible;
                _statusIcon.Visibility = visibility;
                _statusText.Visibility = visibility;
                _statusText.Text = msg;
                _statusText.ToolTip = msg;
                if (state == "error")
                {
                    _statusIcon.Text = "\uEA39";
                    _statusIcon.SetResourceReference(TextBlock.ForegroundProperty, "W11StatusError");
                }
                else if (state == "pending")
                {
                    _statusIcon.Text = "\uE946";
                    _statusIcon.SetResourceReference(TextBlock.ForegroundProperty, "W11StatusPending");
                }
                else
                {
                    _statusIcon.Text = "\uE930";
                    _statusIcon.SetResourceReference(TextBlock.ForegroundProperty, "W11StatusSuccess");
                }
            });
        }

        private void OnFooterApplyClicked()
        {
            if (_activeTab == 0) ApplyContextMenuSettings();
            else if (_activeTab == 1) ApplySelectedTheme();
            else if (_activeTab == 2) ApplyFontConfig(_selectedFont);
            else if (_activeTab == 3) ApplyCursorScheme(_selectedCursor);
            else if (_activeTab == 4) RestartExplorerAsync("Applied tweaks and restarted Explorer.");
        }

        private void OnFooterResetClicked()
        {
            if (_activeTab == 0)
            {
                _suppressCtxEvents = true;
                _ctxPreset = "balanced"; _ctxEffect = 3; _ctxOpacity = 88; _ctxView = "view.wide"; _ctxTint = "auto"; _ctxSepOpacity = 7;
                if (_cbCtxPreset != null) _cbCtxPreset.SelectedIndex = 0;
                if (_cbCtxDensity != null) _cbCtxDensity.SelectedIndex = 2;
                if (_cbCtxMaterial != null) _cbCtxMaterial.SelectedIndex = 0;
                if (_cbCtxTint != null) _cbCtxTint.SelectedIndex = 0;
                if (_slOpacity != null) _slOpacity.Value = 88;
                if (_slSep != null) _slSep.Value = 7;
                if (_lblOpacityVal != null) _lblOpacityVal.Text = "88%";
                if (_lblSepVal != null) _lblSepVal.Text = "7%";
                _suppressCtxEvents = false;
                UpdateContextControls(false);
                ApplyContextMenuSettings();
            }
            else if (_activeTab == 1 && !_applyingTheme)
            {
                if (!_stockThemeOption.IsEnabled) { SetStatus("Windows Default theme is unavailable.", "error"); return; }
                _stockThemeOption.IsChecked = true;
                ApplySelectedTheme();
            }
            else if (_activeTab == 2) { _selectedFont = "Segoe UI"; UpdateFontPreview(false); ApplyFontConfig("Segoe UI"); }
            else if (_activeTab == 3) { _selectedCursor = "stock"; UpdateCursorPreview(false); ApplyCursorScheme("stock"); }
        }

        // Exact WinUI 3 Settings Page Shell: Breadcrumb -> Bold Heading -> Subtitle -> Wide Top Banner -> Grouped Settings Card
        private ScrollViewer MakeSettingsPageShell(string breadcrumb, string heading, string subtitle, out StackPanel body)
        {
            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            body = new StackPanel { Margin = new Thickness(20, 8, 20, 20) };

            var bc = new TextBlock { Text = breadcrumb, FontSize = 12, Margin = new Thickness(0, 0, 0, 4) };
            bc.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            body.Children.Add(bc);

            var h = new TextBlock { Text = heading, FontSize = 26, FontWeight = FontWeights.Medium };
            h.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            body.Children.Add(h);

            var sub = new TextBlock { Text = subtitle, FontSize = 12, Margin = new Thickness(0, 4, 0, 16), TextWrapping = TextWrapping.Wrap };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            body.Children.Add(sub);

            sv.Content = body;
            return sv;
        }

        private TextBlock MakeGroupHeading(string text)
        {
            var tb = new TextBlock { Text = text, FontSize = 14, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 16, 0, 8) };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            return tb;
        }

        // Single Grouped Rounded Settings Container with 1px internal hairlines (8px radius)
        private Border MakeGroupedCardContainer(out StackPanel rowsHost)
        {
            var bd = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                ClipToBounds = true
            };
            bd.SetResourceReference(Border.BackgroundProperty, "W11Card");
            bd.SetResourceReference(Border.BorderBrushProperty, "W11CardBorder");

            rowsHost = new StackPanel();
            bd.Child = rowsHost;
            return bd;
        }

        private Border MakeHairline()
        {
            var sep = new Border { Height = 1 };
            sep.SetResourceReference(Border.BackgroundProperty, "W11Divider");
            return sep;
        }

        private RadioButton MakeGroupedRadioOption(string group, string fluentGlyph, string aaText, string aaFont, string title, string subtitle, bool isChecked, bool isEnabled, Action onSelect)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            if (!string.IsNullOrEmpty(aaText))
            {
                var aa = new TextBlock { Text = aaText, FontFamily = GetPreviewFont(aaFont), FontSize = 16, FontWeight = FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
                aa.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
                g.Children.Add(aa);
            }
            else
            {
                var ic = new TextBlock { Text = fluentGlyph, FontFamily = FluentIconFont, FontSize = 16, FontWeight = FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
                ic.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
                g.Children.Add(ic);
            }

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var t = new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.Normal };
            t.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            sp.Children.Add(t);
            var s = new TextBlock { Text = subtitle, FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap };
            s.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            sp.Children.Add(s);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);

            var rb = new RadioButton
            {
                GroupName = group,
                Content = g,
                Style = (Style)Resources["W11GroupedRadioRow"],
                IsChecked = isChecked,
                IsEnabled = isEnabled
            };
            if (!isEnabled) rb.Opacity = 0.45;
            rb.Checked += (sender, e) => onSelect();
            return rb;
        }

        private Grid MakeGroupedControlRow(string fluentGlyph, string title, string subtitle, UIElement rightControl)
        {
            var g = new Grid { MinHeight = 39, Margin = new Thickness(16, 8, 16, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var ic = new TextBlock { Text = fluentGlyph, FontFamily = FluentIconFont, FontSize = 16, FontWeight = FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
            ic.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            g.Children.Add(ic);

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            var t = new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.Normal };
            t.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            sp.Children.Add(t);
            var s = new TextBlock { Text = subtitle, FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap };
            s.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            sp.Children.Add(s);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);

            Grid.SetColumn(rightControl, 2);
            g.Children.Add(rightControl);
            return g;
        }

        // Wide Win11 Bloom Hero Wallpaper Canvas (exact banner look from user's Themes screenshots!)
        private Border MakeWideHeroBanner(UIElement centerVisual, double height = 186)
        {
            var banner = new Border
            {
                Height = height,
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true
            };
            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#132542"), 0.0));
            grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#224273"), 0.55));
            grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#172D50"), 1.0));
            banner.Background = grad;

            var grid = new Grid();
            // Subtle curved Bloom wave silhouette
            var wave = new Ellipse
            {
                Width = 420,
                Height = 260,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(-80, 0, 0, -110),
                IsHitTestVisible = false
            };
            var wg = new RadialGradientBrush();
            wg.GradientStops.Add(new GradientStop(Color.FromArgb(65, 110, 180, 255), 0));
            wg.GradientStops.Add(new GradientStop(Color.FromArgb(0, 110, 180, 255), 1));
            wave.Fill = wg;
            grid.Children.Add(wave);

            var content = new ContentControl { Content = centerVisual, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
            grid.Children.Add(content);
            banner.Child = grid;
            return banner;
        }

        // =====================================================================
        // TAB 1: CONTEXT MENU
        // =====================================================================
        private void LoadCurrentContextMenuSettings()
        {
            try
            {
                string themePath = System.IO.Path.Combine(ShellDir, @"imports\theme.nss");
                if (File.Exists(themePath))
                {
                    string txt = File.ReadAllText(themePath);
                    var mv = Regex.Match(txt, @"view\s*=\s*(view\.\w+)");
                    if (mv.Success) _ctxView = mv.Groups[1].Value;
                    var me = Regex.Match(txt, @"effect\s*=\s*(\d+)");
                    if (me.Success) _ctxEffect = int.Parse(me.Groups[1].Value);
                    var mo = Regex.Match(txt, @"background\s*\{[^}]*opacity\s*=\s*(\d+)", RegexOptions.Singleline);
                    if (mo.Success) _ctxOpacity = Math.Max(55, Math.Min(100, int.Parse(mo.Groups[1].Value)));
                    var mc = Regex.Match(txt, @"background\s*\{[^}]*color\s*=\s*([#\w]+)", RegexOptions.Singleline);
                    if (mc.Success) _ctxTint = mc.Groups[1].Value;
                    var ms = Regex.Match(txt, @"separator\s*\{[^}]*opacity\s*=\s*(\d+)", RegexOptions.Singleline);
                    if (ms.Success) _ctxSepOpacity = Math.Max(0, Math.Min(20, int.Parse(ms.Groups[1].Value)));
                }
            }
            catch { }
        }

        private UIElement BuildContextMenuTab()
        {
            StackPanel body;
            var sv = MakeSettingsPageShell(
                "Personalization",
                "Context Menu",
                "Apply changes, then open a context menu in File Explorer to see them.",
                out body);

            body.Children.Add(MakeGroupHeading("Layout"));
            StackPanel rows;
            body.Children.Add(MakeGroupedCardContainer(out rows));

            // 1. Menu Preset
            _cbCtxPreset = new ComboBox { Style = (Style)Resources["W11Combo"] };
            _cbCtxPreset.Items.Add("Balanced Minimal");
            _cbCtxPreset.Items.Add("Ultra-Minimal");
            _cbCtxPreset.Items.Add("Power User");
            _cbCtxPreset.Items.Add("Classic Full");
            _cbCtxPreset.SelectedIndex = _ctxPreset == "ultra" ? 1 : (_ctxPreset == "power" ? 2 : (_ctxPreset == "classic" ? 3 : 0));
            _cbCtxPreset.SelectionChanged += (s, e) =>
            {
                if (_suppressCtxEvents) return;
                string[] map = { "balanced", "ultra", "power", "classic" };
                if (_cbCtxPreset.SelectedIndex >= 0) { _ctxPreset = map[_cbCtxPreset.SelectedIndex]; UpdateContextControls(true); }
            };
            rows.Children.Add(MakeGroupedControlRow("\uE8FD", "Menu preset", "Command and submenu layout", _cbCtxPreset));
            rows.Children.Add(MakeHairline());

            // 2. Menu Density
            _cbCtxDensity = new ComboBox { Style = (Style)Resources["W11Combo"] };
            _cbCtxDensity.Items.Add("Compact");
            _cbCtxDensity.Items.Add("Medium");
            _cbCtxDensity.Items.Add("Wide");
            _cbCtxDensity.SelectedIndex = _ctxView == "view.compact" ? 0 : (_ctxView == "view.medium" ? 1 : 2);
            _cbCtxDensity.SelectionChanged += (s, e) =>
            {
                if (_suppressCtxEvents) return;
                string[] map = { "view.compact", "view.medium", "view.wide" };
                if (_cbCtxDensity.SelectedIndex >= 0) { _ctxView = map[_cbCtxDensity.SelectedIndex]; UpdateContextControls(true); }
            };
            rows.Children.Add(MakeGroupedControlRow("\uE76F", "Menu density", "Menu width and row spacing", _cbCtxDensity));

            body.Children.Add(MakeGroupHeading("Appearance"));
            body.Children.Add(MakeGroupedCardContainer(out rows));

            // Backdrop material
            _cbCtxMaterial = new ComboBox { Style = (Style)Resources["W11Combo"] };
            _cbCtxMaterial.Items.Add("Acrylic");
            _cbCtxMaterial.Items.Add("Blur");
            _cbCtxMaterial.Items.Add("Transparent");
            _cbCtxMaterial.Items.Add("Solid");
            _cbCtxMaterial.SelectedIndex = _ctxEffect == 3 ? 0 : (_ctxEffect == 2 ? 1 : (_ctxEffect == 1 ? 2 : 3));
            _cbCtxMaterial.SelectionChanged += (s, e) =>
            {
                if (_suppressCtxEvents) return;
                int[] map = { 3, 2, 1, 0 };
                if (_cbCtxMaterial.SelectedIndex >= 0) { _ctxEffect = map[_cbCtxMaterial.SelectedIndex]; UpdateContextControls(true); }
            };
            rows.Children.Add(MakeGroupedControlRow("\uE81E", "Backdrop material", "Surface behind menu items", _cbCtxMaterial));
            rows.Children.Add(MakeHairline());

            // 4. Background Tint
            _cbCtxTint = new ComboBox { Style = (Style)Resources["W11Combo"] };
            _cbCtxTint.Items.Add("Follow system");
            _cbCtxTint.Items.Add("Neutral Dark");
            _cbCtxTint.Items.Add("OLED Black");
            _cbCtxTint.Items.Add("Midnight Blue");
            _cbCtxTint.Items.Add("Slate Gray");
            _cbCtxTint.SelectedIndex = _ctxTint.Equals("#1E1E1E", StringComparison.OrdinalIgnoreCase) ? 1
                                     : _ctxTint.Equals("#0D0D0D", StringComparison.OrdinalIgnoreCase) ? 2
                                     : _ctxTint.Equals("#101622", StringComparison.OrdinalIgnoreCase) ? 3
                                     : _ctxTint.Equals("#1C2128", StringComparison.OrdinalIgnoreCase) ? 4 : 0;
            _cbCtxTint.SelectionChanged += (s, e) =>
            {
                if (_suppressCtxEvents) return;
                string[] map = { "auto", "#1E1E1E", "#0D0D0D", "#101622", "#1C2128" };
                if (_cbCtxTint.SelectedIndex >= 0) { _ctxTint = map[_cbCtxTint.SelectedIndex]; UpdateContextControls(true); }
            };
            rows.Children.Add(MakeGroupedControlRow("\uE790", "Background tint", "Color of the menu surface", _cbCtxTint));
            rows.Children.Add(MakeHairline());

            var fineTune = new System.Windows.Controls.Primitives.ToggleButton
            {
                Content = "Fine-tune appearance",
                Style = (Style)Resources["W11Disclosure"]
            };
            var advancedRows = new StackPanel { Visibility = Visibility.Collapsed };
            fineTune.Checked += (s, e) =>
            {
                advancedRows.Visibility = Visibility.Visible;
                advancedRows.UpdateLayout();
                advancedRows.BringIntoView();
            };
            fineTune.Unchecked += (s, e) => advancedRows.Visibility = Visibility.Collapsed;
            rows.Children.Add(fineTune);
            rows.Children.Add(advancedRows);
            advancedRows.Children.Add(MakeHairline());

            // Backdrop opacity
            var opPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _lblOpacityVal = new TextBlock { Text = _ctxOpacity + "%", FontSize = 12, Width = 36, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblOpacityVal.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            _slOpacity = new Slider { Minimum = 55, Maximum = 100, Value = _ctxOpacity, IsSnapToTickEnabled = true, TickFrequency = 1, Style = (Style)Resources["W11Slider"] };
            _slOpacity.ValueChanged += (s, e) => { if (_suppressCtxEvents) return; _ctxOpacity = (int)_slOpacity.Value; _lblOpacityVal.Text = _ctxOpacity + "%"; UpdateContextControls(true); };
            opPanel.Children.Add(_lblOpacityVal);
            opPanel.Children.Add(_slOpacity);
            _backdropOpacityRow = MakeGroupedControlRow("\uE706", "Backdrop opacity", "Transparency of the surface", opPanel);
            _backdropOpacityDivider = MakeHairline();
            advancedRows.Children.Add(_backdropOpacityRow);
            advancedRows.Children.Add(_backdropOpacityDivider);

            // 6. Divider Visibility Slider
            var sepPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _lblSepVal = new TextBlock { Text = _ctxSepOpacity + "%", FontSize = 12, Width = 36, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblSepVal.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            _slSep = new Slider { Minimum = 0, Maximum = 20, Value = _ctxSepOpacity, IsSnapToTickEnabled = true, TickFrequency = 1, Style = (Style)Resources["W11Slider"] };
            _slSep.ValueChanged += (s, e) => { if (_suppressCtxEvents) return; _ctxSepOpacity = (int)_slSep.Value; _lblSepVal.Text = _ctxSepOpacity + "%"; UpdateContextControls(true); };
            sepPanel.Children.Add(_lblSepVal);
            sepPanel.Children.Add(_slSep);
            advancedRows.Children.Add(MakeGroupedControlRow("\uE949", "Divider opacity", "0% hides the dividers", sepPanel));

            UpdateContextControls(false);
            return sv;
        }

        private Tuple<string, string, int, string, int, int> GetContextSettings()
        {
            return Tuple.Create(_ctxPreset, _ctxView, _ctxEffect, _ctxTint, _ctxOpacity, _ctxSepOpacity);
        }

        private Thickness GetContextItemPadding()
        {
            if (_ctxView == "view.compact") return new Thickness(7, 4, 10, 4);
            if (_ctxView == "view.medium") return new Thickness(9, 5, 12, 5);
            return new Thickness(10, 5, 14, 5);
        }

        private void UpdateContextControls(bool markPending)
        {
            var opacityVisibility = _ctxEffect == 0 ? Visibility.Collapsed : Visibility.Visible;
            _backdropOpacityRow.Visibility = opacityVisibility;
            _backdropOpacityDivider.Visibility = opacityVisibility;

            if (markPending)
            {
                bool changed = !_savedContextSettings.Equals(GetContextSettings());
                _btnFooterApply.IsEnabled = changed;
                SetStatus(changed ? "Unsaved changes" : "Ready", changed ? "pending" : "ok");
            }
        }

        private void ApplyContextMenuSettings()
        {
            try
            {
                if (!Directory.Exists(ShellDir))
                {
                    SetStatus("Portable Nilesoft Shell not found at " + ShellDir, "error");
                    return;
                }

                var padding = GetContextItemPadding();

                string themeNss = string.Format(
@"theme
{{
	name = ""modern""
	view = {0}
	dark = auto

	background
	{{
		color = {1}
		opacity = {2}
		effect = {3}
	}}

	item
	{{
		opacity = 100
		radius = 2
		prefix = 1
		padding
		{{
			left = {4}
			top = {5}
			right = {6}
			bottom = {5}
		}}
		margin
		{{
			left = 4
			top = 1
			right = 4
			bottom = 1
		}}
	}}

	border
	{{
		enabled = true
		size = 1
		color = #3A3A3A
		opacity = 75
		radius = 3
		padding
		{{
			left = 2
			top = 4
			right = 2
			bottom = 4
		}}
	}}

	shadow
	{{
		enabled = true
		size = 5
		opacity = 12
	}}

	separator
	{{
		size = 1
		color = #FFFFFF
		opacity = {7}
		margin
		{{
			left = 12
			top = 3
			right = 12
			bottom = 3
		}}
	}}

	image
	{{
		enabled = true
		align = 2
		gap = 10
	}}
}}
", _ctxView, _ctxTint, _ctxOpacity, _ctxEffect, padding.Left, padding.Top, padding.Right, _ctxSepOpacity);

                File.WriteAllText(System.IO.Path.Combine(ShellDir, @"imports\theme.nss"), themeNss, new UTF8Encoding(false));

                string shellNss;
                if (_ctxPreset == "classic")
                {
                    shellNss =
@"settings
{
	priority=1
	exclude.where = !process.is_explorer
	showdelay = 200
	modify.remove.duplicate=1
	tip.enabled=true
}

import 'imports/theme.nss'
import 'imports/images.nss'
import 'imports/modify.nss'

menu(mode=""multiple"" title=""Pin/Unpin"" image=icon.pin) {}
menu(mode=""multiple"" title=title.more_options image=icon.more_options) {}

import 'imports/terminal.nss'
import 'imports/file-manage.nss'
import 'imports/develop.nss'
import 'imports/goto.nss'
import 'imports/taskbar.nss'
";
                }
                else if (_ctxPreset == "ultra")
                {
                    shellNss =
@"settings
{
	priority=1
	exclude.where = !process.is_explorer
	showdelay = 200
	modify.remove.duplicate=1
	tip.enabled=true
}

import 'imports/theme.nss'
import 'imports/images.nss'
import 'imports/modify.nss'
import 'imports/tools.nss'

menu(mode=""multiple"" title=title.more_options image=icon.more_options) {}

import 'imports/develop.nss'
import 'imports/taskbar.nss'
";
                }
                else
                {
                    shellNss =
@"settings
{
	priority=1
	exclude.where = !process.is_explorer
	showdelay = 200
	modify.remove.duplicate=1
	tip.enabled=true
}

import 'imports/theme.nss'
import 'imports/images.nss'
import 'imports/modify.nss'
import 'imports/terminal.nss'
import 'imports/tools.nss'

menu(mode=""multiple"" title=title.more_options image=icon.more_options) {}

import 'imports/develop.nss'
import 'imports/taskbar.nss'
";
                }
                File.WriteAllText(System.IO.Path.Combine(ShellDir, "shell.nss"), shellNss, new UTF8Encoding(false));

                string modPath = System.IO.Path.Combine(ShellDir, @"imports\modify.nss");
                if (File.Exists(modPath))
                {
                    string modTxt = File.ReadAllText(modPath);
                    if (_ctxPreset == "power")
                        modTxt = Regex.Replace(modTxt, @"(?m)^modify\(where=this\.id==id\.copy_as_path menu=""Tools""\)", "// Copy as path kept at top level (Power User preset)");
                    else if (!modTxt.Contains("id.copy_as_path menu=\"Tools\""))
                        modTxt = modTxt.Replace("// Copy as path kept at top level (Power User preset)", "modify(where=this.id==id.copy_as_path menu=\"Tools\")");
                    File.WriteAllText(modPath, modTxt, new UTF8Encoding(false));
                }

                string shellExe = System.IO.Path.Combine(ShellDir, "shell.exe");
                if (File.Exists(shellExe))
                {
                    var p = Process.Start(new ProcessStartInfo { FileName = shellExe, Arguments = "-r -s", UseShellExecute = false, CreateNoWindow = true });
                    if (p != null) p.WaitForExit(5000);
                }

                _savedContextSettings = GetContextSettings();
                _btnFooterApply.IsEnabled = false;
                RestartExplorerAsync("Context menu updated and Explorer restarted.");
            }
            catch (Exception ex) { SetStatus("Failed to apply context menu: " + ex.Message, "error"); }
        }

        // =====================================================================
        // TAB 2: THEMES (EXACT MATCH TO USER'S WIN11 SETTINGS SCREENSHOTS!)
        // =====================================================================
        private UIElement BuildThemesTab()
        {
            StackPanel body;
            var sv = MakeSettingsPageShell(
                "Personalization",
                "Themes",
                "Personalize your Windows visual style.",
                out body);

            string activeMs = Diagnostics.Scan().ActiveTheme ?? "";
            string fullDllPath = "";
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\ThemeManager")) fullDllPath = k != null ? Convert.ToString(k.GetValue("DllName")) : ""; } catch { }
            if (activeMs.Equals("Black.msstyles", StringComparison.OrdinalIgnoreCase)) _selectedThemeKey = "neo_black";
            else if (activeMs.Equals("DarkColorized.msstyles", StringComparison.OrdinalIgnoreCase)) _selectedThemeKey = "neo_color";
            else if (fullDllPath.IndexOf(@"Rectified\Aero.msstyles", StringComparison.OrdinalIgnoreCase) >= 0) _selectedThemeKey = "neo_light";
            else if (activeMs.Equals("Aero.msstyles", StringComparison.OrdinalIgnoreCase)) _selectedThemeKey = "stock";
            else _selectedThemeKey = "neo_dark";
            _savedThemeKey = _selectedThemeKey;

            // Desktop wallpaper and Explorer appearance specimen
            _thmWallpaper = new Border { Height = 174, CornerRadius = new CornerRadius(8), ClipToBounds = true };
            var deskGrid = new Grid();
            deskGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            deskGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(23) });

            _thmWindow = new Border
            {
                Width = 320,
                Height = 150,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center,
                ClipToBounds = true,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 20, ShadowDepth = 6, Opacity = 0.45 }
            };
            var winGrid = new Grid();
            winGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
            winGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _thmTitleBar = new Border { Padding = new Thickness(12, 0, 12, 0) };
            _thmTitleBar.Child = new TextBlock { Text = "File Explorer", FontSize = 10.5, Foreground = Brush("#EAECEF"), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(_thmTitleBar, 0);
            winGrid.Children.Add(_thmTitleBar);

            var winBody = new Grid();
            winBody.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            winBody.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _thmSidebar = new Border { Padding = new Thickness(12, 8, 8, 8), BorderThickness = new Thickness(0, 0, 1, 0), BorderBrush = Brush("#2E333E") };
            var sbItems = new StackPanel();
            foreach (string sName in new[] { "Home", "Gallery", "Documents", "Downloads" })
                sbItems.Children.Add(new TextBlock { Text = sName, FontSize = 9.5, Foreground = Brush("#B8BFC9"), Margin = new Thickness(0, 0, 0, 6) });
            _thmSidebar.Child = sbItems;
            Grid.SetColumn(_thmSidebar, 0);
            winBody.Children.Add(_thmSidebar);

            var mainPane = new StackPanel { Margin = new Thickness(14, 8, 12, 8) };
            mainPane.Children.Add(new TextBlock { Text = "This PC", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Brush("#F0F2F5"), Margin = new Thickness(0, 0, 0, 8) });
            var foldersWrap = new WrapPanel();
            for (int i = 0; i < 6; i++)
            {
                var f = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 0,2 Q 0,0 2,0 L 14,0 L 19,4 L 36,4 Q 39,4 39,7 L 39,22 Q 39,24 37,24 L 2,24 Q 0,24 0,22 Z"),
                    Fill = Brush("#E9C268"),
                    Margin = new Thickness(0, 0, 14, 10)
                };
                foldersWrap.Children.Add(f);
            }
            mainPane.Children.Add(foldersWrap);
            Grid.SetColumn(mainPane, 1);
            winBody.Children.Add(mainPane);

            Grid.SetRow(winBody, 1);
            winGrid.Children.Add(winBody);
            _thmWindow.Child = winGrid;
            deskGrid.Children.Add(new Viewbox
            {
                Child = _thmWindow,
                StretchDirection = StretchDirection.DownOnly,
                Margin = new Thickness(12, 8, 12, 8)
            });

            _thmTaskbar = new Border { Background = Brush("#D9131C2B") };
            var tbIcons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            foreach (string glyph in new[] { "\uE782", "\uE721", "\uE8B7", "\uE713" })
                tbIcons.Children.Add(new TextBlock
                {
                    Text = glyph, FontFamily = FluentIconFont, FontSize = 11,
                    Foreground = Brush("#EDF3FF"), Margin = new Thickness(6, 0, 6, 0)
                });
            _thmTaskbar.Child = tbIcons;
            Grid.SetRow(_thmTaskbar, 1);
            deskGrid.Children.Add(_thmTaskbar);

            _thmWallpaper.Child = deskGrid;
            body.Children.Add(_thmWallpaper);

            var themeGroupHeading = MakeGroupHeading("Choose your theme");
            themeGroupHeading.Margin = new Thickness(0, 12, 0, 8);
            body.Children.Add(themeGroupHeading);
            StackPanel rows;
            body.Children.Add(MakeGroupedCardContainer(out rows));

            var defs = new[]
            {
                Tuple.Create("neo_dark",  "\uE708", "Neo Dark",         "Balanced dark visual style",            @"C:\Windows\Resources\Themes\darkrectified.theme"),
                Tuple.Create("neo_light", "\uE706", "Neo Light",        "Clean light visual style & Light Bloom", @"C:\Windows\Resources\Themes\lightrectified.theme"),
                Tuple.Create("neo_black", "\uE7F4", "Neo Black (OLED)", "Pure black surfaces",                   @"C:\Windows\Resources\Themes\black.theme"),
                Tuple.Create("neo_color", "\uE790", "Dark Colorized",   "Follows Windows accent color",          @"C:\Windows\Resources\Themes\darkcolorized.theme"),
                Tuple.Create("stock",     "\uE770", "Windows Default",  "Original Windows appearance",           @"C:\Windows\Resources\Themes\dark.theme")
            };

            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string key = d.Item1;
                bool exists = File.Exists(d.Item5);
                var themeOption = MakeGroupedRadioOption("W11Theme", d.Item2, null, null, d.Item3, exists ? d.Item4 : d.Item4 + " (not installed)", _selectedThemeKey == key, exists, () =>
                {
                    _selectedThemeKey = key;
                    UpdateThemePreview(true);
                });
                if (key == "stock") _stockThemeOption = themeOption;
                rows.Children.Add(themeOption);
                if (i < defs.Length - 1) rows.Children.Add(MakeHairline());
            }

            UpdateThemePreview(false);
            return sv;
        }

        private void UpdateThemePreview(bool markPending)
        {
            if (_thmWindow == null) return;
            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            if (_selectedThemeKey == "neo_black")
            {
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#070B14"), 0));
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#121D33"), 1));
                _thmWindow.Background = Brushes.Black;
                _thmWindow.BorderBrush = Brush("#2A2A2A");
                _thmTitleBar.Background = Brush("#0E0E0E");
                _thmSidebar.Background = Brush("#0E0E0E");
            }
            else if (_selectedThemeKey == "neo_color")
            {
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#123159"), 0));
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#2463AD"), 1));
                Color accent = SystemParameters.WindowGlassColor;
                _thmWindow.Background = new SolidColorBrush(Color.FromRgb(
                    (byte)(20 + accent.R * 0.12), (byte)(20 + accent.G * 0.12), (byte)(20 + accent.B * 0.12)));
                _thmWindow.BorderBrush = new SolidColorBrush(Color.FromRgb(accent.R, accent.G, accent.B));
                _thmTitleBar.Background = new SolidColorBrush(Color.FromRgb(
                    (byte)(24 + accent.R * 0.19), (byte)(24 + accent.G * 0.19), (byte)(24 + accent.B * 0.19)));
                _thmSidebar.Background = _thmTitleBar.Background;
            }
            else if (_selectedThemeKey == "neo_light")
            {
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#C7E0F9"), 0));
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#6CA8EA"), 1));
                _thmWindow.Background = Brush("#F6F6F6");
                _thmWindow.BorderBrush = Brush("#D0D5DD");
                _thmTitleBar.Background = Brush("#EDEDED");
                _thmSidebar.Background = Brush("#F0F2F5");
            }
            else if (_selectedThemeKey == "stock")
            {
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#183054"), 0));
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#3066AD"), 1));
                _thmWindow.Background = Brush("#202020");
                _thmWindow.BorderBrush = Brush("#3E3E3E");
                _thmTitleBar.Background = Brush("#252525");
                _thmSidebar.Background = Brush("#1C1C1C");
            }
            else
            {
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#192F50"), 0));
                grad.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#2D4F7F"), 1));
                _thmWindow.Background = Brush("#1E1E1E");
                _thmWindow.BorderBrush = Brush("#3A3A3A");
                _thmTitleBar.Background = Brush("#222222");
                _thmSidebar.Background = Brush("#242424");
            }
            _thmWallpaper.Background = ReadThemeWallpaper(GetThemeFile()) ?? (Brush)grad;
            if (markPending && _activeTab == 1 && !_applyingTheme)
            {
                bool changed = _selectedThemeKey != _savedThemeKey;
                _btnFooterApply.IsEnabled = changed;
                SetStatus(changed ? "Preview" : "Ready", changed ? "pending" : "ok");
            }
        }

        private string GetThemeFile()
        {
            if (_selectedThemeKey == "neo_light") return @"C:\Windows\Resources\Themes\lightrectified.theme";
            if (_selectedThemeKey == "neo_black") return @"C:\Windows\Resources\Themes\black.theme";
            if (_selectedThemeKey == "neo_color") return @"C:\Windows\Resources\Themes\darkcolorized.theme";
            if (_selectedThemeKey == "stock") return @"C:\Windows\Resources\Themes\dark.theme";
            return @"C:\Windows\Resources\Themes\darkrectified.theme";
        }

        private static Brush ReadThemeWallpaper(string themeFile)
        {
            try
            {
                string entry = File.ReadLines(themeFile).FirstOrDefault(
                    line => line.StartsWith("Wallpaper=", StringComparison.OrdinalIgnoreCase));
                if (entry == null) return null;
                string path = Environment.ExpandEnvironmentVariables(entry.Substring("Wallpaper=".Length).Trim());
                if (!File.Exists(path)) return null;
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(path);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 1000;
                bitmap.EndInit();
                return new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Center };
            }
            catch { return null; }
        }

        private void ApplySelectedTheme()
        {
            string file = GetThemeFile();
            string selectedKey = _selectedThemeKey;
            if (!File.Exists(file)) { SetStatus("Theme file not found: " + file, "error"); return; }
            if (_applyingTheme) return;
            _applyingTheme = true;
            _btnFooterApply.IsEnabled = false;
            _btnFooterReset.IsEnabled = false;
            SetStatus("Applying theme…", "pending");
            Task.Run(() =>
            {
                try
                {
                    bool useDarkWin32 = selectedKey != "stock" && selectedKey != "neo_light";
                    string detail;
                    bool ok = ThemeApplier.ApplyThemeSilently(file, useDarkWin32, out detail);
                    Dispatcher.Invoke(() =>
                    {
                        if (ok) _savedThemeKey = selectedKey;
                        if (_activeTab == 1)
                        {
                            if (!ok) SetStatus(detail, "error");
                            else SetStatus(_selectedThemeKey == selectedKey ? "Theme applied" : "Preview",
                                _selectedThemeKey == selectedKey ? "ok" : "pending");
                        }
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (_activeTab == 1) SetStatus("Theme apply failed: " + ex.Message, "error");
                    });
                }
                finally
                {
                    Dispatcher.Invoke(() =>
                    {
                        _applyingTheme = false;
                        _btnFooterReset.IsEnabled = true;
                        if (_activeTab == 1) _btnFooterApply.IsEnabled = _selectedThemeKey != _savedThemeKey;
                    });
                }
            });
        }

        // =====================================================================
        // TAB 3: TYPOGRAPHY (BUNDLED MANROPE + INTER + SIGN-OUT PROMPT)
        // =====================================================================
        private UIElement BuildTypographyTab()
        {
            StackPanel body;
            var sv = MakeSettingsPageShell(
                "Personalization",
                "Typography",
                "Choose a Windows interface font. Sign out to apply it across Windows.",
                out body);

            _selectedFont = Diagnostics.Scan().ActiveFont ?? "Manrope";

            StackPanel specimen;
            var preview = MakeGroupedCardContainer(out specimen);
            specimen.Margin = new Thickness(20, 16, 20, 16);
            _fontPreviewBig = new TextBlock
            {
                Text = "Aa Bb Cc", FontSize = 28, FontWeight = FontWeights.SemiBold
            };
            _fontPreviewBody = new TextBlock
            {
                Text = "The quick brown fox jumps over the lazy dog.",
                FontSize = 14, FontWeight = FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            };
            _fontPreviewNums = new TextBlock
            {
                Text = "0123456789", FontSize = 12, FontWeight = FontWeights.Normal,
                Margin = new Thickness(0, 4, 0, 0)
            };
            _fontPreviewBig.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            _fontPreviewBody.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            _fontPreviewNums.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            specimen.Children.Add(_fontPreviewBig);
            specimen.Children.Add(_fontPreviewBody);
            specimen.Children.Add(_fontPreviewNums);
            body.Children.Add(preview);

            body.Children.Add(MakeGroupHeading("Choose your font"));
            StackPanel rows;
            body.Children.Add(MakeGroupedCardContainer(out rows));

            var fontList = new List<Tuple<string, string, string>>
            {
                Tuple.Create("Manrope",                "Manrope",           "Modern geometric typeface (bundled)"),
                Tuple.Create("Inter",                  "Inter",             "Clean neo-grotesque interface typeface (bundled)"),
                Tuple.Create("Segoe UI",               "Segoe UI",          "Classic Windows interface"),
                Tuple.Create("Segoe UI Variable Text", "Segoe UI Variable", "Modern Fluent typeface"),
                Tuple.Create("Bahnschrift",            "Bahnschrift",       "Condensed technical style")
            };
            if (_resolvedSfProName != null)
            {
                fontList.Insert(2, Tuple.Create(_resolvedSfProName, "SF Pro", "Apple interface typeface (installed)"));
            }

            for (int i = 0; i < fontList.Count; i++)
            {
                var f = fontList[i];
                string face = f.Item1;
                bool isCur = _selectedFont.Equals(face, StringComparison.OrdinalIgnoreCase) ||
                             (f.Item2 == "SF Pro" && _selectedFont.StartsWith("SF Pro", StringComparison.OrdinalIgnoreCase));
                rows.Children.Add(MakeGroupedRadioOption("W11Font", null, "Aa", face, f.Item2, f.Item3, isCur, true, () =>
                {
                    _selectedFont = face;
                    UpdateFontPreview(true);
                }));
                if (i < fontList.Count - 1) rows.Children.Add(MakeHairline());
            }

            UpdateFontPreview(false);
            return sv;
        }

        private static FontFamily GetPreviewFont(string name)
        {
            if (name.Equals("Manrope", StringComparison.OrdinalIgnoreCase)) return AppFont;
            if (name.Equals("Inter", StringComparison.OrdinalIgnoreCase)) return InterFont;
            return new FontFamily(name + ", Segoe UI");
        }

        private void UpdateFontPreview(bool markPending)
        {
            if (_fontPreviewBig == null) return;
            var ff = GetPreviewFont(_selectedFont);
            _fontPreviewBig.FontFamily = ff;
            _fontPreviewNums.FontFamily = ff;
            _fontPreviewBody.FontFamily = ff;

            if (markPending) SetStatus("Unsaved changes", "pending");
        }

        private void ApplyFontConfig(string faceName)
        {
            try
            {
                bool useLarge = faceName.Equals("Manrope", StringComparison.OrdinalIgnoreCase) ||
                                faceName.Equals("Inter", StringComparison.OrdinalIgnoreCase);
                int height = useLarge ? -13 : -12;
                byte[] lf = new byte[92];
                Array.Copy(BitConverter.GetBytes(height), 0, lf, 0, 4);
                Array.Copy(BitConverter.GetBytes(400), 0, lf, 16, 4);
                lf[23] = 1;
                lf[26] = 5;
                byte[] nameBytes = Encoding.Unicode.GetBytes(faceName);
                Array.Copy(nameBytes, 0, lf, 28, Math.Min(nameBytes.Length, 62));

                string[] metrics = { "CaptionFont", "IconFont", "MenuFont", "MessageFont", "SmCaptionFont", "StatusFont" };
                using (var wm = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics", true))
                {
                    if (wm != null)
                        foreach (string m in metrics) wm.SetValue(m, lf, RegistryValueKind.Binary);
                }
                using (var fs = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes", true))
                {
                    if (fs != null)
                    {
                        fs.SetValue("MS Shell Dlg", faceName);
                        fs.SetValue("MS Shell Dlg 2", faceName);
                    }
                }

                SetStatus("Applied " + faceName + " — sign out to see the new font across Windows.");

                var res = MessageBox.Show(
                    "Font changed to \"" + faceName + "\".\n\nSign out of Windows now to see the new font across your desktop and apps (no PC restart needed)?",
                    "Sign Out to Apply Font",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = "/l", UseShellExecute = false, CreateNoWindow = true });
                }
            }
            catch (Exception ex) { SetStatus("Failed to apply font: " + ex.Message, "error"); }
        }

        // =====================================================================
        // TAB 4: CURSORS
        // =====================================================================
        private UIElement BuildCursorsTab()
        {
            StackPanel body;
            var sv = MakeSettingsPageShell(
                "Personalization",
                "Cursors",
                "Switch between Rectify11 Dark, Rectify11 Light, or Windows 11 default pointers immediately.",
                out body);

            string curScheme = "";
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")) curScheme = k != null ? Convert.ToString(k.GetValue("")) : ""; } catch { }
            _selectedCursor = curScheme.IndexOf("Dark", StringComparison.OrdinalIgnoreCase) >= 0 ? "dark"
                            : (curScheme.IndexOf("Rectified", StringComparison.OrdinalIgnoreCase) >= 0 ? "light" : "stock");

            var curRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _curPreviewArrow = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 4,2 L 4,34 L 12,26 L 18,38 L 22,36 L 16,24 L 27,24 Z"),
                Width = 48,
                Height = 60,
                Stretch = Stretch.Uniform,
                StrokeThickness = 2,
                StrokeLineJoin = PenLineJoin.Round,
                Margin = new Thickness(0, 0, 42, 0),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 3, Opacity = 0.5 }
            };
            _curPreviewBeam = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 4,4 L 16,4 M 10,4 L 10,36 M 4,36 L 16,36"),
                Width = 26,
                Height = 50,
                Stretch = Stretch.Uniform,
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            curRow.Children.Add(_curPreviewArrow);
            curRow.Children.Add(_curPreviewBeam);
            body.Children.Add(MakeWideHeroBanner(curRow, 156));

            body.Children.Add(MakeGroupHeading("Choose your cursor scheme"));
            StackPanel rows;
            body.Children.Add(MakeGroupedCardContainer(out rows));

            bool hasDark  = Directory.Exists(@"C:\Windows\Cursors\WindowsRectifiedDark");
            bool hasLight = Directory.Exists(@"C:\Windows\Cursors\WindowsRectified");

            rows.Children.Add(MakeGroupedRadioOption("W11Cur", "\uE8B0", null, null, "Rectify11 Dark",  "Matte dark Fluent pointers with crisp white edge", _selectedCursor == "dark",  hasDark,  () => { _selectedCursor = "dark";  UpdateCursorPreview(true); }));
            rows.Children.Add(MakeHairline());
            rows.Children.Add(MakeGroupedRadioOption("W11Cur", "\uE8B0", null, null, "Rectify11 Light", "Clean light Fluent pointers with subtle dark edge", _selectedCursor == "light", hasLight, () => { _selectedCursor = "light"; UpdateCursorPreview(true); }));
            rows.Children.Add(MakeHairline());
            rows.Children.Add(MakeGroupedRadioOption("W11Cur", "\uE770", null, null, "Windows Default", "Restore stock Microsoft Aero cursors",             _selectedCursor == "stock", true,     () => { _selectedCursor = "stock"; UpdateCursorPreview(true); }));

            UpdateCursorPreview(false);
            return sv;
        }

        private void UpdateCursorPreview(bool markPending)
        {
            if (_curPreviewArrow == null) return;
            if (_selectedCursor == "dark")
            {
                _curPreviewArrow.Fill = Brush("#141414");
                _curPreviewArrow.Stroke = Brush("#F4F4F4");
                _curPreviewBeam.Stroke = Brush("#F4F4F4");
            }
            else if (_selectedCursor == "light")
            {
                _curPreviewArrow.Fill = Brush("#F5F5F5");
                _curPreviewArrow.Stroke = Brush("#222222");
                _curPreviewBeam.Stroke = Brush("#E0E0E0");
            }
            else
            {
                _curPreviewArrow.Fill = Brush("#FFFFFF");
                _curPreviewArrow.Stroke = Brush("#000000");
                _curPreviewBeam.Stroke = Brush("#FFFFFF");
            }
            if (markPending) SetStatus("Unsaved changes", "pending");
        }

        private void ApplyCursorScheme(string scheme)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (k == null) return;
                    if (scheme == "stock")
                    {
                        k.SetValue("", "Windows Default");
                        k.SetValue("Scheme Source", 2, RegistryValueKind.DWord);
                        string[] keys = { "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No", "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Person", "Pin" };
                        foreach (string name in keys) k.SetValue(name, "");
                    }
                    else
                    {
                        string dir = scheme == "dark" ? @"%SystemRoot%\Cursors\WindowsRectifiedDark" : @"%SystemRoot%\Cursors\WindowsRectified";
                        k.SetValue("", scheme == "dark" ? "Windows Rectified Dark" : "Windows Rectified");
                        k.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                        k.SetValue("Arrow",       dir + @"\arrow.cur",    RegistryValueKind.ExpandString);
                        k.SetValue("Help",        dir + @"\helpsel.cur",  RegistryValueKind.ExpandString);
                        k.SetValue("AppStarting", dir + @"\working.ani",  RegistryValueKind.ExpandString);
                        k.SetValue("Wait",        dir + @"\busy.ani",     RegistryValueKind.ExpandString);
                        k.SetValue("Crosshair",   dir + @"\cross.cur",    RegistryValueKind.ExpandString);
                        k.SetValue("IBeam",       dir + @"\ibeam.cur",    RegistryValueKind.ExpandString);
                        k.SetValue("NWPen",       dir + @"\pen.cur",      RegistryValueKind.ExpandString);
                        k.SetValue("No",          dir + @"\unavail.cur",  RegistryValueKind.ExpandString);
                        k.SetValue("SizeNS",      dir + @"\ns.cur",       RegistryValueKind.ExpandString);
                        k.SetValue("SizeWE",      dir + @"\ew.cur",       RegistryValueKind.ExpandString);
                        k.SetValue("SizeNWSE",    dir + @"\nwse.cur",     RegistryValueKind.ExpandString);
                        k.SetValue("SizeNESW",    dir + @"\nesw.cur",     RegistryValueKind.ExpandString);
                        k.SetValue("SizeAll",     dir + @"\move.cur",     RegistryValueKind.ExpandString);
                        k.SetValue("UpArrow",     dir + @"\up.cur",       RegistryValueKind.ExpandString);
                        k.SetValue("Hand",        dir + @"\link.cur",     RegistryValueKind.ExpandString);
                        k.SetValue("Person",      dir + @"\person.cur",   RegistryValueKind.ExpandString);
                        k.SetValue("Pin",         dir + @"\pin.cur",      RegistryValueKind.ExpandString);
                    }
                }
                SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                SetStatus("Applied cursor scheme.");
            }
            catch (Exception ex) { SetStatus("Failed to apply cursors: " + ex.Message, "error"); }
        }

        // =====================================================================
        // TAB 5: TWEAKS & FIXES
        // =====================================================================
        private UIElement BuildTweaksTab()
        {
            StackPanel body;
            var sv = MakeSettingsPageShell(
                "System",
                "Tweaks & Fixes",
                "Manage Windows styling fixes and Windhawk tools.",
                out body);

            StackPanel rows;
            body.Children.Add(MakeGroupedCardContainer(out rows));

            AddWhToggleRow(rows, "\uE7F4", "windows-11-taskbar-styler",       "Seamless Translucent Taskbar",          "Full-width frosted dark Windows 11 taskbar", true);
            AddWhToggleRow(rows, "\uE8B7", "windows-11-file-explorer-styler", "File Explorer MicaBar",                 "Modern translucent Mica titlebar & command bar in Explorer", true);
            var moreFixes = new System.Windows.Controls.Primitives.ToggleButton
            {
                Content = "More fixes",
                Style = (Style)Resources["W11Disclosure"]
            };
            var extraFixes = new StackPanel { Visibility = Visibility.Collapsed };
            extraFixes.Children.Add(MakeHairline());
            moreFixes.Checked += (s, e) => extraFixes.Visibility = Visibility.Visible;
            moreFixes.Unchecked += (s, e) => extraFixes.Visibility = Visibility.Collapsed;
            rows.Children.Add(moreFixes);
            rows.Children.Add(extraFixes);
            rows.Children.Add(MakeHairline());
            AddWhToggleRow(extraFixes, "\uE90F", "local@r11-mica-textfix",          "White Installers & Shut Down Banner Fix","Fixes white setup wizards, checkboxes, menus & Shut Down Windows logo", true);
            AddWhToggleRow(extraFixes, "\uE774", "local@r11-browser-fix",           "Browser Form Field Fix",                "Fixes dark inputs with black text in Edge, Chrome & Firefox", true);
            AddWhToggleRow(extraFixes, "\uE8FD", "local@r11-listfix",               "Legacy Dark List Selection Fix",        "Darkens bright pale-blue selected list rows in legacy Win32 apps", true);
            AddWhToggleRow(extraFixes, "\uE737", "local@r11-dark-titlebar",         "Elevated Dark Titlebars",               "Darkens Admin dialogs, Regedit, MMC & uninstallers", true);
            AddWhToggleRow(extraFixes, "\uE767", "logon-logoff-shutdown-sounds",    "Logon, Logoff & Shutdown Sounds",       "Plays Rectify11 startup, logon, logoff & shutdown audio cues", false);

            bool hasWhUi = HasWindhawkUi();
            bool showTray = hasWhUi && ReadWhHideTray() == 0;
            var trayCb = new CheckBox { Style = (Style)Resources["W11Toggle"], IsChecked = showTray, IsEnabled = hasWhUi };
            trayCb.Checked   += (s, e) => { WriteWhHideTray(0); SetStatus("Windhawk tray icon enabled — takes effect after restarting your PC."); };
            trayCb.Unchecked += (s, e) => { WriteWhHideTray(1); SetStatus("Windhawk tray icon hidden — takes effect after restarting your PC."); };
            var trayRow = MakeGroupedControlRow(
                "\uE91C",
                "Show Windhawk Icon in System Tray",
                hasWhUi
                    ? "Keep the Windhawk icon visible in your taskbar tray"
                    : "Not available in lightweight headless mode (manage mods above)",
                trayCb);
            if (!hasWhUi) trayRow.Opacity = 0.55;
            rows.Children.Add(trayRow);

            if (Directory.Exists(@"C:\Windows\Media\Rectified"))
            {
                body.Children.Add(MakeGroupHeading("Sound scheme"));
                StackPanel sndRows;
                body.Children.Add(MakeGroupedCardContainer(out sndRows));
                var cbSounds = new ComboBox { Style = (Style)Resources["W11Combo"] };
                cbSounds.Items.Add("Rectified Dark");
                cbSounds.Items.Add("Rectified");
                cbSounds.Items.Add("Windows Default");
                string curScheme = ReadActiveSoundScheme();
                cbSounds.SelectedIndex = curScheme.Equals("RectiDark", StringComparison.OrdinalIgnoreCase) ? 0
                                       : curScheme.Equals("Recti0", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                cbSounds.SelectionChanged += (s, e) =>
                {
                    string[] map = { "RectiDark", "Recti0", ".Default" };
                    if (cbSounds.SelectedIndex >= 0) ApplySoundScheme(map[cbSounds.SelectedIndex]);
                };
                sndRows.Children.Add(MakeGroupedControlRow("\uE767", "Windows sound scheme", "Switch live between Rectified Dark, Rectified, or stock Windows sounds", cbSounds));
            }

            body.Children.Add(MakeGroupHeading("Tools"));
            var btnRow = new WrapPanel();
            var btnWh = new Button
            {
                Content = "Open Windhawk",
                Style = (Style)Resources["W11StdBtn"],
                Margin = new Thickness(0, 0, 10, 6),
                IsEnabled = hasWhUi,
                ToolTip = hasWhUi ? "Open Windhawk UI" : "Windhawk runs headless in this offline build (manage mods above)"
            };
            btnWh.Click += (s, e) =>
            {
                if (!HasWindhawkUi())
                {
                    SetStatus("Windhawk runs headless in this offline build — manage mods in Tweaks & Fixes.", "pending");
                    return;
                }
                string exe = IsStandardWindhawk() ? StdWhExe : System.IO.Path.Combine(WhDir, "windhawk.exe");
                if (File.Exists(exe)) Process.Start(exe);
                else SetStatus("Windhawk executable not found.", "error");
            };
            btnRow.Children.Add(btnWh);
            var restartExplorer = new Button
            {
                Content = "Restart Explorer",
                Style = (Style)Resources["W11StdBtn"],
                Margin = new Thickness(0, 0, 10, 6)
            };
            restartExplorer.Click += (s, e) => RestartExplorerAsync();
            btnRow.Children.Add(restartExplorer);
            body.Children.Add(btnRow);

            return sv;
        }

        private void AddWhToggleRow(StackPanel parent, string glyph, string modId, string title, string desc, bool addDivider)
        {
            bool useStd = IsStandardWindhawk();
            string iniPath = System.IO.Path.Combine(WhDir, @"AppData\Engine\Mods\" + modId + ".ini");
            string regPath = @"SOFTWARE\Windhawk\Engine\Mods\" + modId;
            bool exists = useStd ? RegistryKeyExistsHklm(regPath) : File.Exists(iniPath);
            bool enabled = exists && (useStd ? (ReadRegDisabled(regPath) == 0) : (ReadIniDisabled(iniPath) == 0));

            var cb = new CheckBox { Style = (Style)Resources["W11Toggle"], IsChecked = enabled, IsEnabled = exists };
            cb.Checked += (s, e) =>
            {
                if (useStd) { if (WriteRegDisabled(regPath, 0)) SetStatus("Enabled " + title + "."); else SetStatus("Run Control Center as Admin to change Windhawk mods.", "error"); }
                else if (File.Exists(iniPath)) { SetIniDisabled(iniPath, 0); SetStatus("Enabled " + title + "."); }
            };
            cb.Unchecked += (s, e) =>
            {
                if (useStd) { if (WriteRegDisabled(regPath, 1)) SetStatus("Disabled " + title + "."); else SetStatus("Run Control Center as Admin to change Windhawk mods.", "error"); }
                else if (File.Exists(iniPath)) { SetIniDisabled(iniPath, 1); SetStatus("Disabled " + title + "."); }
            };

            var row = MakeGroupedControlRow(glyph, title, exists ? desc : desc + " (not installed)", cb);
            if (!exists) row.Opacity = 0.45;
            parent.Children.Add(row);
            if (addDivider) parent.Children.Add(MakeHairline());
        }

        private static bool IsStandardWindhawk()
        {
            return File.Exists(StdWhExe);
        }

        private static bool RegistryKeyExistsHklm(string subKey)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(subKey))
                    return k != null;
            }
            catch { return false; }
        }

        private static int ReadRegDisabled(string subKey)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(subKey))
                    if (k != null)
                    {
                        object v = k.GetValue("Disabled");
                        if (v != null) return Convert.ToInt32(v);
                    }
            }
            catch { }
            return 1;
        }

        private static bool WriteRegDisabled(string subKey, int val)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(subKey, true))
                {
                    if (k == null) return false;
                    k.SetValue("Disabled", val, RegistryValueKind.DWord);
                    return true;
                }
            }
            catch { return false; }
        }

        private static int ReadIniDisabled(string path)
        {
            try
            {
                var m = Regex.Match(File.ReadAllText(path), @"(?m)^Disabled=(\d+)");
                if (m.Success) return int.Parse(m.Groups[1].Value);
            }
            catch { }
            return 1;
        }

        private static void SetIniDisabled(string path, int val)
        {
            try
            {
                string txt = Regex.Replace(File.ReadAllText(path), @"(?m)^Disabled=\d+", "Disabled=" + val);
                File.WriteAllText(path, txt, Encoding.Unicode);
            }
            catch { }
        }

        private static bool HasWindhawkUi()
        {
            try
            {
                if (IsStandardWindhawk()) return true;
                string uiDir = System.IO.Path.Combine(WhDir, "UI");
                return Directory.Exists(uiDir) && Directory.EnumerateFiles(uiDir, "*.exe").Any();
            }
            catch { return false; }
        }

        private static int ReadWhHideTray()
        {
            try
            {
                if (IsStandardWindhawk())
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Windhawk\Settings"))
                        if (k != null)
                        {
                            object v = k.GetValue("HideTrayIcon");
                            if (v != null) return Convert.ToInt32(v);
                        }
                    return 0;
                }
                string p = System.IO.Path.Combine(WhDir, @"AppData\settings.ini");
                if (File.Exists(p))
                {
                    var m = Regex.Match(File.ReadAllText(p), @"(?m)^HideTrayIcon=(\d+)");
                    if (m.Success) return int.Parse(m.Groups[1].Value);
                }
            }
            catch { }
            return 1;
        }

        private static void WriteWhHideTray(int val)
        {
            try
            {
                if (IsStandardWindhawk())
                {
                    using (var k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Windhawk\Settings"))
                        if (k != null) k.SetValue("HideTrayIcon", val, RegistryValueKind.DWord);
                    return;
                }
                string p = System.IO.Path.Combine(WhDir, @"AppData\settings.ini");
                if (!File.Exists(p)) return;
                string txt = File.ReadAllText(p);
                if (Regex.IsMatch(txt, @"(?m)^HideTrayIcon=\d+"))
                    txt = Regex.Replace(txt, @"(?m)^HideTrayIcon=\d+", "HideTrayIcon=" + val);
                else
                    txt += Environment.NewLine + "HideTrayIcon=" + val;
                File.WriteAllText(p, txt, Encoding.Unicode);
            }
            catch { }
        }

        private static string ReadActiveSoundScheme()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"AppEvents\Schemes"))
                    return k != null ? Convert.ToString(k.GetValue("")) ?? ".Default" : ".Default";
            }
            catch { return ".Default"; }
        }

        private void ApplySoundScheme(string schemeKey)
        {
            try
            {
                using (var apps = Registry.CurrentUser.OpenSubKey(@"AppEvents\Schemes\Apps\.Default", true))
                {
                    if (apps != null)
                    {
                        foreach (string evName in apps.GetSubKeyNames())
                        {
                            using (var evKey = apps.OpenSubKey(evName, true))
                            {
                                if (evKey == null) continue;
                                using (var srcKey = evKey.OpenSubKey(schemeKey))
                                {
                                    if (srcKey == null) continue;
                                    string val = Convert.ToString(srcKey.GetValue("")) ?? "";
                                    using (var curKey = evKey.CreateSubKey(".Current"))
                                    {
                                        if (curKey != null) curKey.SetValue("", val);
                                    }
                                }
                            }
                        }
                    }
                }
                using (var s = Registry.CurrentUser.OpenSubKey(@"AppEvents\Schemes", true))
                {
                    if (s != null) s.SetValue("", schemeKey);
                }
                string label = schemeKey == "RectiDark" ? "Rectified Dark" : (schemeKey == "Recti0" ? "Rectified" : "Windows Default");
                SetStatus("Applied sound scheme: " + label);
            }
            catch (Exception ex) { SetStatus("Failed to switch sound scheme: " + ex.Message, "error"); }
        }

        private void RestartExplorerAsync(string doneMsg = "Explorer restarted.")
        {
            SetStatus("Restarting Windows Explorer...", "pending");
            Task.Run(() =>
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName("SearchHost")) { try { p.Kill(); } catch { } }
                    foreach (var p in Process.GetProcessesByName("explorer")) { try { p.Kill(); } catch { } }
                    Thread.Sleep(1500);
                    if (Process.GetProcessesByName("explorer").Length == 0) Process.Start("explorer.exe");
                    SetStatus(doneMsg);
                }
                catch (Exception ex) { SetStatus("Explorer restart failed: " + ex.Message, "error"); }
            });
        }

        // =====================================================================
        // TAB 6: UNINSTALL
        // =====================================================================
        private UIElement BuildUninstallTab()
        {
            StackPanel body;
            var sv = MakeSettingsPageShell(
                "System",
                "Uninstall",
                "Remove Rectify11 Neo and restore stock Windows 11 defaults.",
                out body);

            body.Children.Add(MakeGroupHeading("What will be removed"));
            StackPanel infoRows;
            body.Children.Add(MakeGroupedCardContainer(out infoRows));

            var summaryText = new TextBlock
            {
                Text = "• Disables Windhawk and removes startup tasks\n" +
                       "• Unregisters Acrylic context menu (Nilesoft Shell)\n" +
                       "• Deletes C:\\ProgramData\\Rectify11Neo, helper DLLs & Manrope fonts\n" +
                       "• Removes custom dark themes, cursors, wallpaper & shortcuts\n" +
                       "• Restores stock Windows 11 Light theme, Bloom wallpaper, cursors & Segoe UI",
                FontSize = 13,
                LineHeight = 23,
                Margin = new Thickness(16, 14, 16, 14),
                TextWrapping = TextWrapping.Wrap
            };
            summaryText.SetResourceReference(TextBlock.ForegroundProperty, "W11Text");
            infoRows.Children.Add(summaryText);

            body.Children.Add(MakeGroupHeading("Options"));
            StackPanel optRows;
            body.Children.Add(MakeGroupedCardContainer(out optRows));

            _ccUninstallAppsToggle = new CheckBox
            {
                Style = (Style)Resources["W11Toggle"],
                IsChecked = true
            };
            optRows.Children.Add(MakeGroupedControlRow(
                "\uE74D",
                "Also uninstall helper apps",
                "Remove MicaForEveryone and SecureUxTheme 4.0 as well",
                _ccUninstallAppsToggle));

            var note = new TextBlock
            {
                Text = "Control Center will close automatically while uninstall runs so all files can be deleted cleanly. A restart is recommended once complete.",
                FontSize = 12,
                LineHeight = 18,
                Margin = new Thickness(0, 14, 0, 14),
                TextWrapping = TextWrapping.Wrap
            };
            note.SetResourceReference(TextBlock.ForegroundProperty, "W11TextSec");
            body.Children.Add(note);

            var actionRow = new StackPanel { Orientation = Orientation.Horizontal };
            var uninstallBtn = new Button
            {
                Content = "Uninstall everything",
                Style = (Style)Resources["W11AccentBtn"],
                Background = Brush("#C42B1C"),
                Foreground = Brushes.White
            };
            uninstallBtn.Click += (s, e) => TriggerUninstallEverything();
            actionRow.Children.Add(uninstallBtn);
            body.Children.Add(actionRow);

            return sv;
        }

        private string ResolveUninstallScriptsDir()
        {
            string installed = @"C:\ProgramData\Rectify11Neo\Scripts";
            if (File.Exists(System.IO.Path.Combine(installed, "Uninstall-Rectify11Neo.ps1")))
                return installed;

            string exeDir = System.IO.Path.GetDirectoryName(PayloadExtractor.GetSelfExePath()) ?? "";
            string dev = System.IO.Path.Combine(exeDir, "src", "engine");
            if (File.Exists(System.IO.Path.Combine(dev, "Uninstall-Rectify11Neo.ps1")))
                return dev;

            return null;
        }

        private void TriggerUninstallEverything()
        {
            string scriptsDir = ResolveUninstallScriptsDir();
            if (scriptsDir == null)
            {
                SetStatus("Uninstall scripts not found. Run Rectify11-Neo-Setup.exe to uninstall.", "error");
                MessageBox.Show(
                    "Uninstall scripts were not found in C:\\ProgramData\\Rectify11Neo\\Scripts.\n\nPlease run Rectify11-Neo-Setup.exe and choose Uninstall.",
                    "Rectify11 Neo Uninstall",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            bool uninstallApps = _ccUninstallAppsToggle != null && _ccUninstallAppsToggle.IsChecked == true;
            var confirm = MessageBox.Show(
                "This will remove Rectify11 Neo and restore stock Windows 11 defaults" +
                (uninstallApps ? ", including MicaForEveryone and SecureUxTheme 4.0." : ".") +
                "\n\nContinue with uninstall?",
                "Uninstall Rectify11 Neo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                string tmpDir = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(),
                    "Rectify11Neo_Uninstall_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmpDir);

                string dstUninstall = System.IO.Path.Combine(tmpDir, "Uninstall-Rectify11Neo.ps1");
                string dstFont = System.IO.Path.Combine(tmpDir, "Set-SystemFont.ps1");
                File.Copy(System.IO.Path.Combine(scriptsDir, "Uninstall-Rectify11Neo.ps1"), dstUninstall, true);
                string srcFont = System.IO.Path.Combine(scriptsDir, "Set-SystemFont.ps1");
                if (File.Exists(srcFont)) File.Copy(srcFont, dstFont, true);

                int selfPid = Process.GetCurrentProcess().Id;
                string appsArg = uninstallApps ? " -UninstallApps" : "";
                string wrapperPath = System.IO.Path.Combine(tmpDir, "run-uninstall.ps1");
                string wrapperBody = string.Format(
@"Add-Type -AssemblyName System.Windows.Forms
for ($i = 0; $i -lt 20; $i++) {{
    if (-not (Get-Process -Id {0} -ErrorAction SilentlyContinue)) {{ break }}
    Start-Sleep -Milliseconds 300
}}
Start-Sleep -Milliseconds 500
& '{1}'{2}
$exitCode = $LASTEXITCODE
if ($exitCode -eq 0) {{
    $ans = [System.Windows.Forms.MessageBox]::Show(
        'Rectify11 Neo has been completely uninstalled and stock Windows 11 defaults have been restored.`n`nRestart your PC now to finish?',
        'Rectify11 Neo Uninstalled',
        [System.Windows.Forms.MessageBoxButtons]::YesNo,
        [System.Windows.Forms.MessageBoxIcon]::Information
    )
    if ($ans -eq [System.Windows.Forms.DialogResult]::Yes) {{
        Start-Process 'shutdown.exe' -ArgumentList '/r /t 2'
    }}
}} else {{
    [System.Windows.Forms.MessageBox]::Show(
        ""Uninstall finished with exit code $exitCode. Check %TEMP%\Rectify11-Neo-Uninstall.log for details."",
        'Rectify11 Neo Uninstall',
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Warning
    ) | Out-Null
}}
Remove-Item -Path '{3}' -Recurse -Force -ErrorAction SilentlyContinue
", selfPid, dstUninstall.Replace("'", "''"), appsArg, tmpDir.Replace("'", "''"));

                File.WriteAllText(wrapperPath, wrapperBody, new UTF8Encoding(true));

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + wrapperPath + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                SetStatus("Failed to start uninstall: " + ex.Message, "error");
            }
        }

        private static BitmapImage TryLoadEmbeddedLogo()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
                {
                    if (s == null) return null;
                    var img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.StreamSource = s;
                    img.EndInit();
                    img.Freeze();
                    return img;
                }
            }
            catch { return null; }
        }
    }
}
