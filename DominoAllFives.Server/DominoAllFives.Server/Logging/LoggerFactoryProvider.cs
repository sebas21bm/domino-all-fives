using System;
using System.IO;
using DominoAllFives.Logging;
using Microsoft.Extensions.Logging;
using Serilog;

namespace DominoAllFives.Server.Logging
{
    /// <summary>
    /// Provides a centralized logger factory instance for the server application.
    /// </summary>
    public static class LoggerFactoryProvider
    {
        private const long MaximumLogFileSizeBytes = 10 * 1024 * 1024;
        private const int RetainedLogFileCount = 14;

        private static readonly object lockObject = new object();
        private static ILoggerFactory loggerFactory;

        /// <summary>
        /// Gets the singleton instance of <see cref="ILoggerFactory"/>.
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
        /// <typeparam name="T">The type of class requesting the logger.</typeparam>
        /// <returns>
        /// An <see cref="ILogger{T}"/> instance configured for the specified type.
        /// </returns>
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
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Logs");

                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }

                string logFilePath =
                    Path.Combine(
                        logDirectory,
                        "server_log-.txt");

                Log.Logger =
                    new LoggerConfiguration()
                        .MinimumLevel.Debug()
                        .WriteTo.Console(new SafeLogFormatter())
                        .WriteTo.File(
                            formatter: new SafeLogFormatter(),
                            path: logFilePath,
                            rollingInterval: RollingInterval.Day,
                            rollOnFileSizeLimit: true,
                            fileSizeLimitBytes: MaximumLogFileSizeBytes,
                            retainedFileCountLimit: RetainedLogFileCount)
                        .CreateLogger();

                return LoggerFactory.Create(AddServerLogging);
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

        private static ILoggerFactory CreateFallbackLogger(Exception ex)
        {
            Log.Logger =
                new LoggerConfiguration()
                    .MinimumLevel.Debug()
                    .WriteTo.Console(new SafeLogFormatter())
                    .CreateLogger();

            ILoggerFactory factory =
                LoggerFactory.Create(AddServerLogging);

            factory.CreateLogger(typeof(LoggerFactoryProvider).FullName)
                .LogWarning(
                    ex,
                    "File logging is unavailable; using console logging.");

            return factory;
        }

        private static void AddServerLogging(ILoggingBuilder builder)
        {
            builder.AddSerilog(dispose: true);
        }
    }
}
