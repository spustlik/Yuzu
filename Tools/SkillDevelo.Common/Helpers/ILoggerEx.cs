using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SkillDevelo.Common
{

    /// <summary>
    /// non-generic version of ILoggerEx, do not use it in DI
    /// </summary>
    public interface ILoggerEx : ILogger
    {
        ILoggerFactory Factory { get; }
    }
    /// <summary>
    /// improved version of ILogger<T> which allow to create more typed loggers
    /// </summary>
    public interface ILoggerEx<T> : ILogger<T>, ILoggerEx
    {

    }

    public static class LoggerExExtensions
    {
        public static ILoggerEx<T> CreateLoggerEx<T>(this ILoggerEx logEx) => new LoggerEx<T>(logEx.Factory);
        public static IServiceCollection AddLoggerEx(this IServiceCollection services)
        {
            services.AddTransient(typeof(ILoggerEx<>), typeof(LoggerEx<>));
            return services;
        }
        //for use in unit tests
        public static ILoggerEx<T> CreateLoggerAdHoc<T>(this ILoggerFactory factory) => new LoggerEx<T>(factory);
        //operator is not possible for interface or extensions
        // only possiblity is to use static "factory" methods like Create(ILoggerEx logger, ...params) on each logger consumer
        //public static implicit operator ILoggerEx<T>(ILoggerEx logger)
        //{
        //    return logger.CreateLoggerEx<T>();
        //}
    }

    class LoggerEx<T> : ILoggerEx<T>
    {
        private ILogger<T> innerLogger;
        public ILoggerFactory Factory { get; }

        public LoggerEx(ILoggerFactory loggerFactory)
        {
            Factory = loggerFactory;
            innerLogger = loggerFactory.CreateLogger<T>();
        }

        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => innerLogger.Log<TState>(logLevel, eventId, state, exception, formatter);

        bool ILogger.IsEnabled(LogLevel logLevel) => innerLogger.IsEnabled(logLevel);

        IDisposable? ILogger.BeginScope<TState>(TState state) => innerLogger.BeginScope(state);

    }

}
