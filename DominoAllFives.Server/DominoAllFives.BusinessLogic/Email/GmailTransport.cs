using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace DominoAllFives.BusinessLogic.Email
{
    public sealed class GmailTransport
    {
        private const string GmailHost = "smtp.gmail.com";
        private const int StartTlsPort = 587;
        private const int SendTimeoutMilliseconds = 15000;
        private const string LocalCredentialFile = "gmail-sender.dpapi";

        private readonly NetworkCredential _credentials;
        private readonly MailAddress _sender;

        public GmailTransport()
        {
            _credentials = LoadCredentials();
            _sender = new MailAddress(_credentials.UserName, "Domino All Fives");
        }

        public void Send(MailAddress recipient, string subject, string body)
        {

            using (MailMessage message = new MailMessage())
            using (SmtpClient smtp = new SmtpClient(GmailHost, StartTlsPort))
            {
                message.From = _sender;
                message.To.Add(recipient);
                message.Subject = subject;
                message.SubjectEncoding = Encoding.UTF8;
                message.BodyEncoding = Encoding.UTF8;
                message.Body = body;

                smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                smtp.EnableSsl = true;
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = _credentials;
                smtp.Timeout = SendTimeoutMilliseconds;
                smtp.Send(message);
            }
        }

        private static NetworkCredential LoadCredentials()
        {
            string sender = Environment.GetEnvironmentVariable("DOMINO_GMAIL_ADDRESS");
            string password = Environment.GetEnvironmentVariable("DOMINO_GMAIL_APP_PASSWORD");
            if (string.IsNullOrWhiteSpace(sender) && string.IsNullOrWhiteSpace(password))
            {
                string path = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, LocalCredentialFile);
                if (File.Exists(path))
                {
                    string[] localCredentials = ReadLocalCredentials(path);
                    if (localCredentials.Length == 2)
                    {
                        sender = localCredentials[0];
                        password = localCredentials[1];
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("The Gmail sender has not been configured.");
            }

            return new NetworkCredential(sender.Trim(), password.Replace(" ", string.Empty));
        }

        private static string[] ReadLocalCredentials(string path)
        {
            try
            {
                byte[] protectedCredentials = File.ReadAllBytes(path);
                byte[] credentials = ProtectedData.Unprotect(
                    protectedCredentials, null, DataProtectionScope.CurrentUser);
                try
                {
                    return Encoding.UTF8.GetString(credentials).Split('\n');
                }
                finally
                {
                    Array.Clear(credentials, 0, credentials.Length);
                }
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException(
                    "The local Gmail credentials could not be read.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new InvalidOperationException(
                    "The local Gmail credentials could not be read.", ex);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException(
                    "The local Gmail credentials could not be read.", ex);
            }
        }
    }
}
