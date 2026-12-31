using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.Gaming.XboxGameBar;
using Microsoft.Gaming.XboxGameBar.Input;
using Windows.Graphics.Display;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace ReticleWidget
{
    public sealed partial class ReticlePage : Page
    {
        const int MaxSize = 60;
        static readonly int[] Colors = { 0x00FF66, 0xFF2D2D, 0x00E5FF, 0xFF3DF2, 0xFFE600, 0xFF8A00, 0xFFFFFF, 0x000000 };
        static readonly VirtualKey[] ToggleKeys =
        {
            VirtualKey.Insert, VirtualKey.Home, VirtualKey.End, VirtualKey.F6, VirtualKey.F7, VirtualKey.F8,
            VirtualKey.F9, VirtualKey.F10, VirtualKey.F11, VirtualKey.NumberPad0, VirtualKey.Multiply
        };

        readonly ReticleStyle style = Settings.LoadStyle();
        readonly List<XboxGameBarHotkeyWatcher> hotkeys = new List<XboxGameBarHotkeyWatcher>();
        XboxGameBarHotkeyWatcher toggleHotkey;
        XboxGameBarWidget widget;
        Slider sizeSlider;

        public ReticlePage() { InitializeComponent(); }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            widget = (XboxGameBarWidget)e.Parameter;
            BuildShapes(); BuildColors(); BuildSliders(); BuildToggle();
            AddHotkeys();
            DisplayInformation.GetForCurrentView().DpiChanged += (s, a) => Redraw();
            widget.GameBarDisplayModeChanged += (s, a) => OnUi(ApplyDisplayMode);
            Loaded += (s, a) => ApplyDisplayMode();
            Redraw();
        }

        async void OnUi(DispatchedHandler action) => await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, action);

        /// <summary>Fäst i spelet: bara reticlen. Game Bar öppen: reticlen plus inställningar.</summary>
        async void ApplyDisplayMode()
        {
            var panels = widget.GameBarDisplayMode == XboxGameBarDisplayMode.Foreground ? Visibility.Visible : Visibility.Collapsed;
            TopPanel.Visibility = panels;
            BottomPanel.Visibility = panels;
            await widget.CenterWindowAsync();
        }

        // ---------- Rita ----------
        static void Draw(Image target, ReticleStyle s)
        {
            int n = ReticleRenderer.Side(s);
            var bitmap = new WriteableBitmap(n, n);
            ReticleRenderer.Render(s).CopyTo(bitmap.PixelBuffer);
            bitmap.Invalidate();
            double scale = DisplayInformation.GetForCurrentView().RawPixelsPerViewPixel;
            target.Source = bitmap;
            target.Width = target.Height = n / scale;  // 1 bildpixel = 1 skärmpixel
        }

        void Redraw()
        {
            Draw(ReticleImage, style);
            Highlight(ShapeRow, (int)style.Shape);
            Highlight(ColorRow, Array.IndexOf(Colors, style.Color));
        }

        void Changed() { Settings.SaveStyle(style); Redraw(); }

        // ---------- Kontroller ----------
        static SolidColorBrush Brush(int rgb) =>
            new SolidColorBrush(Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

        static void Highlight(Panel row, int selected)
        {
            for (int i = 0; i < row.Children.Count; i++)
                ((Button)row.Children[i]).BorderBrush = Brush(i == selected ? 0xFFFFFF : 0x3A3D41);
        }

        static Button Tile(double width, double height, int background) => new Button
        {
            Width = width, Height = height, Padding = new Thickness(0), BorderThickness = new Thickness(2), Background = Brush(background)
        };

        void BuildShapes()
        {
            foreach (Shape shape in Enum.GetValues(typeof(Shape)))
            {
                var icon = new Image { Stretch = Stretch.Fill };
                Draw(icon, new ReticleStyle { Shape = shape, Color = 0xFFFFFF, Outline = 0, Gap = 3 });
                var tile = Tile(39, 39, 0x26282B);
                tile.Content = icon;
                tile.Click += (s, e) => { style.Shape = shape; Changed(); };
                ShapeRow.Children.Add(tile);
            }
        }

        void BuildColors()
        {
            foreach (int color in Colors)
            {
                var tile = Tile(32, 28, color);
                tile.Click += (s, e) => { style.Color = color; Changed(); };
                ColorRow.Children.Add(tile);
            }
            var picker = new ColorPicker { Color = Brush(style.Color).Color, IsAlphaEnabled = false };
            picker.ColorChanged += (s, e) =>
            {
                style.Color = e.NewColor.R << 16 | e.NewColor.G << 8 | e.NewColor.B;
                Changed();
            };
            var custom = Tile(32, 28, 0x26282B);
            custom.Content = "+";
            custom.Flyout = new Flyout { Content = picker };
            ColorRow.Children.Add(custom);
        }

        Slider AddSlider(string label, int min, int max, int value, Action<int> set)
        {
            var row = new Grid { Height = 32 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var text = new TextBlock { Text = label, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            var slider = new Slider { Minimum = min, Maximum = max, Value = value, VerticalAlignment = VerticalAlignment.Center };
            slider.ValueChanged += (s, e) => { set((int)e.NewValue); Changed(); };
            Grid.SetColumn(slider, 1);
            row.Children.Add(text); row.Children.Add(slider);
            SliderRows.Children.Add(row);
            return slider;
        }

        void BuildSliders()
        {
            sizeSlider = AddSlider("Storlek", 1, MaxSize, style.Size, v => style.Size = v);
            AddSlider("Tjocklek", 1, 10, style.Thickness, v => style.Thickness = v);
            AddSlider("Mellanrum", 0, 30, style.Gap, v => style.Gap = v);
            AddSlider("Kontur", 0, 3, style.Outline, v => style.Outline = v);
            AddSlider("Opacitet", 10, 100, style.Opacity, v => style.Opacity = v);
        }

        void BuildToggle()
        {
            foreach (var key in ToggleKeys) KeyBox.Items.Add(key.ToString());
            KeyBox.SelectedIndex = Array.IndexOf(ToggleKeys, Settings.ToggleKey);
            KeyBox.SelectionChanged += (s, e) => { Settings.ToggleKey = ToggleKeys[KeyBox.SelectedIndex]; BindToggleKey(); };
            VisibleSwitch.Toggled += (s, e) =>
                ReticleImage.Visibility = VisibleSwitch.IsOn ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---------- Snabbtangenter ----------
        XboxGameBarHotkeyWatcher Watch(Action action, params VirtualKey[] keys)
        {
            var watcher = XboxGameBarHotkeyWatcher.CreateWatcher(widget, keys.ToList());
            watcher.HotkeySetStateChanged += (s, e) => { if (e.HotkeySetDown) OnUi(() => action()); };
            watcher.Start();
            return watcher;
        }

        void BindToggleKey()
        {
            toggleHotkey?.Stop();
            toggleHotkey = Watch(() => VisibleSwitch.IsOn = !VisibleSwitch.IsOn, Settings.ToggleKey);
        }

        void AddHotkeys()
        {
            BindToggleKey();
            int shapes = Enum.GetValues(typeof(Shape)).Length;
            void Combo(VirtualKey key, Action action) => hotkeys.Add(Watch(action, VirtualKey.Control, VirtualKey.Menu, key));
            Combo(VirtualKey.Up, () => sizeSlider.Value++);
            Combo(VirtualKey.Down, () => sizeSlider.Value--);
            Combo(VirtualKey.Right, () => { style.Shape = (Shape)(((int)style.Shape + 1) % shapes); Changed(); });
            Combo(VirtualKey.Left, () => { style.Shape = (Shape)(((int)style.Shape + shapes - 1) % shapes); Changed(); });
            Combo(VirtualKey.C, () => { style.Color = Colors[(Array.IndexOf(Colors, style.Color) + 1) % Colors.Length]; Changed(); });
        }
    }
}
