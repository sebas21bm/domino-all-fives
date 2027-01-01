using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DominoAllFives.Client.Tests;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.ViewModels;
using NUnit.Framework;
using FriendsPage = DominoAllFives.Client.WPF.Views.Friends;
using PublicProfilePage = DominoAllFives.Client.WPF.Views.PlayerProfile;

namespace DominoAllFives.Client.AdditionalTest
{
    public sealed partial class ProfilePresentationTests
    {
        [Test]
        public void ModalLayers_CloseInOrder_OnlyRestoreTheirOwnContent()
        {
            // Arrange
            Button page = new Button();
            WPF.Controls.ModalLayer form = new WPF.Controls.ModalLayer
            {
                ContentBelow = page,
                Visibility = Visibility.Collapsed
            };
            Grid frame = new Grid
            {
                Children = { page, form }
            };
            WPF.Controls.ModalLayer alert = new WPF.Controls.ModalLayer
            {
                ContentBelow = frame,
                Visibility = Visibility.Collapsed
            };
            Grid root = new Grid
            {
                Children = { frame, alert }
            };
            System.Windows.Interop.HwndSourceParameters settings =
                new System.Windows.Interop.HwndSourceParameters("Modal test")
            {
                WindowStyle = 0
            };
            using (System.Windows.Interop.HwndSource source =
                new System.Windows.Interop.HwndSource(settings))
            {
                source.RootVisual = root;

                // Act
                form.Visibility = Visibility.Visible;
                alert.Visibility = Visibility.Visible;

                // Assert
                Assert.That(frame.IsEnabled, Is.False);
                Assert.That(form.IsEnabled, Is.False);
                Assert.That(alert.IsEnabled, Is.True);
                alert.Visibility = Visibility.Collapsed;
                Assert.That(form.IsEnabled, Is.True);
                Assert.That(page.IsEnabled, Is.False);
                form.Visibility = Visibility.Collapsed;
                Assert.That(page.IsEnabled, Is.True);
            }
        }

        [Test]
        public void CreateGame_AllowedOptions_DisplaysPlayerCountsAndScoreTargets()
        {
            // Arrange
            int[] ReadOptions()
            {
                ResourceDictionary styles = new ResourceDictionary
                {
                    Source = new Uri(
                        "/DominoAllFives.Client.WPF;component/Styles/GlobalStyles.xaml",
                        UriKind.Relative)
                };
                Application.Current.Resources.MergedDictionaries.Add(styles);
                try
                {
                    Page page = new WPF.Views.CreateGame();
                    int ReadValue(string control)
                    {
                        return (int)((RadioButton)page.FindName(control)).Content;
                    }

                    return new[]
                    {
                        ReadValue("rdoPlayers2"), ReadValue("rdoPlayers3"),
                        ReadValue("rdoPlayers4"), ReadValue("rdoPoints100"),
                        ReadValue("rdoPoints150"), ReadValue("rdoPoints200"),
                        ReadValue("rdoPoints250")
                    };
                }
                finally
                {
                    Application.Current.Resources.MergedDictionaries.Remove(styles);
                }
            }

            // Act
            int[] values = ReadOptions();

            // Assert
            Assert.That(values, Is.EqualTo(new[] { 2, 3, 4, 100, 150, 200, 250 }));
        }

        [Test]
        public void SocialPages_UseTheLiveCollectionsAndCommands()
        {
            // Arrange
            ResourceDictionary styles = new ResourceDictionary
            {
                Source = new Uri(
                    "/DominoAllFives.Client.WPF;component/Styles/GlobalStyles.xaml",
                        UriKind.Relative)
            };
            System.Collections.ObjectModel.Collection<ResourceDictionary> dictionaries =
                Application.Current.Resources.MergedDictionaries;
            dictionaries.Add(styles);
            try
            {
                using (SocialPageFixture fixture = new SocialPageFixture())
                {
                    FriendsViewModel friends = fixture.Friends;
                    FriendsPage friendsPage = new FriendsPage
                    {
                        DataContext = friends
                    };
                    // Act
                    PreparePage(friendsPage);
                    PlayerProfileViewModel profile = fixture.Profile;
                    PublicProfilePage profilePage = new PublicProfilePage
                    {
                        DataContext = profile
                    };
                    PreparePage(profilePage);

                    // Assert
                    Assert.That(((ListBox)friendsPage.FindName("lstFriends")).ItemsSource,
                        Is.SameAs(friends.Friends));
                    Assert.That(((ListBox)friendsPage.FindName("lstSentRequests")).ItemsSource,
                        Is.SameAs(friends.SentRequests));
                    Assert.That(((ListBox)friendsPage.FindName("lstReceivedRequests")).ItemsSource,
                        Is.SameAs(friends.ReceivedRequests));
                    Assert.That(((Button)friendsPage.FindName("btnSearch")).Command,
                        Is.SameAs(friends.SearchCommand));
                    Assert.That(((Button)profilePage.FindName("btnFriendshipAction")).Command,
                        Is.SameAs(profile.FriendshipActionCommand));
                }
            }
            finally
            {
                dictionaries.Remove(styles);
            }
        }

        [Test]
        public void ProfilePicture_MissingAndCorruptData_DisplayUnavailableResource()
        {
            // Arrange
            ProfilePictureImageService pictures = new ProfilePictureImageService(
                new TestLogger<ProfilePictureImageService>());

            // Act
            System.Windows.Media.Imaging.BitmapImage missing = pictures.GetProfilePicture(
                Array.Empty<byte>());
            System.Windows.Media.Imaging.BitmapImage corrupt = pictures.GetProfilePicture(
                new byte[] { 1, 2, 3 });

            // Assert
            Assert.That(missing, Is.SameAs(ProfilePictureImageService.UnavailablePicture));
            Assert.That(missing.PixelWidth, Is.GreaterThan(0));
            Assert.That(corrupt, Is.SameAs(missing));
            System.Windows.Media.Imaging.BitmapImage defaultPicture =
                pictures.GetProfilePicture(null);
            Assert.That(defaultPicture, Is.Not.SameAs(missing));
            Assert.That(defaultPicture.PixelWidth, Is.GreaterThan(0));
        }

        private static void PreparePage(Page page)
        {
            Size size = new Size(1600, 900);
            page.Measure(size);
            page.Arrange(new Rect(size));
            page.UpdateLayout();
            page.Dispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(IgnoreNavigation));
        }

        private static void IgnoreNavigation()
        {

        }
    }
}
