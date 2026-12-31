using System;
using System.IO;
using DominoAllFives.Logging;
using NUnit.Framework;
using Serilog.Events;
using Serilog.Parsing;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public sealed class SafeLogFormatterTests
    {
        [TestCase("Password")]
        [TestCase("SessionKey")]
        [TestCase("Token")]
        [TestCase("Email")]
        [TestCase("ChatMessage")]
        [TestCase("UnknownField")]
        [TestCase("PlayerId")]
        [TestCase("Operation")]
        public void Format_PrivateValue_OmitsContent(string field)
        {
            // Arrange
            string marker = Guid.NewGuid().ToString("N") + "@example.invalid";
            LogEventProperty property = new LogEventProperty(field, new ScalarValue(marker));
            LogEvent entry = CreateEvent(property, null);

            // Act
            string text = Render(entry);

            // Assert
            Assert.That(text, Does.Not.Contain(marker).And.Contain("[redacted]"));
        }

        [Test]
        public void Format_NestedFailure_OmitsMessagesAndPreservesMethod()
        {
            // Arrange
            string marker = Guid.NewGuid().ToString("N");
            Exception error = CaptureFailure(marker);
            LogEventProperty property = new LogEventProperty("Attempt", new ScalarValue(2));
            LogEvent entry = CreateEvent(property, error);

            // Act
            string text = Render(entry);

            // Assert
            Assert.That(text, Does.Not.Contain(marker)
                .And.Contain(nameof(InvalidOperationException))
                .And.Contain(nameof(CaptureFailure))
                .And.Contain("Attempt 2"));
        }

        private static Exception CaptureFailure(string marker)
        {
            try
            {
                throw new InvalidOperationException(marker, new IOException(marker));
            }
            catch (InvalidOperationException error)
            {
                return error;
            }
        }

        private static LogEvent CreateEvent(LogEventProperty property, Exception error)
        {
            MessageTemplateParser parser = new MessageTemplateParser();
            string template = "Attempt {" + property.Name + "}";
            return new LogEvent(DateTimeOffset.UtcNow, LogEventLevel.Warning, error,
                parser.Parse(template), new[] { property });
        }

        private static string Render(LogEvent entry)
        {
            using (StringWriter output = new StringWriter())
            {
                new SafeLogFormatter().Format(entry, output);
                return output.ToString();
            }
        }
    }
}
