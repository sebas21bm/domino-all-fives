using System.ComponentModel;
using System.Windows.Data;
using DominoAllFives.Client.WPF.Models;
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
            if (lstFriends.Items.GroupDescriptions.Count == 0)
            {
                lstFriends.Items.SortDescriptions.Add(
                    new SortDescription(
                        nameof(SocialPlayerRow.IsOnline), ListSortDirection.Descending));
                lstFriends.Items.GroupDescriptions.Add(
                    new PropertyGroupDescription(nameof(SocialPlayerRow.PresenceText)));
            }

            (DataContext as FriendsViewModel)?.Activate();
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            (DataContext as FriendsViewModel)?.Deactivate();
        }
    }
}
