using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;

namespace DominoAllFives.Logging
{
    /// <summary>Renders technical events without provider messages or user payloads.</summary>
    internal sealed class SafeLogFormatter : ITextFormatter
    {
        private const string OutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] "
            + "[{SourceContext}] {Message:lj}{NewLine}";

        private static readonly HashSet<string> technicalFields = new HashSet<string>
        {
            "SourceContext", "Operation", "Action", "ErrorType", "ServiceName",
            "Type", "Cause", "Reason", "Issue", "ProfileIssue", "ChatIssue", "AccessIssue",
            "AccountIssue", "LobbyIssue", "Status", "Flow", "SmtpStatus"
        };

        private static readonly HashSet<string> numericFields = new HashSet<string>
        {
            "Attempt", "GameId", "MatchId", "LobbyId", "ParticipationId", "PlayerId",
            "Number", "Line"
        };

        private readonly MessageTemplateTextFormatter _formatter =
            new MessageTemplateTextFormatter(OutputTemplate, CultureInfo.InvariantCulture);

        public void Format(LogEvent logEvent, TextWriter output)
        {
            LogEvent safeEvent = new LogEvent(logEvent.Timestamp, logEvent.Level, null,
                logEvent.MessageTemplate, GetSafeProperties(logEvent));
            _formatter.Format(safeEvent, output);
            if (logEvent.Exception != null)
            {
                WriteDiagnostics(logEvent.Exception, output);
            }
        }

        private static IEnumerable<LogEventProperty> GetSafeProperties(LogEvent logEvent)
        {
            foreach (KeyValuePair<string, LogEventPropertyValue> field in logEvent.Properties)
            {
                LogEventPropertyValue value = IsTechnicalValue(field.Key, field.Value)
                    ? field.Value : new ScalarValue("[redacted]");
                yield return new LogEventProperty(field.Key, value);
            }
        }

        private static bool IsTechnicalValue(string name, LogEventPropertyValue property)
        {
            if (!(property is ScalarValue scalar))
            {
                return false;
            }

            object value = scalar.Value;
            if (numericFields.Contains(name))
            {
                return value is int || value is long;
            }

            if (!technicalFields.Contains(name))
            {
                return false;
            }

            if (!(value is string text))
            {
                return value is Enum || value is int;
            }

            return IsTechnicalText(text);
        }

        private static bool IsTechnicalText(string text)
        {
            foreach (char character in text)
            {
                if (!char.IsLetterOrDigit(character) && character != '.'
                    && character != '_' && character != ' ')
                {
                    return false;
                }
            }

            return true;
        }

        private static void WriteDiagnostics(Exception error, TextWriter output)
        {
            output.WriteLine(error.GetType().FullName);
            StackTrace trace = new StackTrace(error, false);
            for (int index = 0; index < trace.FrameCount; index++)
            {
                System.Reflection.MethodBase method = trace.GetFrame(index)?.GetMethod();
                if (method != null)
                {
                    output.WriteLine("   at {0}.{1}", method.DeclaringType?.FullName, method.Name);
                }
            }
        }
    }
}
