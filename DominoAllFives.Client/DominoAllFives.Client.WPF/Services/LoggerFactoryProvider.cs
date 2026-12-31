using System;
using System.IO;
using DominoAllFives.Logging;
using Microsoft.Extensions.Logging;
using Serilog.Core;
using Serilog.Events;
using Serilog;

namespace DominoAllFives.Client.WPF.Services
{
    /// <summary>
    /// Provides a centralized logger factory instance for the application.
    /// </summary>
    public static class LoggerFactoryProvider
    {
        private const long MaximumLogFileSizeBytes = 10 * 1024 * 1024;
        private const int RetainedLogFileCount = 14;

        private static readonly object lockObject = new object();
        private static ILoggerFactory loggerFactory;

        /// <summary>
        /// Gets the singleton instance of <see cref = "ILoggerFactory"/>.
        /// </summary>
        public static ILoggerFactory Instance
        {
            get
            {
                if (loggerFactory == null)
                {
                    lock (lockObject)
                    {
                        if (loggerFactory == null)
                        {
                            loggerFactory = CreateLoggerFactory();
                        }
                    }
                }

                return loggerFactory;
            }
        }

        /// <summary>
        /// Creates a typed logger instance for a specific class type.
        /// </summary>
        /// <typeparam name = "T">The type of class requesting the logger.</typeparam>
        /// <returns>An <see cref = "ILogger{T}"/> instance configured for the
        /// specified type.</returns>
        public static ILogger<T> CreateLogger<T>()
        {
            return Instance.CreateLogger<T>();
        }

        private static ILoggerFactory CreateLoggerFactory()
        {
            try
            {
                string logDirectory =
                    Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DominoAllFives",
                    "Logs");
                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }

                string logFilePath = Path.Combine(logDirectory, "client_log-.txt");
                Serilog.Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Debug()
                    .WriteTo.Sink(new SafeDebugSink())
                    .WriteTo.File(
                        formatter: new SafeLogFormatter(),
                        path: logFilePath,
                        rollingInterval: RollingInterval.Day,
                        rollOnFileSizeLimit: true,
                        fileSizeLimitBytes: MaximumLogFileSizeBytes,
                        retainedFileCountLimit: RetainedLogFileCount)
                    .CreateLogger();
                return LoggerFactory.Create(ConfigureLogging);
            }
            catch (IOException ex)
            {
                return CreateFallbackLogger(ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                return CreateFallbackLogger(ex);
            }
        }

        private static void ConfigureLogging(ILoggingBuilder builder)
        {
            builder.AddSerilog(dispose: true);
        }

        private static ILoggerFactory CreateFallbackLogger(Exception ex)
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Sink(new SafeDebugSink())
                .CreateLogger();

            ILoggerFactory factory = LoggerFactory.Create(ConfigureLogging);
            factory.CreateLogger(typeof(LoggerFactoryProvider).FullName).LogWarning(
                ex, "File logging is unavailable; using debug logging.");
            return factory;
        }

        private sealed class SafeDebugSink : ILogEventSink
        {
            private readonly SafeLogFormatter _formatter = new SafeLogFormatter();

            public void Emit(LogEvent logEvent)
            {
                if (!System.Diagnostics.Debugger.IsAttached)
                {
                    return;
                }

                using (StringWriter output = new StringWriter())
                {
                    _formatter.Format(logEvent, output);
                    System.Diagnostics.Debug.Write(output.ToString());
                }
            }
        }
    }
}
