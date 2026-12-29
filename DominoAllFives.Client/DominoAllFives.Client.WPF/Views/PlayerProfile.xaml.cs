using System.Windows;
using System.Windows.Controls;
using DominoAllFives.Client.WPF.ViewModels;

namespace DominoAllFives.Client.WPF.Views
{
    public partial class PlayerProfile : Page
    {
        public PlayerProfile()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            (DataContext as PlayerProfileViewModel)?.Activate();
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            (DataContext as PlayerProfileViewModel)?.Deactivate();
        }
    }
}
