using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace Rectify11Neo
{
    public sealed class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        private readonly bool _previewOnly;

        // 0 = Welcome (1/5)
        // 1 = Theme (2/5)
        // 2 = Typography (3/5)
        // 3 = Components (4/5)
        // 4 = Review (5/5)
        // 5 = Uninstall Confirm
        // 6 = Progress (minimal circular ring)
        // 7 = Complete
        private int _page = 0;
        private bool _isUninstallFlow = false;
        private bool _isBusy = false;
        private bool _lastSuccess = false;
        private bool _lastWasUninstall = false;

        private SystemStatus _status;

        // Top step header & 5-segment progress bar
        private Border _stepHeaderBar;
        private TextBlock _stepTitleText;
        private TextBlock _stepRightText;
        private readonly Border[] _segments = new Border[5];

        // Page host & footer
        private readonly Grid _pageHost = new Grid();
        private readonly TranslateTransform _pageSlide = new TranslateTransform();
        private TextBlock _footerTitle;
        private TextBlock _footerSub;
        private Button _btnBack;
        private Button _btnNext;

        // Step 1: Welcome
        private RadioButton _rbModeInstall;
        private RadioButton _rbModeUninstall;

        // Step 2: Theme (All Neo themes + Keep current)
        private RadioButton _rbThemeDark;
        private RadioButton _rbThemeLight;
        private RadioButton _rbThemeBlack;
        private RadioButton _rbThemeColorized;
        private RadioButton _rbThemeNone;

        // Step 3: Typography (Bundled + Windows built-in fonts)
        private RadioButton _rbFontManrope;
        private RadioButton _rbFontInter;
        private RadioButton _rbFontSegoe;
        private RadioButton _rbFontSegoeVar;
        private RadioButton _rbFontBahnschrift;
        private RadioButton _rbFontKeep;

        // Step 4: Windhawk mode selector (Standard v2.0 Beta vs Portable 1.7.3)
        private Border _whModePanel;
        private RadioButton _rbWhStandard;
        private RadioButton _rbWhPortable;
        private CheckBox _cbWhTray;

        // Step 4: Context Menu size, layout, material & tint options (shown when Portable Nilesoft Shell is enabled)
        private Border _ctxOptionsPanel;
        private RadioButton _rbCtxThin;
        private RadioButton _rbCtxMedium;
        private RadioButton _rbCtxWide;
        private RadioButton _rbCtxBalanced;
        private RadioButton _rbCtxUltra;
        private RadioButton _rbCtxPower;
        private RadioButton _rbCtxClassic;
        private RadioButton _rbCtxAcrylic;
        private RadioButton _rbCtxBlur;
        private RadioButton _rbCtxTransparent;
        private RadioButton _rbCtxSolid;
        private RadioButton _rbTintAuto;
        private RadioButton _rbTintDark;
        private RadioButton _rbTintOled;
        private RadioButton _rbTintMidnight;
        private RadioButton _rbTintSlate;

        // Step 4: Inline Cursor & Sound scheme selectors
        private Border _cursorOptionsPanel;
        private RadioButton _rbCurDark;
        private RadioButton _rbCurLight;
        private RadioButton _rbCurDefault;
        private Border _soundOptionsPanel;
        private RadioButton _rbSndDark;
        private RadioButton _rbSndLight;
        private RadioButton _rbSndDefault;

        // Step 4: Every individual component toggle (parity with Control Center)
        private CheckBox _tgRestore;
        private CheckBox _tgSecureUx;
        private CheckBox _tgThemes;
        private CheckBox _tgIconsWh;
        private CheckBox _tgMicaBar;
        private CheckBox _tgMica;
        private CheckBox _tgDarkTitlebars;
        private CheckBox _tgNilesoft;
        private CheckBox _tgCleanCtx;
        private CheckBox _tgTaskbar;
        private CheckBox _tgExtras;
        private CheckBox _tgSounds;
        private CheckBox _tgMicaTextFix;
        private CheckBox _tgBrowserFix;
        private CheckBox _tgListFix;
        private CheckBox _tgDesktopShortcut;

        // Step 5: Redesigned clean Review screen
        private TextBlock _revThemeVal;
        private TextBlock _revFontVal;
        private TextBlock _revCompHeader;
        private WrapPanel _revCompChips;

        // Uninstall confirm
        private CheckBox _tgUninstallApps;

        // Progress screen
        private TextBlock _progTitle;
        private TextBlock _progStatus;
        private TextBox _logBox;
        private Border _logDrawer;
        private Button _toggleLogBtn;
        private RotateTransform _spinnerRotate;

        // Complete screen
        private Border _doneHalo;
        private Border _doneBadge;
        private System.Windows.Shapes.Path _doneCheckPath;
        private TextBlock _doneTitle;
        private TextBlock _doneSubtitle;
        private Button _btnReboot;

        private UIElement[] _pages;

        // Crisp 20x20 minimalist vector icon paths
        private const string IconInstall   = "M 10,3 L 10,13 M 6,9.2 L 10,13.2 L 14,9.2 M 3.5,14.5 L 3.5,16 C 3.5,16.8 4.2,17.5 5,17.5 L 15,17.5 C 15.8,17.5 16.5,16.8 16.5,16 L 16.5,14.5";
        private const string IconUninstall = "M 4.5,6.8 A 6.4,6.4 0 1 1 3.9,12.8 M 4.2,3.2 L 4.2,7 L 8,7";
        private const string IconPalette   = "M 10,2.8 C 5.8,2.8 2.8,5.8 2.8,9.8 C 2.8,13.8 5.8,16.8 9.8,16.8 C 10.9,16.8 11.7,16.1 11.7,15.1 C 11.7,14.5 11.4,14.1 11.4,13.6 C 11.4,12.9 12,12.4 12.7,12.4 L 14.2,12.4 C 15.9,12.4 17.2,11.1 17.2,9.4 C 17.2,5.6 14,2.8 10,2.8 Z";
        private const string IconFolder    = "M 2.8,5.5 C 2.8,4.6 3.5,4 4.4,4 L 7.8,4 L 9.5,5.8 L 15.6,5.8 C 16.5,5.8 17.2,6.5 17.2,7.4 L 17.2,14.6 C 17.2,15.5 16.5,16.2 15.6,16.2 L 4.4,16.2 C 3.5,16.2 2.8,15.5 2.8,14.6 Z";
        private const string IconWindow    = "M 3,5.2 C 3,4.2 3.8,3.5 4.8,3.5 L 15.2,3.5 C 16.2,3.5 17,4.2 17,5.2 L 17,14.8 C 17,15.8 16.2,16.5 15.2,16.5 L 4.8,16.5 C 3.8,16.5 3,15.8 3,14.8 Z M 3,7.5 L 17,7.5 M 9,7.5 L 9,16.5";
        private const string IconTitlebar  = "M 3,5.2 C 3,4.2 3.8,3.5 4.8,3.5 L 15.2,3.5 C 16.2,3.5 17,4.2 17,5.2 L 17,14.8 C 17,15.8 16.2,16.5 15.2,16.5 L 4.8,16.5 C 3.8,16.5 3,15.8 3,14.8 Z M 3,8 L 17,8";
        private const string IconCursor    = "M 4.5,3.5 L 16,9.2 L 10.6,11 L 8.8,16.5 Z";
        private const string IconCleanMenu = "M 4,5.5 L 16,5.5 M 4,10 L 12,10 M 4,14.5 L 10,14.5 M 13.5,12.5 L 17,16 M 17,12.5 L 13.5,16";
        private const string IconTaskbar   = "M 3,5 C 3,4 3.8,3.5 4.8,3.5 L 15.2,3.5 C 16.2,3.5 17,4 17,5 L 17,15 C 17,16 16.2,16.5 15.2,16.5 L 4.8,16.5 C 3.8,16.5 3,16 3,15 Z M 3,12.5 L 17,12.5";
        private const string IconShield    = "M 10,2.8 L 16,5.2 L 16,9.8 C 16,13.5 13.4,16.2 10,17.4 C 6.6,16.2 4,13.5 4,9.8 L 4,5.2 Z M 7.4,10 L 9.2,11.8 L 13,8";
        private const string IconKey       = "M 7.5,10 A 3.5,3.5 0 1 1 7.5,9.99 Z M 11,10 L 17,10 M 14.5,10 L 14.5,12.5 M 16.8,10 L 16.8,12";
        private const string IconMoon      = "M 15.4,12.8 A 6,6 0 1 1 8.2,4.4 A 4.7,4.7 0 0 0 15.4,12.8 Z";
        private const string IconSun       = "M 10,6.5 A 3.5,3.5 0 1 0 10,13.5 A 3.5,3.5 0 1 0 10,6.5 Z M 10,2.6 L 10,4.2 M 10,15.8 L 10,17.4 M 2.6,10 L 4.2,10 M 15.8,10 L 17.4,10 M 4.8,4.8 L 6,6 M 14,14 L 15.2,15.2 M 15.2,4.8 L 14,6 M 6,14 L 4.8,15.2";
        private const string IconOled      = "M 3.2,4.8 C 3.2,4 3.9,3.4 4.7,3.4 L 15.3,3.4 C 16.1,3.4 16.8,4 16.8,4.8 L 16.8,12.6 C 16.8,13.4 16.1,14 15.3,14 L 4.7,14 C 3.9,14 3.2,13.4 3.2,12.6 Z M 7.2,16.6 L 12.8,16.6 M 10,14 L 10,16.6";
        private const string IconSparkle   = "M 10,2.8 L 11.7,7.8 L 16.8,9.5 L 11.7,11.2 L 10,16.2 L 8.3,11.2 L 3.2,9.5 L 8.3,7.8 Z";
        private const string IconWrench    = "M 13.8,4.2 A 3.6,3.6 0 0 0 9.6,9.8 L 4.3,15.1 A 1.3,1.3 0 0 0 6.1,16.9 L 11.4,11.6 A 3.6,3.6 0 0 0 16.6,7 L 14.2,9.4 L 11.8,7 Z";
        private const string IconKeep      = "M 4.5,10 L 15.5,10 M 10,4 A 6,6 0 1 0 10,16 A 6,6 0 1 0 10,4 Z";

        public MainWindow(bool previewOnly)
        {
            _previewOnly = previewOnly;

            Title = previewOnly ? "Rectify11 Neo Setup (UI Preview)" : "Rectify11 Neo Setup";
            Width = 620;
            Height = 528;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = AppTheme.UiFont;
            Foreground = AppTheme.TextPrimary;
            Background = AppTheme.BgWhite;

            var chrome = new WindowChrome
            {
                CaptionHeight = 38,
                CornerRadius = new CornerRadius(10),
                GlassFrameThickness = new Thickness(1),
                ResizeBorderThickness = new Thickness(0),
                UseAeroCaptionButtons = false
            };
            WindowChrome.SetWindowChrome(this, chrome);

            Resources.MergedDictionaries.Add(AppTheme.Create());
            _status = Diagnostics.Scan();

            Content = BuildRootLayout();
            ShowPage(0, false);

            SourceInitialized += OnSourceInitialized;
            Closing += OnWindowClosing;
        }

        public MainWindow() : this(false) { }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int lightMode = 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref lightMode, sizeof(int));
                int round = 2;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
            }
            catch { }
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isBusy)
            {
                e.Cancel = true;
                MessageBox.Show(
                    "Setup is currently running. Please wait until it finishes.",
                    "Rectify11 Neo Setup",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        // =====================================================================
        // ROOT LAYOUT
        // =====================================================================
        private UIElement BuildRootLayout()
        {
            var outer = new Border
            {
                Background = AppTheme.BgWhite,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1)
            };

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // 1. TOP TITLEBAR (with Fluent Glass Prism icon)
            var topBar = new Grid { Background = AppTheme.BgChrome };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleLeft = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 0, 0)
            };
            var winLogo = MakeWindowsBlueLogo(16);
            winLogo.Margin = new Thickness(0, 0, 9, 0);
            winLogo.VerticalAlignment = VerticalAlignment.Center;
            titleLeft.Children.Add(winLogo);
            titleLeft.Children.Add(new TextBlock
            {
                Text = _previewOnly ? "Rectify11 Neo Setup  •  UI Preview" : "Rectify11 Neo Setup",
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2B323C")),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(titleLeft, 0);
            topBar.Children.Add(titleLeft);

            var captionBtns = new StackPanel { Orientation = Orientation.Horizontal };
            var btnMin = new Button { Content = "\uE921", Style = (Style)Resources["CaptionBtn"], ToolTip = "Minimize" };
            WindowChrome.SetIsHitTestVisibleInChrome(btnMin, true);
            btnMin.Click += (s, e) => { WindowState = WindowState.Minimized; };

            var btnClose = new Button { Content = "\uE8BB", Style = (Style)Resources["CaptionCloseBtn"], ToolTip = "Close" };
            WindowChrome.SetIsHitTestVisibleInChrome(btnClose, true);
            btnClose.Click += (s, e) => { Close(); };

            captionBtns.Children.Add(btnMin);
            captionBtns.Children.Add(btnClose);
            Grid.SetColumn(captionBtns, 1);
            topBar.Children.Add(captionBtns);

            Grid.SetRow(topBar, 0);
            root.Children.Add(topBar);

            // 2. STEP HEADER + 5-SEGMENT PROGRESS BAR
            _stepHeaderBar = new Border
            {
                Background = AppTheme.BgWhite,
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ECEEF2")),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(24, 14, 24, 14)
            };
            var shStack = new StackPanel();
            var titleRow = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            _stepTitleText = new TextBlock
            {
                Text = "Welcome",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary
            };
            _stepRightText = new TextBlock
            {
                Text = "Step 1 of 5",
                FontSize = 12.5,
                Foreground = AppTheme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_stepRightText, Dock.Right);
            titleRow.Children.Add(_stepRightText);
            titleRow.Children.Add(_stepTitleText);
            shStack.Children.Add(titleRow);

            var segGrid = new Grid();
            for (int i = 0; i < 5; i++)
            {
                segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 4) segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            }
            for (int i = 0; i < 5; i++)
            {
                _segments[i] = new Border
                {
                    Height = 3,
                    CornerRadius = new CornerRadius(1.5),
                    Background = AppTheme.SegInactive
                };
                Grid.SetColumn(_segments[i], i * 2);
                segGrid.Children.Add(_segments[i]);
            }
            shStack.Children.Add(segGrid);
            _stepHeaderBar.Child = shStack;

            Grid.SetRow(_stepHeaderBar, 1);
            root.Children.Add(_stepHeaderBar);

            // 3. PAGE HOST
            _pages = new UIElement[]
            {
                BuildPage0Welcome(),
                BuildPage1Theme(),
                BuildPage2Typography(),
                BuildPage3Components(),
                BuildPage4Review(),
                BuildPage5UninstallConfirm(),
                BuildPage6Progress(),
                BuildPage7Complete()
            };
            foreach (var p in _pages)
            {
                p.Visibility = Visibility.Collapsed;
                _pageHost.Children.Add(p);
            }
            _pageHost.RenderTransform = _pageSlide;
            _pageHost.ClipToBounds = true;
            Grid.SetRow(_pageHost, 2);
            root.Children.Add(_pageHost);

            // 4. PILL FOOTER
            var footer = BuildFooterBar();
            Grid.SetRow(footer, 3);
            root.Children.Add(footer);

            outer.Child = root;
            return outer;
        }

        private Border BuildFooterBar()
        {
            var bar = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ECEEF2")),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(24, 13, 24, 13)
            };

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _footerTitle = new TextBlock
            {
                Text = "Welcome",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary
            };
            _footerSub = new TextBlock
            {
                Text = "1 of 5",
                FontSize = 11.5,
                Foreground = AppTheme.TextSecondary,
                Margin = new Thickness(0, 1, 0, 0)
            };
            leftInfo.Children.Add(_footerTitle);
            leftInfo.Children.Add(_footerSub);
            Grid.SetColumn(leftInfo, 0);
            g.Children.Add(leftInfo);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _btnBack = new Button
            {
                Content = "Back",
                Style = (Style)Resources["SecondaryPillBtn"],
                Margin = new Thickness(0, 0, 10, 0)
            };
            _btnBack.Click += OnBackClick;

            _btnNext = new Button
            {
                Content = "Next",
                Style = (Style)Resources["PrimaryPillBtn"]
            };
            _btnNext.Click += OnNextClick;

            btnRow.Children.Add(_btnBack);
            btnRow.Children.Add(_btnNext);
            Grid.SetColumn(btnRow, 1);
            g.Children.Add(btnRow);

            bar.Child = g;
            return bar;
        }

        // =====================================================================
        // STEP 1: WELCOME (CLEAN — NO GREEN AI BADGE!)
        // =====================================================================
        private UIElement BuildPage0Welcome()
        {
            var sp = new StackPanel { Margin = new Thickness(24, 18, 24, 12) };
            sp.Children.Add(MakeSubtitle("Choose how to configure your system."));

            if (_status.HasUltraUxConflict)
            {
                sp.Children.Add(CreateBanner(
                    "UltraUXThemePatcher was detected. Please uninstall it and reboot before installing SecureUxTheme.",
                    AppTheme.WarnBg, new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3D19E")), AppTheme.WarnFg));
            }
            if (_status.HasLegacyRectify11)
            {
                sp.Children.Add(CreateBanner(
                    "Previous Rectify11 leftovers detected (" + _status.LegacyRectify11Summary + "). Setup will automatically clean and replace conflicting files during installation.",
                    AppTheme.BgInfo, AppTheme.BorderInfo, AppTheme.AccentBlue));
            }

            _rbModeInstall = new RadioButton
            {
                GroupName = "SetupMode",
                Style = (Style)Resources["CleanSelectCard"],
                IsChecked = true,
                Content = MakeCardContent(IconInstall, "Install", "Apply visual improvements, dark themes & icons.")
            };
            _rbModeInstall.Checked += (s, e) => { _isUninstallFlow = false; UpdateChrome(); };

            _rbModeUninstall = new RadioButton
            {
                GroupName = "SetupMode",
                Style = (Style)Resources["CleanSelectCard"],
                Content = MakeCardContent(IconUninstall, "Uninstall", "Remove all Rectify11 Neo files & restore Windows defaults.")
            };
            _rbModeUninstall.Checked += (s, e) => { _isUninstallFlow = true; UpdateChrome(); };

            sp.Children.Add(_rbModeInstall);
            sp.Children.Add(_rbModeUninstall);
            return sp;
        }

        // =====================================================================
        // STEP 2: THEME (ALL RECTIFY11 NEO THEMES + KEEP CURRENT)
        // =====================================================================
        private UIElement BuildPage1Theme()
        {
            var grid = new Grid { Margin = new Thickness(24, 14, 18, 8) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var sub = MakeSubtitle("Choose a visual style for Windows (you can switch anytime in Control Center).", 10);
            Grid.SetRow(sub, 0);
            grid.Children.Add(sub);

            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(0, 0, 8, 0)
            };
            var sp = new StackPanel();

            _rbThemeDark = new RadioButton
            {
                GroupName = "ThemeChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 8),
                IsChecked = true,
                Content = MakeCardContent(IconMoon, "Neo Dark", "Balanced Fluent dark visual style & Dark Bloom wallpaper.")
            };
            _rbThemeLight = new RadioButton
            {
                GroupName = "ThemeChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeCardContent(IconSun, "Neo Light", "Clean light visual style & Light Bloom wallpaper.")
            };
            _rbThemeBlack = new RadioButton
            {
                GroupName = "ThemeChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeCardContent(IconOled, "Neo Black (OLED)", "Pure black surfaces tailored for OLED displays.")
            };
            _rbThemeColorized = new RadioButton
            {
                GroupName = "ThemeChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeCardContent(IconPalette, "Dark Colorized", "Dark visual style that follows your Windows accent color.")
            };
            _rbThemeNone = new RadioButton
            {
                GroupName = "ThemeChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 2),
                Content = MakeCardContent(IconKeep, "Keep current", "Preserve your existing Windows theme.")
            };

            sp.Children.Add(_rbThemeDark);
            sp.Children.Add(_rbThemeLight);
            sp.Children.Add(_rbThemeBlack);
            sp.Children.Add(_rbThemeColorized);
            sp.Children.Add(_rbThemeNone);

            sv.Content = sp;
            Grid.SetRow(sv, 1);
            grid.Children.Add(sv);
            return grid;
        }

        // =====================================================================
        // STEP 3: TYPOGRAPHY (BUNDLED + WINDOWS BUILT-IN FONTS)
        // =====================================================================
        private UIElement BuildPage2Typography()
        {
            var grid = new Grid { Margin = new Thickness(24, 14, 18, 8) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var sub = MakeSubtitle("Choose a font for your system interface.", 10);
            Grid.SetRow(sub, 0);
            grid.Children.Add(sub);

            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(0, 0, 8, 0)
            };
            var sp = new StackPanel();

            _rbFontManrope = new RadioButton
            {
                GroupName = "FontChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 8),
                IsChecked = true,
                Content = MakeFontCardContent("Manrope", "Manrope", "Modern geometric typeface (bundled)")
            };
            _rbFontInter = new RadioButton
            {
                GroupName = "FontChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeFontCardContent("Inter", "Inter", "Clean neo-grotesque interface font (bundled)")
            };
            _rbFontSegoe = new RadioButton
            {
                GroupName = "FontChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeFontCardContent("Segoe UI", "Segoe UI", "Classic Windows typography")
            };
            _rbFontSegoeVar = new RadioButton
            {
                GroupName = "FontChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeFontCardContent("Segoe UI Variable Text", "Segoe UI Variable", "Modern Fluent Windows 11 typeface")
            };
            _rbFontBahnschrift = new RadioButton
            {
                GroupName = "FontChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Content = MakeFontCardContent("Bahnschrift", "Bahnschrift", "Condensed technical geometric style")
            };
            _rbFontKeep = new RadioButton
            {
                GroupName = "FontChoice",
                Style = (Style)Resources["CleanSelectCard"],
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 2),
                Content = MakeFontCardContent("Segoe UI", "Keep current", "Preserve your existing system font")
            };

            sp.Children.Add(_rbFontManrope);
            sp.Children.Add(_rbFontInter);
            sp.Children.Add(_rbFontSegoe);
            sp.Children.Add(_rbFontSegoeVar);
            sp.Children.Add(_rbFontBahnschrift);
            sp.Children.Add(_rbFontKeep);

            sv.Content = sp;
            Grid.SetRow(sv, 1);
            grid.Children.Add(sv);
            return grid;
        }

        // =====================================================================
        // STEP 4: COMPONENTS (ALL INDIVIDUAL COMPONENTS TRANSPARENTLY LISTED!)
        // =====================================================================
        private UIElement BuildPage3Components()
        {
            var grid = new Grid { Margin = new Thickness(24, 16, 18, 8) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var sub = MakeSubtitle("Enable only the improvements you need.", 8);
            Grid.SetRow(sub, 0);
            grid.Children.Add(sub);

            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(0, 0, 8, 0)
            };
            var list = new StackPanel();

            list.Children.Add(MakeToggleRow(IconShield,    "System Restore Point",            "Create a Windows recovery point before making changes", true, out _tgRestore));
            list.Children.Add(MakeToggleRow(IconKey,       "SecureUxTheme 4.0",               "Enable signed dark visual style support in memory", true, out _tgSecureUx));
            list.Children.Add(MakeToggleRow(IconPalette,   "Dark Themes & Wallpaper",         "Rectify11 Neo Dark styles & img19.png wallpaper", true, out _tgThemes));
            list.Children.Add(MakeToggleRow(IconFolder,    "Windhawk & Patched Icons",        "Patched Explorer icons, MicaBar & Dark Control Panel", true, out _tgIconsWh));

            // Inline Windhawk installation mode selector (Standard 2.0 Beta vs Portable 1.7.3)
            _whModePanel = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(32, 6, 4, 8)
            };
            var whStack = new StackPanel();
            var whRow = new DockPanel();
            var whLbl = new TextBlock { Text = "Windhawk", FontSize = 11.8, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.TextSecondary, Width = 82, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(whLbl, Dock.Left);
            whRow.Children.Add(whLbl);
            var whPills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbWhStandard = new RadioButton { GroupName = "WhMode", Style = (Style)Resources["SegmentedPill"], Content = "Standard (v2.0 Beta)", IsChecked = true };
            _rbWhPortable = new RadioButton { GroupName = "WhMode", Style = (Style)Resources["SegmentedPill"], Content = "Portable (Offline 1.7.3)" };
            whPills.Children.Add(_rbWhStandard);
            whPills.Children.Add(_rbWhPortable);
            whRow.Children.Add(whPills);
            whStack.Children.Add(whRow);
            _cbWhTray = new CheckBox
            {
                Content = "Show Windhawk icon in system tray (full UI & Ctrl+Win+W toolkit)",
                FontSize = 11.5,
                Foreground = AppTheme.TextSecondary,
                IsChecked = true,
                Margin = new Thickness(82, 6, 0, 0)
            };
            _rbWhStandard.Checked += (s, e) => { _cbWhTray.IsEnabled = true; _cbWhTray.Opacity = 1.0; };
            _rbWhPortable.Checked += (s, e) => { _cbWhTray.IsEnabled = false; _cbWhTray.Opacity = 0.5; };
            whStack.Children.Add(_cbWhTray);
            _whModePanel.Child = whStack;
            list.Children.Add(_whModePanel);
            _tgIconsWh.Checked   += (s, e) => { _whModePanel.Visibility = Visibility.Visible; };
            _tgIconsWh.Unchecked += (s, e) => { _whModePanel.Visibility = Visibility.Collapsed; };
            list.Children.Add(MakeToggleRow(IconWindow,    "MicaForEveryone 2.0",             "Dark Win32 titlebars and Mica window backdrops", true, out _tgMica));
            list.Children.Add(MakeToggleRow(IconTitlebar,  "Elevated Dark Titlebars",         "Darken white titlebars on Admin dialogs & uninstallers", true, out _tgDarkTitlebars));
            list.Children.Add(MakeToggleRow(IconCursor,    "Portable Nilesoft Shell",         "Modern Acrylic right-click context menu", true, out _tgNilesoft));

            // Inline Context Menu Size (Thin / Medium / Wide) & Layout selector under Portable Nilesoft Shell
            _ctxOptionsPanel = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(32, 6, 4, 8)
            };
            var ctxStack = new StackPanel();

            var sizeRow = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            var sizeLbl = new TextBlock
            {
                Text = "Menu size",
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextSecondary,
                Width = 82,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(sizeLbl, Dock.Left);
            sizeRow.Children.Add(sizeLbl);
            var sizePills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbCtxThin   = new RadioButton { GroupName = "CtxSize", Style = (Style)Resources["SegmentedPill"], Content = "Thin (Compact)" };
            _rbCtxMedium = new RadioButton { GroupName = "CtxSize", Style = (Style)Resources["SegmentedPill"], Content = "Medium" };
            _rbCtxWide   = new RadioButton { GroupName = "CtxSize", Style = (Style)Resources["SegmentedPill"], Content = "Wide", IsChecked = true };
            sizePills.Children.Add(_rbCtxThin);
            sizePills.Children.Add(_rbCtxMedium);
            sizePills.Children.Add(_rbCtxWide);
            sizeRow.Children.Add(sizePills);
            ctxStack.Children.Add(sizeRow);

            var presetRow = new DockPanel();
            var presetLbl = new TextBlock
            {
                Text = "Menu layout",
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextSecondary,
                Width = 82,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(presetLbl, Dock.Left);
            presetRow.Children.Add(presetLbl);
            var presetPills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbCtxBalanced = new RadioButton { GroupName = "CtxPreset", Style = (Style)Resources["SegmentedPill"], Content = "Balanced", IsChecked = true };
            _rbCtxUltra    = new RadioButton { GroupName = "CtxPreset", Style = (Style)Resources["SegmentedPill"], Content = "Ultra-Minimal" };
            _rbCtxPower    = new RadioButton { GroupName = "CtxPreset", Style = (Style)Resources["SegmentedPill"], Content = "Power User" };
            _rbCtxClassic  = new RadioButton { GroupName = "CtxPreset", Style = (Style)Resources["SegmentedPill"], Content = "Classic" };
            presetPills.Children.Add(_rbCtxBalanced);
            presetPills.Children.Add(_rbCtxUltra);
            presetPills.Children.Add(_rbCtxPower);
            presetPills.Children.Add(_rbCtxClassic);
            presetRow.Children.Add(presetPills);
            ctxStack.Children.Add(presetRow);

            var matRow = new DockPanel { Margin = new Thickness(0, 7, 0, 7) };
            var matLbl = new TextBlock
            {
                Text = "Material",
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextSecondary,
                Width = 82,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(matLbl, Dock.Left);
            matRow.Children.Add(matLbl);
            var matPills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbCtxAcrylic     = new RadioButton { GroupName = "CtxMat", Style = (Style)Resources["SegmentedPill"], Content = "Acrylic", IsChecked = true };
            _rbCtxBlur        = new RadioButton { GroupName = "CtxMat", Style = (Style)Resources["SegmentedPill"], Content = "Blur" };
            _rbCtxTransparent = new RadioButton { GroupName = "CtxMat", Style = (Style)Resources["SegmentedPill"], Content = "Transparent" };
            _rbCtxSolid       = new RadioButton { GroupName = "CtxMat", Style = (Style)Resources["SegmentedPill"], Content = "Solid" };
            matPills.Children.Add(_rbCtxAcrylic);
            matPills.Children.Add(_rbCtxBlur);
            matPills.Children.Add(_rbCtxTransparent);
            matPills.Children.Add(_rbCtxSolid);
            matRow.Children.Add(matPills);
            ctxStack.Children.Add(matRow);

            var tintRow = new DockPanel();
            var tintLbl = new TextBlock
            {
                Text = "Surface tint",
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextSecondary,
                Width = 82,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(tintLbl, Dock.Left);
            tintRow.Children.Add(tintLbl);
            var tintPills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbTintAuto     = new RadioButton { GroupName = "CtxTint", Style = (Style)Resources["SegmentedPill"], Content = "Auto", IsChecked = true };
            _rbTintDark     = new RadioButton { GroupName = "CtxTint", Style = (Style)Resources["SegmentedPill"], Content = "Dark" };
            _rbTintOled     = new RadioButton { GroupName = "CtxTint", Style = (Style)Resources["SegmentedPill"], Content = "OLED" };
            _rbTintMidnight = new RadioButton { GroupName = "CtxTint", Style = (Style)Resources["SegmentedPill"], Content = "Midnight" };
            _rbTintSlate    = new RadioButton { GroupName = "CtxTint", Style = (Style)Resources["SegmentedPill"], Content = "Slate" };
            tintPills.Children.Add(_rbTintAuto);
            tintPills.Children.Add(_rbTintDark);
            tintPills.Children.Add(_rbTintOled);
            tintPills.Children.Add(_rbTintMidnight);
            tintPills.Children.Add(_rbTintSlate);
            tintRow.Children.Add(tintPills);
            ctxStack.Children.Add(tintRow);

            _ctxOptionsPanel.Child = ctxStack;
            list.Children.Add(_ctxOptionsPanel);

            _tgNilesoft.Checked   += (s, e) => { _ctxOptionsPanel.Visibility = Visibility.Visible; };
            _tgNilesoft.Unchecked += (s, e) => { _ctxOptionsPanel.Visibility = Visibility.Collapsed; };

            list.Children.Add(MakeToggleRow(IconCleanMenu, "Clean Context Menu",              "Hide Visual Studio & Git entries from right-click menu", true, out _tgCleanCtx));
            list.Children.Add(MakeToggleRow(IconFolder,    "File Explorer MicaBar",           "Modern translucent Mica titlebar & command bar in Explorer", true, out _tgMicaBar));
            list.Children.Add(MakeToggleRow(IconTaskbar,   "Seamless Translucent Taskbar",    "Full-width frosted dark Windows 11 taskbar", true, out _tgTaskbar));
            list.Children.Add(MakeToggleRow(IconSparkle,   "Cursors, Avatars & MMC Fix",      "Rectify11 cursors, account pictures & High-DPI manifest", true, out _tgExtras));

            _cursorOptionsPanel = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(32, 6, 4, 8)
            };
            var curRow = new DockPanel();
            var curLbl = new TextBlock { Text = "Cursors", FontSize = 11.8, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.TextSecondary, Width = 82, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(curLbl, Dock.Left);
            curRow.Children.Add(curLbl);
            var curPills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbCurDark    = new RadioButton { GroupName = "CurScheme", Style = (Style)Resources["SegmentedPill"], Content = "Rectify11 Dark", IsChecked = true };
            _rbCurLight   = new RadioButton { GroupName = "CurScheme", Style = (Style)Resources["SegmentedPill"], Content = "Rectify11 Light" };
            _rbCurDefault = new RadioButton { GroupName = "CurScheme", Style = (Style)Resources["SegmentedPill"], Content = "Windows Default" };
            curPills.Children.Add(_rbCurDark);
            curPills.Children.Add(_rbCurLight);
            curPills.Children.Add(_rbCurDefault);
            curRow.Children.Add(curPills);
            _cursorOptionsPanel.Child = curRow;
            list.Children.Add(_cursorOptionsPanel);
            _tgExtras.Checked   += (s, e) => { _cursorOptionsPanel.Visibility = Visibility.Visible; };
            _tgExtras.Unchecked += (s, e) => { _cursorOptionsPanel.Visibility = Visibility.Collapsed; };

            list.Children.Add(MakeToggleRow(IconSparkle,   "Rectify11 Sound Scheme",          "Refreshed Dark & Default Windows 11 notification and logon sounds", true, out _tgSounds));

            _soundOptionsPanel = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(32, 6, 4, 8)
            };
            var sndRow = new DockPanel();
            var sndLbl = new TextBlock { Text = "Sounds", FontSize = 11.8, FontWeight = FontWeights.SemiBold, Foreground = AppTheme.TextSecondary, Width = 82, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(sndLbl, Dock.Left);
            sndRow.Children.Add(sndLbl);
            var sndPills = new WrapPanel { Orientation = Orientation.Horizontal };
            _rbSndDark    = new RadioButton { GroupName = "SndScheme", Style = (Style)Resources["SegmentedPill"], Content = "Rectified Dark", IsChecked = true };
            _rbSndLight   = new RadioButton { GroupName = "SndScheme", Style = (Style)Resources["SegmentedPill"], Content = "Rectified" };
            _rbSndDefault = new RadioButton { GroupName = "SndScheme", Style = (Style)Resources["SegmentedPill"], Content = "Windows Default" };
            sndPills.Children.Add(_rbSndDark);
            sndPills.Children.Add(_rbSndLight);
            sndPills.Children.Add(_rbSndDefault);
            sndRow.Children.Add(sndPills);
            _soundOptionsPanel.Child = sndRow;
            list.Children.Add(_soundOptionsPanel);
            _tgSounds.Checked   += (s, e) => { _soundOptionsPanel.Visibility = Visibility.Visible; };
            _tgSounds.Unchecked += (s, e) => { _soundOptionsPanel.Visibility = Visibility.Collapsed; };

            list.Children.Add(MakeToggleRow(IconWrench,    "White Installers & Banner Fix",   "Fix white setup wizards, menus & Shut Down Windows logo", true, out _tgMicaTextFix));
            list.Children.Add(MakeToggleRow(IconWrench,    "Browser Form Field Fix",          "Fix dark inputs with black text in Edge, Chrome & Firefox", true, out _tgBrowserFix));
            list.Children.Add(MakeToggleRow(IconWrench,    "Legacy Dark List Selection Fix",  "Darken bright pale-blue selected rows in legacy Win32 apps", true, out _tgListFix));
            list.Children.Add(MakeToggleRow(IconWindow,    "Control Center Desktop Shortcut", "Also add Rectify11 Neo Control Center shortcut on Desktop (always in Start Menu & Control Panel)", true, out _tgDesktopShortcut, false));

            sv.Content = list;
            Grid.SetRow(sv, 1);
            grid.Children.Add(sv);
            return grid;
        }

        // =====================================================================
        // STEP 5: REDESIGNED CLEAN REVIEW SCREEN (MATCHING STEPS 1–4 STYLE)
        // =====================================================================
        private UIElement BuildPage4Review()
        {
            var sp = new StackPanel { Margin = new Thickness(24, 16, 24, 10) };
            sp.Children.Add(MakeSubtitle("Confirm your selections before installing.", 14));

            // Row 1: Two crisp side-by-side white cards for Theme & Typography
            var topCards = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            topCards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topCards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            topCards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var themeCard = MakeMiniMetricCard(IconMoon, "Theme", "Rectify11 Neo Dark", out _revThemeVal);
            var fontCard  = MakeMiniFontMetricCard("Typography", "Manrope", out _revFontVal);
            Grid.SetColumn(themeCard, 0);
            Grid.SetColumn(fontCard,  2);
            topCards.Children.Add(themeCard);
            topCards.Children.Add(fontCard);
            sp.Children.Add(topCards);

            // Row 2: Clean white card showing selected components as crisp minimal tags
            var compCard = new Border
            {
                Background = AppTheme.BgWhite,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(16, 13, 16, 12),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var compStack = new StackPanel();
            _revCompHeader = new TextBlock
            {
                Text = "Components (11 of 11)",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextSecondary,
                Margin = new Thickness(0, 0, 0, 10)
            };
            compStack.Children.Add(_revCompHeader);

            _revCompChips = new WrapPanel { Orientation = Orientation.Horizontal };
            compStack.Children.Add(_revCompChips);
            compCard.Child = compStack;
            sp.Children.Add(compCard);

            // Row 3: Minimal subtle reassurance line (screen/taskbar flicker is normal)
            var noteRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 2, 2, 0) };
            var infoCircle = new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                BorderBrush = AppTheme.AccentBlue,
                BorderThickness = new Thickness(1.2),
                Margin = new Thickness(0, 1, 9, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            infoCircle.Child = new TextBlock
            {
                Text = "i",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.AccentBlue,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -1, 0, 0)
            };
            noteRow.Children.Add(infoCircle);
            noteRow.Children.Add(new TextBlock
            {
                Text = "Your screen, taskbar, or File Explorer may briefly flicker while themes and icons apply. Nothing to worry about — just wait until setup completes.",
                FontSize = 11.8,
                LineHeight = 17,
                Foreground = AppTheme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 535
            });
            sp.Children.Add(noteRow);

            return sp;
        }

        // =====================================================================
        // UNINSTALL CONFIRMATION
        // =====================================================================
        private UIElement BuildPage5UninstallConfirm()
        {
            var sp = new StackPanel { Margin = new Thickness(24, 18, 24, 12) };
            sp.Children.Add(MakeSubtitle("All Rectify11 Neo files, themes, and tools will be removed cleanly."));

            var card = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            card.Child = new TextBlock
            {
                Text = "• Disables Windhawk & removes startup tasks\n" +
                       "• Unregisters Acrylic context menu (Nilesoft Shell)\n" +
                       "• Deletes C:\\ProgramData\\Rectify11Neo, helper DLLs & Manrope fonts\n" +
                       "• Removes custom dark themes, cursors, wallpaper & shortcuts\n" +
                       "• Restores stock Windows 11 Light theme, Bloom wallpaper, cursors & Segoe UI",
                FontSize = 12.5,
                LineHeight = 22,
                Foreground = AppTheme.TextPrimary
            };
            sp.Children.Add(card);

            sp.Children.Add(MakeToggleRow(IconUninstall, "Uninstall helper apps", "Also remove MicaForEveryone & SecureUxTheme 4.0", true, out _tgUninstallApps, false));
            return sp;
        }

        // =====================================================================
        // PROGRESS SCREEN (MINIMAL ROTATING CIRCULAR RING)
        // =====================================================================
        private UIElement BuildPage6Progress()
        {
            var root = new Grid { Margin = new Thickness(24, 12, 24, 10) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var center = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var ringHost = new Grid { Width = 54, Height = 54, Margin = new Thickness(0, 0, 0, 18), HorizontalAlignment = HorizontalAlignment.Center };
            ringHost.Children.Add(new Ellipse
            {
                Width = 54,
                Height = 54,
                Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E4E8F0")),
                StrokeThickness = 4
            });

            _spinnerRotate = new RotateTransform(0, 27, 27);
            var arc = new System.Windows.Shapes.Path
            {
                Width = 54,
                Height = 54,
                Stroke = AppTheme.AccentBlue,
                StrokeThickness = 4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M 27,2 A 25,25 0 0 1 52,27"),
                RenderTransform = _spinnerRotate
            };
            ringHost.Children.Add(arc);
            center.Children.Add(ringHost);

            _progTitle = new TextBlock
            {
                Text = "Installing Rectify11 Neo",
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            center.Children.Add(_progTitle);

            _progStatus = new TextBlock
            {
                Text = "Preparing setup files...",
                FontSize = 13,
                Foreground = AppTheme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                MaxWidth = 420,
                TextWrapping = TextWrapping.Wrap
            };
            center.Children.Add(_progStatus);

            center.Children.Add(new TextBlock
            {
                Text = "Your screen may flicker briefly — nothing to worry about.",
                FontSize = 11.5,
                Foreground = AppTheme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            });

            Grid.SetRow(center, 0);
            root.Children.Add(center);

            var bottomPanel = new StackPanel();
            _toggleLogBtn = new Button
            {
                Content = "Show details",
                Style = (Style)Resources["LinkBtn"],
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            };
            _toggleLogBtn.Click += (s, e) =>
            {
                bool show = _logDrawer.Visibility != Visibility.Visible;
                _logDrawer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                _toggleLogBtn.Content = show ? "Hide details" : "Show details";
            };
            bottomPanel.Children.Add(_toggleLogBtn);

            _logDrawer = new Border
            {
                Background = AppTheme.BgChrome,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Height = 96,
                Visibility = Visibility.Collapsed
            };
            _logBox = new TextBox
            {
                IsReadOnly = true,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = AppTheme.TextSecondary,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 10.5,
                Padding = new Thickness(8, 5, 8, 5),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap
            };
            _logDrawer.Child = _logBox;
            bottomPanel.Children.Add(_logDrawer);

            Grid.SetRow(bottomPanel, 1);
            root.Children.Add(bottomPanel);
            return root;
        }

        // =====================================================================
        // COMPLETE SCREEN
        // =====================================================================
        private UIElement BuildPage7Complete()
        {
            var center = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(28, 12, 28, 12)
            };

            _doneHalo = new Border
            {
                Width = 68,
                Height = 68,
                CornerRadius = new CornerRadius(34),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E7F6EC")),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            };
            _doneBadge = new Border
            {
                Width = 50,
                Height = 50,
                CornerRadius = new CornerRadius(25),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#168A3E")),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _doneCheckPath = new System.Windows.Shapes.Path
            {
                Width = 24,
                Height = 24,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M 4,12.5 L 9.5,18 L 20,6.5"),
                Stroke = Brushes.White,
                StrokeThickness = 2.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _doneBadge.Child = _doneCheckPath;
            _doneHalo.Child = _doneBadge;
            center.Children.Add(_doneHalo);

            _doneTitle = new TextBlock
            {
                Text = "All Done!",
                FontSize = 21,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            center.Children.Add(_doneTitle);

            _doneSubtitle = new TextBlock
            {
                Text = "Rectify11 Neo is ready. Restart once to ensure all themes and font changes apply cleanly.",
                FontSize = 13,
                Foreground = AppTheme.TextSecondary,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 390,
                Margin = new Thickness(0, 0, 0, 20)
            };
            center.Children.Add(_doneSubtitle);

            _btnReboot = new Button
            {
                Content = "Restart PC Now",
                Style = (Style)Resources["SecondaryPillBtn"],
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _btnReboot.Click += (s, e) =>
            {
                if (_previewOnly)
                {
                    MessageBox.Show("UI Preview Mode — Restart button works in the full standalone installer.", "UI Preview", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (MessageBox.Show("Restart Windows now?", "Rectify11 Neo Setup", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try { Process.Start("shutdown.exe", "/r /t 2"); } catch { }
                    Close();
                }
            };
            center.Children.Add(_btnReboot);
            return center;
        }

        // =====================================================================
        // NAVIGATION & REVIEW SUMMARY
        // =====================================================================
        private void ShowPage(int pageIndex, bool animate)
        {
            bool forward = pageIndex >= _page;
            _page = pageIndex;

            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Visibility = (i == pageIndex) ? Visibility.Visible : Visibility.Collapsed;
            }

            if (pageIndex == 4) RefreshReviewSummary();
            if (pageIndex == 6) StartSpinner(); else StopSpinner();

            if (animate)
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                _pageSlide.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(forward ? 16 : -16, 0, new Duration(TimeSpan.FromMilliseconds(160))) { EasingFunction = ease });
                _pageHost.BeginAnimation(UIElement.OpacityProperty,
                    new DoubleAnimation(0.25, 1.0, new Duration(TimeSpan.FromMilliseconds(160))) { EasingFunction = ease });
            }

            UpdateChrome();
        }

        private void UpdateChrome()
        {
            if (_btnBack == null || _btnNext == null) return;

            string[] titles = new[] { "Welcome", "Theme", "Typography", "Components", "Review" };
            bool isMainStep = (_page >= 0 && _page <= 4);

            _stepHeaderBar.Visibility = (_page <= 5) ? Visibility.Visible : Visibility.Collapsed;

            if (isMainStep)
            {
                _stepTitleText.Text = titles[_page];
                _stepRightText.Text = "Step " + (_page + 1) + " of 5";
                for (int i = 0; i < 5; i++)
                {
                    _segments[i].Background = (i <= _page) ? AppTheme.AccentBlue : AppTheme.SegInactive;
                }
                _footerTitle.Text = titles[_page];
                _footerSub.Text   = (_page + 1) + " of 5";
            }
            else if (_page == 5)
            {
                _stepTitleText.Text = "Uninstall";
                _stepRightText.Text = "Restore defaults";
                for (int i = 0; i < 5; i++) _segments[i].Background = AppTheme.DangerFg;
                _footerTitle.Text = "Uninstall";
                _footerSub.Text   = "Ready to restore";
            }

            _btnNext.Style = (Style)Resources["PrimaryPillBtn"];
            _btnBack.Visibility = Visibility.Visible;
            _btnBack.IsEnabled = true;
            _btnNext.IsEnabled = true;

            switch (_page)
            {
                case 0:
                    _btnBack.Content = "Cancel";
                    _btnBack.IsEnabled = true;
                    _btnNext.Content = "Next";
                    break;
                case 1:
                case 2:
                case 3:
                    _btnBack.Content = "Back";
                    _btnNext.Content = "Next";
                    break;
                case 4:
                    _btnBack.Content = "Back";
                    _btnNext.Content = _previewOnly ? "Preview Install" : "Install";
                    break;
                case 5:
                    _btnBack.Content = "Back";
                    _btnNext.Content = _previewOnly ? "Preview Uninstall" : "Uninstall";
                    _btnNext.Style = (Style)Resources["DangerPillBtn"];
                    break;
                case 6:
                    _btnBack.Visibility = Visibility.Collapsed;
                    _btnNext.Content = "Working...";
                    _btnNext.IsEnabled = false;
                    _footerTitle.Text = _lastWasUninstall ? "Uninstalling" : "Installing";
                    _footerSub.Text   = "Please wait...";
                    break;
                case 7:
                    _btnBack.Visibility = _previewOnly ? Visibility.Visible : Visibility.Collapsed;
                    _btnBack.Content = "Restart Tour";
                    _btnNext.Content = "Finish";
                    _footerTitle.Text = _lastSuccess ? "Complete" : "Finished";
                    _footerSub.Text   = _lastSuccess ? "All done" : "Check details";
                    break;
            }
        }

        private void OnBackClick(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            if (_page == 0) { Close(); return; }
            if (_page == 7 && _previewOnly) { ShowPage(0, true); return; }
            if (_page == 5) { ShowPage(0, true); return; }
            if (_page > 0 && _page <= 4) ShowPage(_page - 1, true);
        }

        private void OnNextClick(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            if (_page == 0) ShowPage(_isUninstallFlow ? 5 : 1, true);
            else if (_page >= 1 && _page <= 3) ShowPage(_page + 1, true);
            else if (_page == 4) RunInstallAsync();
            else if (_page == 5) RunUninstallAsync();
            else if (_page == 7) Close();
        }

        private string GetSelectedThemeLabel()
        {
            if (_rbThemeDark.IsChecked == true) return "Neo Dark";
            if (_rbThemeLight.IsChecked == true) return "Neo Light";
            if (_rbThemeBlack.IsChecked == true) return "Neo Black (OLED)";
            if (_rbThemeColorized.IsChecked == true) return "Dark Colorized";
            return "Keep current";
        }

        private string GetSelectedThemeArg()
        {
            if (_rbThemeDark.IsChecked == true) return "Rectify11NeoDark";
            if (_rbThemeLight.IsChecked == true) return "Rectify11NeoLight";
            if (_rbThemeBlack.IsChecked == true) return "Rectify11NeoBlack";
            if (_rbThemeColorized.IsChecked == true) return "Rectify11NeoColorized";
            return "None";
        }

        private string GetSelectedFontLabel()
        {
            if (_rbFontManrope.IsChecked == true) return "Manrope";
            if (_rbFontInter.IsChecked == true) return "Inter";
            if (_rbFontSegoe.IsChecked == true) return "Segoe UI";
            if (_rbFontSegoeVar.IsChecked == true) return "Segoe UI Variable";
            if (_rbFontBahnschrift.IsChecked == true) return "Bahnschrift";
            return "Keep current";
        }

        private string GetSelectedFontArg()
        {
            if (_rbFontManrope.IsChecked == true) return "Manrope";
            if (_rbFontInter.IsChecked == true) return "Inter";
            if (_rbFontSegoe.IsChecked == true) return "SegoeUI";
            if (_rbFontSegoeVar.IsChecked == true) return "SegoeUIVariable";
            if (_rbFontBahnschrift.IsChecked == true) return "Bahnschrift";
            return "KeepCurrent";
        }

        private string GetSelectedCtxSizeArg()
        {
            if (_rbCtxThin.IsChecked == true) return "Compact";
            if (_rbCtxMedium.IsChecked == true) return "Medium";
            return "Wide";
        }

        private string GetSelectedCtxPresetArg()
        {
            if (_rbCtxUltra.IsChecked == true) return "Ultra";
            if (_rbCtxPower.IsChecked == true) return "Power";
            if (_rbCtxClassic.IsChecked == true) return "Classic";
            return "Balanced";
        }

        private string GetSelectedCtxMaterialArg()
        {
            if (_rbCtxBlur.IsChecked == true) return "Blur";
            if (_rbCtxTransparent.IsChecked == true) return "Transparent";
            if (_rbCtxSolid.IsChecked == true) return "Solid";
            return "Acrylic";
        }

        private string GetSelectedCtxTintArg()
        {
            if (_rbTintDark.IsChecked == true) return "NeutralDark";
            if (_rbTintOled.IsChecked == true) return "OledBlack";
            if (_rbTintMidnight.IsChecked == true) return "MidnightBlue";
            if (_rbTintSlate.IsChecked == true) return "SlateGray";
            return "Auto";
        }

        private string GetSelectedCursorArg()
        {
            if (_rbCurLight.IsChecked == true) return "Light";
            if (_rbCurDefault.IsChecked == true) return "Default";
            return "Dark";
        }

        private string GetSelectedSoundArg()
        {
            if (_rbSndLight.IsChecked == true) return "Recti0";
            if (_rbSndDefault.IsChecked == true) return "Default";
            return "RectiDark";
        }

        private void RefreshReviewSummary()
        {
            _revThemeVal.Text = GetSelectedThemeLabel();
            _revFontVal.Text  = GetSelectedFontLabel();

            string ctxChipLabel = string.Format("Context Menu ({0}, {1}, {2})",
                (_rbCtxThin.IsChecked == true) ? "Thin" : (_rbCtxMedium.IsChecked == true) ? "Medium" : "Wide",
                (_rbCtxUltra.IsChecked == true) ? "Ultra" : (_rbCtxPower.IsChecked == true) ? "Power" : (_rbCtxClassic.IsChecked == true) ? "Classic" : "Balanced",
                GetSelectedCtxMaterialArg());

            string curChipLabel = string.Format("Cursors ({0})",
                (_rbCurLight.IsChecked == true) ? "Light" : (_rbCurDefault.IsChecked == true) ? "Default" : "Dark");

            string sndChipLabel = string.Format("Sounds ({0})",
                (_rbSndLight.IsChecked == true) ? "Rectified" : (_rbSndDefault.IsChecked == true) ? "Default" : "Dark");

            string whChipLabel = (_rbWhPortable != null && _rbWhPortable.IsChecked == true)
                ? "Windhawk (Portable 1.7.3)"
                : "Windhawk (v2.0 Beta)";

            var items = new[]
            {
                new KeyValuePair<string, CheckBox>("Restore Point", _tgRestore),
                new KeyValuePair<string, CheckBox>("SecureUxTheme 4.0", _tgSecureUx),
                new KeyValuePair<string, CheckBox>("Themes & Wallpaper", _tgThemes),
                new KeyValuePair<string, CheckBox>(whChipLabel, _tgIconsWh),
                new KeyValuePair<string, CheckBox>("MicaForEveryone", _tgMica),
                new KeyValuePair<string, CheckBox>("Dark Titlebars", _tgDarkTitlebars),
                new KeyValuePair<string, CheckBox>(ctxChipLabel, _tgNilesoft),
                new KeyValuePair<string, CheckBox>("Clean Context Menu", _tgCleanCtx),
                new KeyValuePair<string, CheckBox>("Explorer MicaBar", _tgMicaBar),
                new KeyValuePair<string, CheckBox>("Translucent Taskbar", _tgTaskbar),
                new KeyValuePair<string, CheckBox>(curChipLabel, _tgExtras),
                new KeyValuePair<string, CheckBox>(sndChipLabel, _tgSounds),
                new KeyValuePair<string, CheckBox>("Installers & Banner Fix", _tgMicaTextFix),
                new KeyValuePair<string, CheckBox>("Browser Input Fix", _tgBrowserFix),
                new KeyValuePair<string, CheckBox>("Legacy List Fix", _tgListFix),
                new KeyValuePair<string, CheckBox>("Desktop Shortcut", _tgDesktopShortcut)
            };

            _revCompChips.Children.Clear();
            int enabledCount = 0;
            foreach (var kv in items)
            {
                if (kv.Value.IsChecked == true)
                {
                    enabledCount++;
                    _revCompChips.Children.Add(MakeChip(kv.Key));
                }
            }
            if (enabledCount == 0)
            {
                _revCompChips.Children.Add(new TextBlock
                {
                    Text = "No components selected.",
                    FontSize = 12,
                    Foreground = AppTheme.TextMuted
                });
            }
            _revCompHeader.Text = string.Format("Included components ({0} of {1})", enabledCount, items.Length);
        }

        // =====================================================================
        // EXECUTION ENGINE (OR DRY-RUN PREVIEW ANIMATION)
        // =====================================================================
        private void StartSpinner()
        {
            var anim = new DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(1.0)))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            _spinnerRotate.BeginAnimation(RotateTransform.AngleProperty, anim);
        }

        private void StopSpinner()
        {
            _spinnerRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        }

        private void SetStatus(string text)
        {
            Dispatcher.BeginInvoke(new Action(() => { _progStatus.Text = text; }));
        }

        private void AppendLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _logBox.AppendText(line + Environment.NewLine);
                _logBox.ScrollToEnd();
                string clean = line.Trim();
                if (clean.StartsWith("[STATUS]")) _progStatus.Text = clean.Substring(8).Trim();
            }));
        }

        private async void RunInstallAsync()
        {
            _lastWasUninstall = false;
            if (_previewOnly)
            {
                await RunPreviewSimulationAsync("Installing Rectify11 Neo", new[]
                {
                    "Unpacking standalone offline package...",
                    "Creating System Restore Point...",
                    "Installing SecureUxTheme 4.0 & Dark Themes...",
                    "Deploying Portable Windhawk & Patched Icons...",
                    "Setting up MicaForEveryone & Elevated Dark Titlebars...",
                    "Configuring Acrylic Context Menu & Translucent Taskbar...",
                    "Refreshing Explorer & Icon Cache..."
                });
                return;
            }

            string themeArg = GetSelectedThemeArg();
            string fontArg  = GetSelectedFontArg();

            var args = new List<string>();
            if (_tgRestore.IsChecked == true)       args.Add("-CreateRestorePoint");
            if (_tgSecureUx.IsChecked == true)      args.Add("-InstallSecureUxTheme");
            if (_tgThemes.IsChecked == true)        args.Add("-InstallThemes");
            if (_tgIconsWh.IsChecked == true || _tgDarkTitlebars.IsChecked == true || _tgMicaBar.IsChecked == true || _tgTaskbar.IsChecked == true) args.Add("-InstallWindhawkAndIcons");
            if (_tgDarkTitlebars.IsChecked == true) args.Add("-EnableDarkTitlebars");
            if (_tgMica.IsChecked == true)          args.Add("-InstallMicaForEveryone");
            if (_tgNilesoft.IsChecked == true)      args.Add("-InstallNilesoftShell");
            if (_tgCleanCtx.IsChecked == true)      args.Add("-CleanContextMenu");
            if (_tgMicaBar.IsChecked == true)       args.Add("-EnableExplorerMicaBar");
            if (_tgTaskbar.IsChecked == true)       args.Add("-EnableTranslucentTaskbar");
            if (_tgExtras.IsChecked == true)          args.Add("-InstallExtras");
            if (_tgSounds.IsChecked == true)          args.Add("-InstallSounds");
            if (_tgMicaTextFix.IsChecked == true)   args.Add("-EnableMicaTextFix");
            if (_tgBrowserFix.IsChecked == true)    args.Add("-EnableBrowserFix");
            if (_tgListFix.IsChecked == true)       args.Add("-EnableListFix");
            if (_tgDesktopShortcut.IsChecked == true) args.Add("-CreateDesktopShortcut");
            args.Add("-ApplyTheme " + themeArg);
            args.Add("-SystemFont " + fontArg);
            args.Add("-ContextMenuSize " + GetSelectedCtxSizeArg());
            args.Add("-ContextMenuPreset " + GetSelectedCtxPresetArg());
            args.Add("-ContextMenuMaterial " + GetSelectedCtxMaterialArg());
            args.Add("-ContextMenuTint " + GetSelectedCtxTintArg());
            args.Add("-CursorScheme " + GetSelectedCursorArg());
            args.Add("-SoundScheme " + GetSelectedSoundArg());
            string whMode = (_rbWhPortable != null && _rbWhPortable.IsChecked == true) ? "Portable" : "Standard";
            args.Add("-WindhawkMode " + whMode);
            if (whMode == "Standard" && _cbWhTray != null && _cbWhTray.IsChecked == true)
                args.Add("-ShowWindhawkTray");

            await ExecuteEngineAsync("Installing Rectify11 Neo", "Install-Rectify11Neo.ps1", string.Join(" ", args.ToArray()));
        }

        private async void RunUninstallAsync()
        {
            _lastWasUninstall = true;
            if (_previewOnly)
            {
                await RunPreviewSimulationAsync("Uninstalling Rectify11 Neo", new[]
                {
                    "Stopping Portable Windhawk & startup task...",
                    "Unregistering Portable Nilesoft Shell...",
                    "Restoring stock Windows 11 theme & colors...",
                    "Restoring Segoe UI font & clearing caches..."
                });
                return;
            }

            string extra = (_tgUninstallApps.IsChecked == true) ? "-UninstallApps" : "";
            await ExecuteEngineAsync("Uninstalling Rectify11 Neo", "Uninstall-Rectify11Neo.ps1", extra);
        }

        private async Task RunPreviewSimulationAsync(string title, string[] steps)
        {
            _isBusy = true;
            _logBox.Clear();
            _logDrawer.Visibility = Visibility.Collapsed;
            _toggleLogBtn.Content = "Show details";
            _progTitle.Text = title;
            _progStatus.Text = steps[0];
            ShowPage(6, true);

            await Task.Run(() =>
            {
                foreach (string step in steps)
                {
                    AppendLog("[STATUS] " + step);
                    Thread.Sleep(680);
                }
            });

            _isBusy = false;
            _lastSuccess = true;
            ConfigureCompletePage(true, null, 0);
            ShowPage(7, true);
        }

        private async Task ExecuteEngineAsync(string title, string scriptName, string extraArgs)
        {
            _isBusy = true;
            _logBox.Clear();
            _logDrawer.Visibility = Visibility.Collapsed;
            _toggleLogBtn.Content = "Show details";
            _progTitle.Text = title;
            _progStatus.Text = "Preparing setup files...";
            ShowPage(6, true);

            int exitCode = -1;
            string errorMsg = null;

            await Task.Run(() =>
            {
                bool isTemp = false;
                string workDir = null;
                try
                {
                    workDir = PayloadExtractor.PrepareWorkspace(s => SetStatus(s), out isTemp);
                    string scriptPath = System.IO.Path.Combine(workDir, "src", "engine", scriptName);
                    if (!File.Exists(scriptPath)) throw new FileNotFoundException("Engine script not found: " + scriptPath);

                    SetStatus(_lastWasUninstall ? "Restoring stock Windows 11..." : "Starting installation...");
                    string psArgs = string.Format("-NoProfile -ExecutionPolicy Bypass -File \"{0}\" {1}", scriptPath, extraArgs);

                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = psArgs,
                        WorkingDirectory = workDir,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using (var proc = new Process { StartInfo = psi })
                    {
                        proc.OutputDataReceived += (s, ev) => { if (ev.Data != null) AppendLog(ev.Data); };
                        proc.ErrorDataReceived  += (s, ev) => { if (ev.Data != null) AppendLog("[ERR] " + ev.Data); };
                        proc.Start();
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                        proc.WaitForExit();
                        exitCode = proc.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    errorMsg = ex.Message;
                    AppendLog("[ERROR] " + ex.Message);
                }
                finally
                {
                    if (isTemp && !string.IsNullOrEmpty(workDir) && Directory.Exists(workDir))
                    {
                        try { Directory.Delete(workDir, true); } catch { }
                    }
                }
            });

            _isBusy = false;
            _lastSuccess = (exitCode == 0 && string.IsNullOrEmpty(errorMsg));
            ConfigureCompletePage(_lastSuccess, errorMsg, exitCode);
            ShowPage(7, true);
        }

        private void ConfigureCompletePage(bool ok, string errorMsg, int exitCode)
        {
            if (ok)
            {
                _doneHalo.Background  = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E7F6EC"));
                _doneBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#168A3E"));
                _doneCheckPath.Data   = Geometry.Parse("M 4,12.5 L 9.5,18 L 20,6.5");
                _doneTitle.Text = _lastWasUninstall ? "Uninstall Complete — Restart Required" : "Restart Required to Finish";
                _doneSubtitle.Text = _previewOnly
                    ? "UI Preview finished cleanly! Nothing was modified on your PC. Click 'Restart Tour' to review again."
                    : (_lastWasUninstall
                        ? "Rectify11 Neo has been removed and stock Windows 11 defaults restored. Restart your PC now to finish clearing Windhawk and complete cleanup."
                        : "Rectify11 Neo is installed. Use Restart (not Shut down) now so SecureUxTheme, dark themes, and fonts apply properly — changes take full effect after a true restart.");
                _btnReboot.Style = (Style)Resources["PrimaryPillBtn"];
                _btnReboot.Visibility = Visibility.Visible;
            }
            else
            {
                _doneHalo.Background  = AppTheme.DangerBg;
                _doneBadge.Background = AppTheme.DangerFg;
                _doneCheckPath.Data   = Geometry.Parse("M 12,5 L 12,14 M 12,18 L 12,18.5");
                _doneTitle.Text = "Setup Encountered an Issue";
                _doneSubtitle.Text = !string.IsNullOrEmpty(errorMsg)
                    ? errorMsg
                    : "Exited with code " + exitCode + ". Check %TEMP%\\Rectify11-Neo-" + (_lastWasUninstall ? "Uninstall" : "Install") + ".log.";
                _btnReboot.Visibility = Visibility.Collapsed;
            }
        }

        // =====================================================================
        // UI HELPERS
        // =====================================================================
        private static TextBlock MakeSubtitle(string text, double bottomMargin = 16)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 13.5,
                Foreground = AppTheme.TextSecondary,
                Margin = new Thickness(0, 0, 0, bottomMargin)
            };
        }

        private static Grid MakeCardContent(string iconGeometry, string title, string desc)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var vb = new Viewbox
            {
                Width = 22,
                Height = 22,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 16, 0)
            };
            vb.Child = new System.Windows.Shapes.Path
            {
                Width = 20,
                Height = 20,
                Data = Geometry.Parse(iconGeometry),
                Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1D2430")),
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            Grid.SetColumn(vb, 0);
            g.Children.Add(vb);

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary
            });
            sp.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 12.5,
                Foreground = AppTheme.TextSecondary,
                Margin = new Thickness(0, 3, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            return g;
        }

        private static Grid MakeFontCardContent(string previewFontFamily, string title, string desc)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var aa = new TextBlock
            {
                Text = "Aa",
                FontFamily = previewFontFamily.Equals("Manrope", StringComparison.OrdinalIgnoreCase)
                    ? AppTheme.UiFont
                    : (previewFontFamily.Equals("Inter", StringComparison.OrdinalIgnoreCase)
                        ? AppTheme.InterPreviewFont
                        : new FontFamily(previewFontFamily + ", Segoe UI")),
                FontSize = 24,
                FontWeight = FontWeights.Normal,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1D2430")),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Grid.SetColumn(aa, 0);
            g.Children.Add(aa);

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary
            });
            sp.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 12.5,
                Foreground = AppTheme.TextSecondary,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            return g;
        }

        private static Border MakeMiniMetricCard(string iconGeometry, string label, string initialValue, out TextBlock valBlock)
        {
            var card = new Border
            {
                Background = AppTheme.BgWhite,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(14, 12, 14, 12)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var iconBg = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(8),
                Background = AppTheme.BgInfo,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var vb = new Viewbox { Width = 17, Height = 17 };
            vb.Child = new System.Windows.Shapes.Path
            {
                Width = 20,
                Height = 20,
                Data = Geometry.Parse(iconGeometry),
                Stroke = AppTheme.AccentBlue,
                StrokeThickness = 1.7,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            iconBg.Child = vb;
            Grid.SetColumn(iconBg, 0);
            g.Children.Add(iconBg);

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = AppTheme.TextSecondary });
            valBlock = new TextBlock
            {
                Text = initialValue,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary,
                Margin = new Thickness(0, 1, 0, 0)
            };
            sp.Children.Add(valBlock);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);

            card.Child = g;
            return card;
        }

        private static Border MakeMiniFontMetricCard(string label, string initialValue, out TextBlock valBlock)
        {
            var card = new Border
            {
                Background = AppTheme.BgWhite,
                BorderBrush = AppTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(14, 12, 14, 12)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var iconBg = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(8),
                Background = AppTheme.BgInfo,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBg.Child = new TextBlock
            {
                Text = "Aa",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.AccentBlue,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(iconBg, 0);
            g.Children.Add(iconBg);

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = AppTheme.TextSecondary });
            valBlock = new TextBlock
            {
                Text = initialValue,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary,
                Margin = new Thickness(0, 1, 0, 0)
            };
            sp.Children.Add(valBlock);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);

            card.Child = g;
            return card;
        }

        private static Border MakeChip(string label)
        {
            var b = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F4F6F9")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E4E8EE")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 6, 6)
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = AppTheme.AccentBlue,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Foreground = AppTheme.TextPrimary
            });
            b.Child = row;
            return b;
        }

        private Border MakeToggleRow(string iconGeometry, string title, string desc, bool isChecked, out CheckBox toggle, bool showBottomBorder = true)
        {
            var border = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF0F4")),
                BorderThickness = new Thickness(0, 0, 0, showBottomBorder ? 1 : 0),
                Padding = new Thickness(2, 10, 4, 10)
            };

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var vb = new Viewbox
            {
                Width = 18,
                Height = 18,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0)
            };
            vb.Child = new System.Windows.Shapes.Path
            {
                Width = 20,
                Height = 20,
                Data = Geometry.Parse(iconGeometry),
                Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4B5563")),
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            Grid.SetColumn(vb, 0);
            g.Children.Add(vb);

            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextPrimary
            });
            sp.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 11.8,
                Foreground = AppTheme.TextSecondary,
                Margin = new Thickness(0, 1.5, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);

            toggle = new CheckBox
            {
                Style = (Style)Resources["WinToggleSwitch"],
                IsChecked = isChecked
            };
            Grid.SetColumn(toggle, 2);
            g.Children.Add(toggle);

            border.Child = g;
            return border;
        }

        private static Border CreateBanner(string text, Brush bg, Brush border, Brush fg)
        {
            var b = new Border
            {
                Background = bg,
                BorderBrush = border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(0, 2, 0, 6)
            };
            b.Child = new TextBlock
            {
                Text = text,
                FontSize = 12,
                LineHeight = 18,
                Foreground = fg,
                TextWrapping = TextWrapping.Wrap
            };
            return b;
        }

        private static Grid MakeWindowsBlueLogo(double size)
        {
            var g = new Grid { Width = size, Height = size };
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.6) });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tl = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1A8CE8"));
            var tr = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F7CD8"));
            var bl = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B72CC"));
            var br = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0063B8"));

            var tiles = new[]
            {
                new Border { Background = tl, CornerRadius = new CornerRadius(1.2, 0.4, 0.4, 0.4) },
                new Border { Background = tr, CornerRadius = new CornerRadius(0.4, 1.2, 0.4, 0.4) },
                new Border { Background = bl, CornerRadius = new CornerRadius(0.4, 0.4, 0.4, 1.2) },
                new Border { Background = br, CornerRadius = new CornerRadius(0.4, 0.4, 1.2, 0.4) }
            };
            Grid.SetRow(tiles[0], 0); Grid.SetColumn(tiles[0], 0);
            Grid.SetRow(tiles[1], 0); Grid.SetColumn(tiles[1], 2);
            Grid.SetRow(tiles[2], 2); Grid.SetColumn(tiles[2], 0);
            Grid.SetRow(tiles[3], 2); Grid.SetColumn(tiles[3], 2);
            foreach (var t in tiles) g.Children.Add(t);
            return g;
        }

        private static Image LoadEmbeddedLogo(double size)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
                {
                    if (s == null) return null;
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = s;
                    bmp.EndInit();
                    bmp.Freeze();
                    return new Image { Source = bmp, Width = size, Height = size };
                }
            }
            catch { return null; }
        }
    }
}
