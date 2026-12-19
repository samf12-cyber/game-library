using GameShelf.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace GameShelf.Tests.Unit;

public sealed class MainViewModelTests
{
    [Fact]
    public void Constructor_LogsInitialization()
    {
        var logger = new RecordingLogger<MainViewModel>();

        _ = new MainViewModel(logger, new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>());

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("Main view model created.", entry.Message);
    }

    [Fact]
    public void ShellContent_DescribesTheEmptyLibrary()
    {
        var viewModel = new MainViewModel(
            new RecordingLogger<MainViewModel>(),
            new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>());

        Assert.Equal("Library", viewModel.LibraryTitle);
        Assert.Equal("Your library is empty", viewModel.EmptyStateTitle);
        Assert.Contains("coming in the next milestones", viewModel.EmptyStateMessage, StringComparison.Ordinal);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
