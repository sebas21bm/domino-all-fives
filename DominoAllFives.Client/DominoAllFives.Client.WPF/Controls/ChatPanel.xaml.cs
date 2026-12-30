using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

using DominoAllFives.Client.WPF.ViewModels;

namespace DominoAllFives.Client.WPF.Controls
{
    public partial class ChatPanel : UserControl
    {
        private INotifyCollectionChanged _observedMessages;

        public ChatPanel()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnDataContextChanged(
            object sender,
            DependencyPropertyChangedEventArgs eventArgs)
        {
            AttachMessages(eventArgs.NewValue as ChatViewModel);
        }

        private void OnLoaded(object sender, RoutedEventArgs eventArgs)
        {
            AttachMessages(DataContext as ChatViewModel);
        }

        private void OnUnloaded(object sender, RoutedEventArgs eventArgs)
        {
            DetachMessages();
        }

        private void OnMessagesChanged(object sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.Action == NotifyCollectionChangedAction.Add)
            {
                scrMessages.ScrollToEnd();
            }
        }

        private void AttachMessages(ChatViewModel viewModel)
        {
            DetachMessages();
            if (viewModel == null)
            {
                return;
            }

            _observedMessages = viewModel.Messages;
            _observedMessages.CollectionChanged += OnMessagesChanged;
        }

        private void DetachMessages()
        {
            if (_observedMessages == null)
            {
                return;
            }

            _observedMessages.CollectionChanged -= OnMessagesChanged;
            _observedMessages = null;
        }
    }
}