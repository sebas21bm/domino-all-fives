using System;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.ViewModels.Base;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Captures the address for password recovery.</summary>
    public class RecoverAccountViewModel : ViewModelBase
    {
        public string Email { get; set; } = string.Empty;
        public RelayCommand SendCodeCommand { get; }
        public RelayCommand CancelCommand { get; }

        public RecoverAccountViewModel(Action<string> onSend, Action onCancel)
        {
            void RequestCode()
            {
                if (!string.IsNullOrWhiteSpace(Email))
                {
                    onSend(Email.Trim());
                }
            }

            SendCodeCommand = new RelayCommand(RequestCode);
            CancelCommand = new RelayCommand(onCancel);
        }
    }
}
