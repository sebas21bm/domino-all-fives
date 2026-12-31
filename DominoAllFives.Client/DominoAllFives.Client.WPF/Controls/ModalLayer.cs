using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DominoAllFives.Client.WPF.Controls
{
    /// <summary>Blocks the underlying content while keeping nested dialogs interactive.</summary>
    public sealed class ModalLayer : Grid
    {
        public static readonly DependencyProperty ContentBelowProperty =
            DependencyProperty.Register(nameof(ContentBelow), typeof(UIElement), typeof(ModalLayer),
                new PropertyMetadata(null, OnContentBelowChanged));

        private IInputElement _previousFocus;
        private UIElement _disabledContent;

        public UIElement ContentBelow
        {
            get
            {
                return (UIElement)GetValue(ContentBelowProperty);
            }
            set
            {
                SetValue(ContentBelowProperty, value);
            }
        }

        public ModalLayer()
        {
            Background = Brushes.Transparent;
            Focusable = true;
            KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetControlTabNavigation(this, KeyboardNavigationMode.Cycle);

            void RefreshLayer(object sender, DependencyPropertyChangedEventArgs args)
            {
                UpdateLayer();
            }

            IsVisibleChanged += RefreshLayer;
        }

        private static void OnContentBelowChanged(
            DependencyObject target, DependencyPropertyChangedEventArgs args)
        {
            ((ModalLayer)target).UpdateLayer();
        }

        private void UpdateLayer()
        {
            if (_disabledContent != null && (!IsVisible || _disabledContent != ContentBelow))
            {
                RestoreContent();
            }

            if (IsVisible && ContentBelow != null
                && ContentBelow.IsEnabled && _disabledContent == null)
            {
                _previousFocus = Keyboard.FocusedElement;
                _disabledContent = ContentBelow;
                _disabledContent.SetCurrentValue(IsEnabledProperty, false);

                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(FocusContent));
            }
        }

        private void FocusContent()
        {
            if (IsVisible && IsEnabled && !IsKeyboardFocusWithin)
            {
                Focus();
                MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }
        }

        private void RestoreContent()
        {
            _disabledContent.SetCurrentValue(IsEnabledProperty, true);
            _disabledContent = null;
            if (_previousFocus is UIElement previous
                && previous.IsVisible && previous.IsEnabled)
            {
                previous.Focus();
            }
            _previousFocus = null;
        }
    }
}
