using Microsoft.Gaming.XboxGameBar;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace ReticleWidget
{
    sealed partial class App : Application
    {
        XboxGameBarWidget widget;  // måste hållas vid liv så länge widgeten är öppen

        public App() { InitializeComponent(); }

        protected override void OnActivated(IActivatedEventArgs args)
        {
            var launch = args as XboxGameBarWidgetActivatedEventArgs;
            if (launch == null || !launch.IsLaunchActivation) return;

            var frame = new Frame();
            Window.Current.Content = frame;
            widget = new XboxGameBarWidget(launch, Window.Current.CoreWindow, frame);
            frame.Navigate(typeof(ReticlePage), widget);
            Window.Current.Activate();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            Window.Current.Content = new TextBlock
            {
                Text = "Tryck Win+G och öppna Reticle i widgetmenyn.", FontSize = 20,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            Window.Current.Activate();
        }
    }
}
