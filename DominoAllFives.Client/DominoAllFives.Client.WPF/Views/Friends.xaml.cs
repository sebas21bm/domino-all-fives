using System.Windows;
using System.Windows.Controls;
using DominoAllFives.Client.WPF.ViewModels;

namespace DominoAllFives.Client.WPF.Views
{
    public partial class Friends : Page
    {
        public Friends()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            (DataContext as FriendsViewModel)?.Activate();
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            (DataContext as FriendsViewModel)?.Deactivate();
        }
    }
}
