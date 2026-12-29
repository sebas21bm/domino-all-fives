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
            Unloaded += OnUnloaded;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            DetachMessages();
            if (e.NewValue is ChatViewModel viewModel)
            {
                _observedMessages = viewModel.Messages;
                _observedMessages.CollectionChanged += OnMessagesChanged;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            DetachMessages();
        }

        private void OnMessagesChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                svMessages.ScrollToEnd();
            }
        }

        private void DetachMessages()
        {
            if (_observedMessages != null)
            {
                _observedMessages.CollectionChanged -= OnMessagesChanged;
                _observedMessages = null;
            }
        }
    }
}