namespace GameShelf.Core.Common;

public abstract class GameShelfException : Exception
{
    protected GameShelfException(string message)
        : base(message)
    {
    }

    protected GameShelfException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class GameValidationException : GameShelfException
{
    public GameValidationException(string message)
        : base(message)
    {
    }
}

public sealed class GameNotFoundException : GameShelfException
{
    public GameNotFoundException(Guid id)
        : base($"Game with ID '{id}' was not found.")
    {
        GameId = id;
    }

    public Guid GameId { get; }
}

public sealed class DuplicateGameException : GameShelfException
{
    public DuplicateGameException(string executablePath)
        : base($"A game with executable path '{executablePath}' already exists.")
    {
        ExecutablePath = executablePath;
    }

    public string ExecutablePath { get; }
}

public sealed class GameStorageException : GameShelfException
{
    public GameStorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
