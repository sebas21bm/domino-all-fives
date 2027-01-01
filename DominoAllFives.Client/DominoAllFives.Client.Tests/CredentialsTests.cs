using System.IO;
using System.Runtime.Serialization;
using System.Xml;
using DominoAllFivesService;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public class CredentialsTests
    {
        [Test]
        public void Serialize_Credentials_PreservesWireNameAndPassword()
        {
            // Arrange
            Credentials credentials = CreateCredentials();
            DataContractSerializer serializer = new DataContractSerializer(typeof(Credentials));
            using (MemoryStream stream = new MemoryStream())
            {
                // Act
                serializer.WriteObject(stream, credentials);
                stream.Position = 0;
                Credentials restored = (Credentials)serializer.ReadObject(stream);

                // Assert
                Assert.That((restored.EmailOrUsername, restored.Password),
                    Is.EqualTo(("player", "  secret  ")));
            }
        }

        [Test]
        public void Serialize_Credentials_UsesExpectedContractNameAndNamespace()
        {
            // Arrange
            Credentials credentials = CreateCredentials();
            DataContractSerializer serializer = new DataContractSerializer(typeof(Credentials));
            using (MemoryStream stream = new MemoryStream())
            {
                // Act
                serializer.WriteObject(stream, credentials);
                stream.Position = 0;
                XmlDocument document = new XmlDocument();
                document.Load(stream);

                // Assert
                Assert.That((document.DocumentElement.LocalName, document.DocumentElement.NamespaceURI),
                    Is.EqualTo(("Credentials",
                        "http://schemas.datacontract.org/2004/07/DominoAllFives.Contracts.Domain")));
            }
        }

        private static Credentials CreateCredentials()
        {
            return new Credentials
            {
                EmailOrUsername = "player",
                Password = "  secret  "
            };
        }
    }
}
