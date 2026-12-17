namespace TennisElo.Infrastructure.Import;

/// <summary>The source files are missing or contain something the import does not understand.</summary>
public class ImportException(string message, Exception? innerException = null) : Exception(message, innerException);
